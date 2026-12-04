import concurrent.futures
import http.client
import json
import sqlite3
import socket
import time
import unittest
from collections import Counter
from contextlib import closing
from unittest.mock import patch

from fastapi import HTTPException

from models import CLUES
from protection import RateLimiter
from test_server import LocalServerTest


class GuardTestServer(LocalServerTest):
    def request(self, route, *, data=None, token=None, forwarded=None, chunks=None):
        connection = http.client.HTTPConnection("127.0.0.1", self.port, timeout=5)
        headers = {"Content-Type": "application/json"}
        if token is not None:
            headers["Authorization"] = "Bearer " + token
        if forwarded is not None:
            headers["X-Forwarded-For"] = forwarded
        body = chunks if chunks is not None else json.dumps(data).encode() if data is not None else None
        try:
            connection.request("GET" if body is None else "POST", route, body, headers, encode_chunked=chunks is not None)
            with connection.getresponse() as response:
                document = json.loads(response.read())
                retry = response.getheader("Retry-After")
                if response.status in (429, 503):
                    self.assertGreaterEqual(int(retry), 1)
                return response.status, document
        finally:
            connection.close()

    def counts(self):
        with closing(sqlite3.connect(self.environment["BUREAU_DB_PATH"])) as db:
            self.assertEqual(db.execute("PRAGMA integrity_check").fetchone()[0], "ok")
            return tuple(db.execute(f"SELECT COUNT(*) FROM {table}").fetchone()[0]
                         for table in ("players", "payments", "clues", "rewards"))

    def outcome(self, label, result, expected, database):
        self.assertEqual(dict(result), expected, label)
        self.assertEqual(self.counts(), database, label)
        print(f"\n{label}: HTTP {dict(sorted(result.items()))}, SQLite players/payments/clues/rewards={database}",
              flush=True)


class DefaultProtectionTests(GuardTestServer):
    def test_1000_authenticated_reads(self):
        token = self.call("/auth/demo", {})["token"]
        result = Counter(self.request("/player", token=token)[0] for _ in range(1000))
        self.outcome("1000 reads", result, {200: 120, 429: 880}, (1, 0, 0, 0))

    def test_1000_registrations_with_forwarded_headers(self):
        result = Counter(self.request("/auth/demo", data={}, forwarded=f"198.51.{i // 256}.{i % 256}")[0]
                         for i in range(1000))
        self.outcome("1000 registration attempts", result, {200: 5, 429: 995}, (5, 0, 0, 0))
        records = self.log_path.read_text(encoding="utf-8")
        self.assertIn("security_event=registration_limited", records)
        self.assertIn("security_event=auth_rate_limited", records)
        self.assertNotIn("198.51.", records)

    def test_concurrent_users_payments_and_claims(self):
        profiles = [self.call("/auth/demo", {}) for _ in range(4)]
        for profile in profiles:
            self.call("/player/sync", {
                "case_started_on": "2026-06-01", "clues": list(CLUES),
                "payment_days": ["2026-06-01", "2026-06-02"],
                "case_payment_days": ["2026-06-01", "2026-06-02"],
            }, profile["token"])

        tokens = [profile["token"] for _ in range(9) for profile in profiles]
        with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
            payments = list(pool.map(lambda t: self.request("/payments/demo", data={"day": "2026-06-03"}, token=t), tokens))
        self.assertEqual(sum(body.get("newly_registered", False) for _, body in payments), 4)
        self.outcome("36 concurrent payments (4 users)", Counter(code for code, _ in payments),
                     {200: 36}, (4, 12, 12, 0))
        for profile in profiles:
            self.call("/investigations/complete", {}, profile["token"])

        tokens += [profile["token"] for _ in range(4) for profile in profiles]
        with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
            claims = list(pool.map(lambda t: self.request("/rewards/claim", data={"reward": "demo_thanks"}, token=t), tokens))
        self.assertEqual(sum(body.get("newly_recorded", False) for _, body in claims), 4)
        self.outcome("52 concurrent claims (4 users)", Counter(code for code, _ in claims),
                     {200: 40, 429: 12}, (4, 12, 12, 4))
        for profile in profiles:
            self.assertEqual(self.call("/player", token=profile["token"])["test_thanks_balance"], 50)

    def test_body_auth_validation_and_offline_boundary(self):
        profile = self.call("/auth/demo", {})
        other = self.call("/auth/demo", {})
        token = profile["token"]
        attacks = [
            self.request("/player/sync", data={"padding": "x" * (330 * 1024)}, token=token),
            self.request("/player/sync", chunks=(b"x" * 1024 for _ in range(330)), token=token),
            self.request("/player", token="wrong-token"),
            self.request("/dashboard/data", token=token),
            self.request("/player/sync", data={"player_id": other["player_id"], "test_thanks_balance": 150}, token=token),
            self.request("/player/sync", data={"energy": 999}, token=token),
            self.request("/player/sync", data={"unlocked_decorations": ["lamp"] * 129}, token=token),
        ]
        self.outcome("Oversize, invalid auth and payloads", Counter(code for code, _ in attacks),
                     {413: 2, 401: 2, 422: 3}, (2, 0, 0, 0))
        mirror = self.call("/player/sync", {"coins": 500000, "xp": 200000}, token)
        self.assertEqual((mirror["progress"]["coins"], mirror["progress"]["xp"]), (500000, 200000))
        self.assertEqual(mirror["test_thanks_balance"], 0)
        self.assertEqual(self.call("/player", token=other["token"])["progress"], {})
        self.assertEqual(self.call("/dashboard/data?offset=1&limit=1", token="dashboard-test-token")["total"], 2)
        records = self.log_path.read_text(encoding="utf-8")
        for event in ("auth_failed", "body_too_large", "invalid_request"):
            self.assertIn("security_event=" + event, records)
        for sensitive in (token, profile["device_key"], "wrong-token", "dashboard-test-token"):
            self.assertNotIn(sensitive, records)


class AccountCapacityTests(GuardTestServer):
    settings = {"BUREAU_MAX_ACCOUNTS": "3", "BUREAU_REGISTRATION_IP": "20", "BUREAU_AUTH_IP": "20"}

    def test_capacity_with_concurrency_and_existing_device(self):
        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            calls = list(pool.map(lambda _: self.request("/auth/demo", data={}), range(8)))
        self.outcome("Account cap", Counter(code for code, _ in calls), {200: 3, 409: 5}, (3, 0, 0, 0))
        profile = next(body for code, body in calls if code == 200)
        recovered = self.call("/auth/demo", {"device_key": profile["device_key"]})
        self.assertEqual(recovered["player_id"], profile["player_id"])
        self.call("/player", token=profile["token"], status=401)
        self.assertEqual(self.call("/player", token=recovered["token"])["id"], profile["player_id"])
        self.assertEqual(self.counts(), (3, 0, 0, 0))


class SharedQuotaTests(GuardTestServer):
    settings = {"BUREAU_REGISTRATION_GLOBAL": "2", "BUREAU_REQUEST_GLOBAL": "12",
                "BUREAU_AUTH_IP": "20", "BUREAU_WINDOW_SECONDS": "2"}

    def test_global_registration_and_recovery(self):
        result = Counter(self.request("/auth/demo", data={})[0] for _ in range(4))
        self.outcome("Global registration quota (2/2 sec)", result, {200: 2, 429: 2}, (2, 0, 0, 0))
        reads = Counter(self.request("/health")[0] for _ in range(12))
        self.outcome("Global request quota (12/2 sec)", reads, {200: 7, 429: 5}, (2, 0, 0, 0))
        time.sleep(2.1)
        self.call("/health")
        self.call("/auth/demo", {})
        self.assertEqual(self.counts(), (3, 0, 0, 0))
        print("Recovery after window: HTTP 200 on health and registration", flush=True)


class OverloadTests(GuardTestServer):
    settings = {"BUREAU_MAX_IN_FLIGHT": "2", "BUREAU_BODY_TIMEOUT_SECONDS": "2",
                "BUREAU_SQLITE_BUSY_MS": "120", "BUREAU_MAX_PAYMENT_DAYS": "1"}

    def test_overload_slow_upload_and_sqlite_lock(self):
        with socket.create_connection(("127.0.0.1", self.port), timeout=5) as first, socket.create_connection(
            ("127.0.0.1", self.port), timeout=5,
        ) as second:
            for stream in (first, second):
                stream.sendall(b"POST /auth/demo HTTP/1.1\r\nHost: localhost\r\nContent-Length: 10\r\n\r\n{")
            time.sleep(.15)
            overload = Counter(self.request("/health")[0] for _ in range(16))
            self.outcome("In-flight saturation", overload, {503: 16}, (0, 0, 0, 0))
            for stream in (first, second):
                with http.client.HTTPResponse(stream) as response:
                    response.begin()
                    self.assertEqual(response.status, 408)
        self.call("/health")
        with closing(sqlite3.connect(self.environment["BUREAU_DB_PATH"])) as db:
            db.execute("BEGIN IMMEDIATE")
            self.assertEqual(self.request("/auth/demo", data={})[0], 503)
            db.rollback()
        profile = self.call("/auth/demo", {})
        self.call("/payments/demo", {"day": "2026-06-01"}, profile["token"])
        self.call("/player/sync", {"payment_days": ["2026-06-02"]}, profile["token"], 409)
        self.call("/payments/demo", {"day": "2026-06-02"}, profile["token"], 409)
        self.assertEqual(self.counts(), (1, 1, 0, 0))
        records = self.log_path.read_text(encoding="utf-8")
        for event in ("request_overload", "body_timeout", "database_busy"):
            self.assertIn("security_event=" + event, records)
        print("Slow body: 2 x 408; SQLite lock: 1 x 503; recovery: 200; history cap: 2 x 409", flush=True)


class LimiterStateTests(unittest.TestCase):
    def test_capacity_rejects_new_keys_and_expires(self):
        rate = RateLimiter(60, capacity=2)
        with patch("protection.time.monotonic", side_effect=[10, 11, 12, 13, 73]):
            rate.check(("ip", "a", 1))
            rate.check(("ip", "b", 1))
            for identity in ("c", "a"):
                with self.assertRaises(HTTPException) as caught:
                    rate.check(("ip", identity, 1))
                self.assertEqual(caught.exception.status_code, 429)
            rate.check(("ip", "c", 1))
        self.assertEqual(list(rate.buckets), [("ip", "c")])

