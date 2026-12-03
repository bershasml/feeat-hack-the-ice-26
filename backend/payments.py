"""Local fixture for synthetic smile payment events."""

import argparse
from contextlib import closing, contextmanager
from datetime import datetime, timezone
from http import HTTPStatus
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
import re
import sqlite3
from urllib.parse import parse_qs, urlsplit


PURCHASE_ID = re.compile(r"demo-[A-Za-z0-9_-]{1,59}")
TIMESTAMP = re.compile(
    r"(?P<seconds>\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})"
    r"(?:\.(?P<fraction>\d{1,6}))?(?P<offset>Z|[+-](?:[01]\d|2[0-3]):[0-5]\d)"
)
PAGE_SIZE = 100
MAX_BODY_BYTES = 4096


@contextmanager
def open_database(path):
    with closing(sqlite3.connect(path)) as database:
        database.row_factory = sqlite3.Row
        with database:
            yield database


def initialize_database(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    with open_database(path) as database:
        database.execute(
            """CREATE TABLE IF NOT EXISTS payments (
                event_id INTEGER PRIMARY KEY,
                purchase_id TEXT NOT NULL UNIQUE,
                occurred_at TEXT NOT NULL,
                payment_date TEXT NOT NULL
            )"""
        )


def read_payment(payload):
    if not isinstance(payload, dict) or set(payload) != {"purchase_id", "occurred_at"}:
        raise ValueError("expected only purchase_id and occurred_at")

    purchase_id = payload["purchase_id"]
    if not isinstance(purchase_id, str) or not PURCHASE_ID.fullmatch(purchase_id):
        raise ValueError("purchase_id must start with demo- and use ASCII letters, numbers, - or _")
    occurred_at = payload["occurred_at"]
    match = TIMESTAMP.fullmatch(occurred_at) if isinstance(occurred_at, str) else None
    if not match or match["offset"] == "-00:00":
        raise ValueError("occurred_at must be an RFC 3339 timestamp with a known timezone")

    offset = "+00:00" if match["offset"] == "Z" else match["offset"]
    fraction = (match["fraction"] or "").ljust(6, "0")
    try:
        local_time = datetime.fromisoformat(f"{match['seconds']}.{fraction}{offset}")
        utc_time = local_time.astimezone(timezone.utc)
    except (ValueError, OverflowError) as error:
        raise ValueError("occurred_at must contain a valid calendar date and time") from error
    return purchase_id, utc_time.isoformat().replace("+00:00", "Z"), local_time.date().isoformat()


def serialize_payment(row):
    return dict(row, type="smile_payment.demo")


class PaymentRequestHandler(BaseHTTPRequestHandler):
    def do_GET(self):
        request = urlsplit(self.path)
        if request.path == "/health" and not request.query:
            self.send_json(HTTPStatus.OK, {"status": "ok"})
            return
        if request.path != "/payments":
            self.send_json(HTTPStatus.NOT_FOUND, {"error": "unknown endpoint"})
            return

        try:
            query = parse_qs(request.query, strict_parsing=True, keep_blank_values=True) if request.query else {}
            if not query.keys() <= {"after"}:
                raise ValueError("unexpected parameter")
            values = query.get("after", ["0"])
            if len(values) != 1 or not re.fullmatch(r"[0-9]{1,19}", values[0]):
                raise ValueError("invalid cursor")
            after = int(values[0])
            if after > (1 << 63) - 1:
                raise ValueError("cursor out of range")
        except ValueError:
            self.send_json(HTTPStatus.BAD_REQUEST, {"error": "after must be a single valid nonnegative event_id"})
            return

        with open_database(self.server.database) as database:
            rows = database.execute(
                "SELECT * FROM payments WHERE event_id > ? ORDER BY event_id LIMIT ?",
                (after, PAGE_SIZE),
            ).fetchall()
        events = [serialize_payment(row) for row in rows]
        self.send_json(HTTPStatus.OK, {"events": events, "next_cursor": events[-1]["event_id"] if events else after})

    def do_POST(self):
        if self.path != "/payments":
            self.send_json(HTTPStatus.NOT_FOUND, {"error": "unknown endpoint"})
            return
        if self.headers.get_content_type() != "application/json":
            self.send_json(HTTPStatus.UNSUPPORTED_MEDIA_TYPE, {"error": "expected application/json"})
            return

        try:
            size = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            size = 0
        if size > MAX_BODY_BYTES:
            self.send_json(HTTPStatus.REQUEST_ENTITY_TOO_LARGE, {"error": "request body too large"})
            return
        if size <= 0:
            self.send_json(HTTPStatus.BAD_REQUEST, {"error": "request body required"})
            return

        try:
            payload = json.loads(self.rfile.read(size))
        except (ValueError, RecursionError):
            self.send_json(HTTPStatus.BAD_REQUEST, {"error": "invalid JSON"})
            return
        try:
            purchase_id, occurred_at, payment_date = read_payment(payload)
        except ValueError as error:
            self.send_json(HTTPStatus.BAD_REQUEST, {"error": str(error)})
            return

        with open_database(self.server.database) as database:
            inserted = database.execute(
                """INSERT INTO payments (purchase_id, occurred_at, payment_date) VALUES (?, ?, ?)
                   ON CONFLICT(purchase_id) DO NOTHING""",
                (purchase_id, occurred_at, payment_date),
            ).rowcount == 1
            row = database.execute("SELECT * FROM payments WHERE purchase_id = ?", (purchase_id,)).fetchone()
        if row["occurred_at"] != occurred_at or row["payment_date"] != payment_date:
            self.send_json(HTTPStatus.CONFLICT, {"error": "purchase_id already exists with a different date or time"})
            return
        self.send_json(HTTPStatus.CREATED if inserted else HTTPStatus.OK, serialize_payment(row))

    def send_json(self, status, payload):
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)


class PaymentServer(ThreadingHTTPServer):
    def __init__(self, port, database):
        self.database = database
        super().__init__(("127.0.0.1", port), PaymentRequestHandler)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=8787)
    parser.add_argument("--db", type=Path, default=Path(__file__).resolve().parent / ".local" / "payments.sqlite3")
    args = parser.parse_args()
    if not 0 <= args.port <= 65535:
        parser.error("--port must be between 0 and 65535")
    initialize_database(args.db)
    with PaymentServer(args.port, args.db) as server:
        print(f"Demo payments API at http://127.0.0.1:{server.server_port}", flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
