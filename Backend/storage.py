import hashlib
import json
import secrets
import sqlite3
from contextlib import contextmanager
from datetime import date
from pathlib import Path

from fastapi import HTTPException

from models import CASE_ID, CLUES, OFFER_DAYS, REQUIRED_DAYS, REWARDS, Snapshot

SCHEMA = """
CREATE TABLE IF NOT EXISTS players (
    id TEXT PRIMARY KEY,
    device_hash TEXT UNIQUE NOT NULL,
    token_hash TEXT UNIQUE NOT NULL,
    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    smile_connected INTEGER NOT NULL DEFAULT 0,
    case_started_on TEXT,
    case_completed INTEGER NOT NULL DEFAULT 0,
    progress TEXT NOT NULL DEFAULT '{}'
);
CREATE TABLE IF NOT EXISTS payments (
    player_id TEXT NOT NULL REFERENCES players(id),
    day TEXT NOT NULL,
    counted_in_case INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (player_id, day)
);
CREATE TABLE IF NOT EXISTS clues (
    player_id TEXT NOT NULL REFERENCES players(id),
    clue_id TEXT NOT NULL,
    PRIMARY KEY (player_id, clue_id)
);
CREATE TABLE IF NOT EXISTS rewards (
    player_id TEXT NOT NULL REFERENCES players(id),
    kind TEXT NOT NULL,
    claimed_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (player_id, kind)
);
"""


def digest(secret):
    return hashlib.sha256(secret.encode("utf-8")).hexdigest()


class Storage:
    def __init__(self, path: Path, *, busy_ms=1000, max_accounts=500):
        self.path = path
        self.busy_ms = busy_ms
        self.max_accounts = max_accounts
        path.parent.mkdir(parents=True, exist_ok=True)
        connection = self.connect()
        try:
            connection.execute("PRAGMA journal_mode = WAL")
            connection.executescript(SCHEMA)
        finally:
            connection.close()

    def connect(self):
        connection = sqlite3.connect(self.path, timeout=self.busy_ms / 1000)
        try:
            connection.row_factory = sqlite3.Row
            connection.execute("PRAGMA foreign_keys = ON")
            return connection
        except BaseException:
            connection.close()
            raise

    @contextmanager
    def transaction(self, *, write=False):
        connection = self.connect()
        try:
            connection.execute("BEGIN IMMEDIATE" if write else "BEGIN")
            yield connection
            connection.commit()
        finally:
            connection.close()

    def auth_demo(self, device_key, allow_registration):
        token = secrets.token_urlsafe(32)
        device_key = device_key or secrets.token_urlsafe(32)
        device_hash = digest(device_key)
        with self.transaction(write=True) as db:
            row = db.execute("SELECT id FROM players WHERE device_hash = ?", (device_hash,)).fetchone()
            if row is None:
                allow_registration()
                if db.execute("SELECT COUNT(*) FROM players").fetchone()[0] >= self.max_accounts:
                    raise HTTPException(409, "Demo account capacity reached")
                player_id = secrets.token_hex(8)
                db.execute(
                    "INSERT INTO players (id, device_hash, token_hash) VALUES (?, ?, ?)",
                    (player_id, device_hash, digest(token)),
                )
            else:
                player_id = row["id"]
                db.execute("UPDATE players SET token_hash = ? WHERE id = ?", (digest(token), player_id))
        return {"player_id": player_id, "device_key": device_key, "token": token}

    def authenticate(self, db, token):
        row = db.execute("SELECT * FROM players WHERE token_hash = ?", (digest(token),)).fetchone()
        if row is None:
            raise HTTPException(401, "Invalid demo token", headers={"WWW-Authenticate": "Bearer"})
        return row


def player_row(db, player_id):
    return db.execute("SELECT * FROM players WHERE id = ?", (player_id,)).fetchone()


def payment_rows(db, player_id):
    return db.execute("SELECT day, counted_in_case FROM payments WHERE player_id = ? ORDER BY day", (player_id,)).fetchall()


def case_status(db, player):
    player_id = player["id"]
    started = player["case_started_on"]
    clues = {r["clue_id"] for r in db.execute("SELECT clue_id FROM clues WHERE player_id = ?", (player_id,))}
    payments = payment_rows(db, player_id)
    days = [row["day"] for row in payments if row["counted_in_case"]]
    offer_days = 0
    best_streak = 0
    if started:
        start = date.fromisoformat(started)
        streak = 0
        previous = None
        for row in payments:
            day = date.fromisoformat(row["day"])
            if not 0 <= (day - start).days < OFFER_DAYS:
                continue
            offer_days += 1
            streak = streak + 1 if previous is not None and (day - previous).days == 1 else 1
            best_streak = max(best_streak, streak)
            previous = day
    completed = bool(player["case_completed"])
    return {
        "id": CASE_ID, "title": "Тайна пропавших улыбок", "started_on": started,
        "completed": completed, "required_clues": list(CLUES),
        "clues": [clue for clue in CLUES if clue in clues],
        "payment_days": days, "payment_day_count": len(days), "required_payment_days": REQUIRED_DAYS,
        "offer_payment_day_count": offer_days, "offer_payment_streak": best_streak,
        "offer_duration_days": OFFER_DAYS,
        "can_complete": bool(started and not completed and len(clues) == len(CLUES) and len(days) >= REQUIRED_DAYS),
    }


def player_state(db, player):
    player_id = player["id"]
    payments = [r["day"] for r in payment_rows(db, player_id)]
    claims = [
        {"reward": r["kind"], "claimed_at": r["claimed_at"], **REWARDS[r["kind"]]}
        for r in db.execute("SELECT kind, claimed_at FROM rewards WHERE player_id = ? ORDER BY claimed_at, kind", (player_id,))
    ]
    case = case_status(db, player)
    claimed = {receipt["reward"] for receipt in claims}
    return {
        "id": player_id, "name": f"Детектив {player_id[:8]}", "created_at": player["created_at"],
        "smile_connected": bool(player["smile_connected"]), "payment_days": payments,
        "payment_day_count": len(payments), "investigation": case, "rewards": claims,
        "can_claim_investigation_reward": case["completed"] and "investigation" not in claimed,
        "can_claim_demo_reward": (case["completed"] and case["offer_payment_streak"] >= REQUIRED_DAYS
                                  and "demo_thanks" not in claimed),
        "test_thanks_balance": sum(receipt["test_thanks"] for receipt in claims),
        "progress": json.loads(player["progress"]),
    }


def start_case(db, player, day):
    started = player["case_started_on"]
    player_id = player["id"]
    if started and started != day:
        raise HTTPException(409, "Investigation already has a different start date")
    if not started:
        db.execute("UPDATE players SET case_started_on = ? WHERE id = ?", (day, player_id))
        db.execute("UPDATE payments SET counted_in_case = 1 WHERE player_id = ? AND day = ?", (player_id, day))
    return player_row(db, player_id)


def add_clue(db, player, clue_id):
    if not player["case_started_on"]:
        raise HTTPException(409, "Start the investigation first")
    player_id = player["id"]
    if player["case_completed"]:
        return False
    cursor = db.execute("INSERT OR IGNORE INTO clues (player_id, clue_id) VALUES (?, ?)", (player_id, clue_id))
    return cursor.rowcount == 1


def complete_case(db, player):
    if player["case_completed"]:
        return False
    if not case_status(db, player)["can_complete"]:
        raise HTTPException(409, "Investigation requires all three clues and three different payment days")
    db.execute("UPDATE players SET case_completed = 1 WHERE id = ?", (player["id"],))
    return True


def record_reward(db, player, kind, *, legacy_import=False):
    player_id = player["id"]
    receipt = db.execute("SELECT claimed_at FROM rewards WHERE player_id = ? AND kind = ?", (player_id, kind)).fetchone()
    if receipt is not None:
        return {"reward": kind, "newly_recorded": False, "claimed_at": receipt["claimed_at"], **REWARDS[kind]}
    case = case_status(db, player)
    if not case["completed"]:
        raise HTTPException(409, "Complete the investigation first")
    if kind == "demo_thanks" and case["offer_payment_streak"] < REQUIRED_DAYS:
        start = date.fromisoformat(case["started_on"])
        legacy_days = sum(0 <= (date.fromisoformat(day) - start).days < OFFER_DAYS for day in case["payment_days"])
        if not legacy_import or legacy_days < REQUIRED_DAYS:
            raise HTTPException(409, "Requires three consecutive payment days within the first 14 days")
    db.execute("INSERT INTO rewards (player_id, kind) VALUES (?, ?)", (player_id, kind))
    receipt = db.execute("SELECT claimed_at FROM rewards WHERE player_id = ? AND kind = ?", (player_id, kind)).fetchone()
    return {"reward": kind, "newly_recorded": True, "claimed_at": receipt["claimed_at"], **REWARDS[kind]}


def check_payment_capacity(db, player_id, max_days):
    count = db.execute("SELECT COUNT(*) FROM payments WHERE player_id = ?", (player_id,)).fetchone()[0]
    if count > max_days:
        raise HTTPException(409, "Demo payment history capacity reached")


def sync_snapshot(db, player, incoming: Snapshot, max_days):
    player_id = player["id"]
    if not incoming.case_started_on and (
        incoming.clues or incoming.case_payment_days or incoming.case_completed
        or incoming.case_reward_claimed or incoming.demo_reward_claimed
    ):
        raise HTTPException(422, "Investigation progress requires a start date")
    payment_days = {day.isoformat() for day in incoming.payment_days}
    case_days = {day.isoformat() for day in incoming.case_payment_days}
    started = incoming.case_started_on.isoformat() if incoming.case_started_on else None
    if started is not None and (case_days - payment_days or any(day < started for day in case_days)):
        raise HTTPException(422, "Investigation payment days must be registered and on or after the start")

    inserted = db.executemany("INSERT OR IGNORE INTO payments (player_id, day) VALUES (?, ?)",
                              ((player_id, day) for day in payment_days)).rowcount
    if inserted:
        check_payment_capacity(db, player_id, max_days)
    if started is not None:
        player = start_case(db, player, started)
        db.executemany("UPDATE payments SET counted_in_case = 1 WHERE player_id = ? AND day = ?",
                       ((player_id, day) for day in case_days))
        for clue_id in incoming.clues:
            add_clue(db, player, clue_id)
        if incoming.case_completed:
            complete_case(db, player)
            player = player_row(db, player_id)
        if incoming.case_reward_claimed:
            record_reward(db, player, "investigation")
        if incoming.demo_reward_claimed:
            record_reward(db, player, "demo_thanks", legacy_import=incoming.demo_reward_claim_rule == 1)

    progress = incoming.model_dump(mode="json", include={
        "coins", "xp", "energy", "level", "completed_quests", "onboarding_seen",
        "emulator_day", "unlocked_decorations", "installed_decorations",
    })
    db.execute("UPDATE players SET progress = ?, smile_connected = MAX(smile_connected, ?) WHERE id = ?",
               (json.dumps(progress), int(incoming.smile_connected or bool(payment_days)), player_id))
    return player_state(db, player_row(db, player_id))
