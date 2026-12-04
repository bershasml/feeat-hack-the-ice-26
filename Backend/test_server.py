import concurrent.futures
import json
import os
import socket
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path
from urllib.error import HTTPError
from urllib.request import Request, urlopen

from models import CLUES

HERE = Path(__file__).resolve().parent


class DemoApiTest(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.environment = dict(os.environ, BUREAU_DB_PATH=str(Path(temporary.name) / "app.sqlite3"),
                                BUREAU_DASHBOARD_TOKEN="dashboard-test-token")
        with socket.socket() as listener:
            listener.bind(("127.0.0.1", 0))
            self.port = listener.getsockname()[1]
        self.process = None
        self.addCleanup(self.stop_server)
        self.start_server()

    def start_server(self):
        self.process = subprocess.Popen([sys.executable, "run.py", "--port", str(self.port)],
                                        cwd=HERE, env=self.environment,
                                        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        until = time.monotonic() + 15
        while time.monotonic() < until and self.process.poll() is None:
            try:
                if self.call("/health")["status"] == "ok":
                    return
            except OSError:
                time.sleep(0.1)
        self.fail("Backend did not start")

    def stop_server(self):
        if self.process is not None and self.process.poll() is None:
            self.process.terminate()
            self.process.wait(timeout=10)

    def call(self, route, data=None, token=None, status=200):
        address = f"http://127.0.0.1:{self.port}{route}"
        headers = {"Content-Type": "application/json"}
        if token:
            headers["Authorization"] = f"Bearer {token}"
        request = Request(address, data=json.dumps(data).encode() if data is not None else None, headers=headers)
        try:
            response = urlopen(request, timeout=5)
        except HTTPError as error:
            response = error
        with response:
            self.assertEqual(response.code, status, route)
            if response.headers.get_content_type() == "application/json":
                return json.load(response)
            return response.read().decode("utf-8")

    def test_payments_clues_reward_retries_and_restart(self):
        self.call("/player", status=401)
        self.call("/auth/demo", {"phone": "test"}, status=422)
        profile = self.call("/auth/demo", {})
        token = profile["token"]
        self.call("/dashboard/data", token=token, status=401)
        self.assertIn("/swagger-assets/swagger-ui-bundle.js", self.call("/docs"))
        self.assertIn("Демопанель прогресса", self.call("/dashboard"))
        self.assertTrue(all(offer["demo"] for offer in self.call("/offers", token=token)))
        self.assertTrue(self.call("/smile/connect", {}, token)["smile_connected"])
        self.call("/rewards/claim", {"reward": "demo_thanks"}, token, 409)
        self.call("/payments/demo", {"day": "2026-04-31"}, token, 422)
        self.call("/payments/demo", {"day": "2026-04-01"}, token)
        self.call("/investigations/start", {"started_on": "2026-04-02"}, token)
        self.call("/investigations/clue", {"clue_id": "unknown"}, token, 422)
        for name in CLUES:
            self.assertTrue(self.call("/investigations/clue", {"clue_id": name}, token)["newly_collected"])
            self.assertFalse(self.call("/investigations/clue", {"clue_id": name}, token)["newly_collected"])

        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            payments = list(pool.map(lambda _: self.call("/payments/demo", {"day": "2026-04-02"}, token), range(8)))
        self.assertEqual(sum(payment["newly_registered"] for payment in payments), 1)
        self.call("/investigations/complete", {}, token, 409)
        for day in ("2026-04-05", "2026-04-15"):
            self.call("/payments/demo", {"day": day}, token)
        completed = self.call("/investigations/complete", {}, token)
        self.assertEqual(completed["offer_payment_day_count"], 3)
        self.assertTrue(completed["completed"])
        self.call("/payments/demo", {"day": "2026-04-16"}, token)
        self.assertEqual(self.call("/investigations", token=token)[0]["payment_day_count"], 3)

        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            claims = list(pool.map(lambda _: self.call("/rewards/claim", {"reward": "demo_thanks"}, token), range(8)))
        self.assertEqual(sum(claim["newly_recorded"] for claim in claims), 1)
        self.assertEqual(claims[0]["test_thanks"], 50)
        self.assertEqual(self.call("/rewards/claim", {"reward": "investigation"}, token)["coins"], 100)
        self.stop_server()
        self.start_server()
        state = self.call("/player", token=token)
        self.assertEqual(len(state["rewards"]), 2)
        self.assertEqual(state["test_thanks_balance"], 50)
        self.assertEqual(state["payment_day_count"], 5)
        self.assertEqual(len(self.call("/dashboard/data", token="dashboard-test-token")["players"]), 1)

        recovered = self.call("/auth/demo", {"device_key": profile["device_key"]})
        self.assertEqual(recovered["player_id"], profile["player_id"])
        self.call("/player", token=token, status=401)
        self.assertEqual(self.call("/player", token=recovered["token"])["id"], profile["player_id"])

    def test_offline_snapshot_and_exclusive_window(self):
        token = self.call("/auth/demo", {})["token"]
        empty = self.call("/player/sync", {"case_started_on": "", "emulator_day": ""}, token)
        self.assertIsNone(empty["investigation"]["started_on"])
        late = {
            "case_started_on": "2026-04-01", "emulator_day": "2026-04-15",
            "payment_days": ["2026-04-01", "2026-04-02", "2026-04-15"],
            "case_payment_days": ["2026-04-01", "2026-04-02", "2026-04-15"],
            "clues": list(CLUES), "case_completed": True, "case_reward_claimed": True,
            "coins": 80, "xp": 50, "unlocked_decorations": ["lamp"],
        }
        self.call("/player/sync", dict(late, demo_reward_claimed=True), token, 409)
        self.assertEqual(self.call("/player", token=token)["payment_day_count"], 0)
        for _ in range(2):
            player = self.call("/player/sync", late, token)
            self.assertTrue(player["investigation"]["completed"])
            self.assertEqual(player["investigation"]["offer_payment_day_count"], 2)
            self.assertEqual(player["progress"]["coins"], 80)
            self.assertEqual(player["progress"]["xp"], 50)
            self.assertEqual(len(player["rewards"]), 1)
        self.call("/rewards/claim", {"reward": "demo_thanks"}, token, 409)

        token = self.call("/auth/demo", {})["token"]
        eligible = dict(late, demo_reward_claimed=True, payment_days=["2026-04-01", "2026-04-02", "2026-04-14"],
                        case_payment_days=["2026-04-01", "2026-04-02", "2026-04-14"])
        for _ in range(2):
            player = self.call("/player/sync", eligible, token)
            self.assertEqual(player["test_thanks_balance"], 50)
            self.assertEqual(player["progress"]["coins"], 80)
            self.assertEqual(len(player["rewards"]), 2)
        self.call("/player/sync", dict(late, case_payment_days=["2026-04-16"]), token, 422)


if __name__ == "__main__":
    unittest.main()
