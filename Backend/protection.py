import asyncio
import logging
import math
import os
import time
from collections import OrderedDict, deque
from dataclasses import dataclass
from threading import Lock

from fastapi import HTTPException
from fastapi.responses import JSONResponse

logger = logging.getLogger("uvicorn.error")


@dataclass(frozen=True)
class Limits:
    window_seconds: int = 60
    registration_ip: int = 5
    registration_global: int = 60
    auth_ip: int = 10
    payment_player: int = 10
    reward_player: int = 10
    api_player: int = 120
    request_ip: int = 480
    request_global: int = 1800
    dashboard_ip: int = 24
    max_accounts: int = 500
    max_buckets: int = 8192
    max_body_bytes: int = 320 * 1024
    max_in_flight: int = 24
    body_timeout_seconds: int = 3
    sqlite_busy_ms: int = 1000
    max_payment_days: int = 10000

    @classmethod
    def from_env(cls):
        values = {}
        for name, default in vars(cls()).items():
            variable = "BUREAU_" + name.upper()
            value = int(os.environ.get(variable, default))
            if value < 1:
                raise ValueError(f"{variable} must be positive")
            values[name] = value
        return cls(**values)


class RateLimiter:
    def __init__(self, window, capacity):
        self.window = window
        self.capacity = capacity
        self.buckets = OrderedDict()
        self.lock = Lock()

    def check(self, *rules):
        with self.lock:
            now = time.monotonic()
            boundary = now - self.window

            # Порядок ключей совпадает со временем последнего принятого запроса
            while self.buckets and next(iter(self.buckets.values()))[-1] <= boundary:
                self.buckets.popitem(last=False)

            new_keys = 0
            retry = 0
            for group, identity, maximum in rules:
                history = self.buckets.get((group, identity))
                if history is None:
                    new_keys += 1
                    continue
                while history and history[0] <= boundary:
                    history.popleft()
                if len(history) >= maximum:
                    retry = max(retry, math.ceil(history[0] + self.window - now))

            if retry:
                raise HTTPException(429, "Request limit reached", headers={"Retry-After": str(retry)})
            if len(self.buckets) + new_keys > self.capacity:
                oldest = next(iter(self.buckets.values()), None)
                wait = max(1, math.ceil(oldest[-1] + self.window - now)) if oldest else self.window
                raise HTTPException(429, "Rate limiter capacity reached", headers={"Retry-After": str(wait)})

            for group, identity, _ in rules:
                key = (group, identity)
                self.buckets.setdefault(key, deque()).append(now)
                self.buckets.move_to_end(key)


def peer(scope):
    client = scope.get("client")
    return client[0] if client else "unknown"


class RequestGuard:
    def __init__(self, app, limits, rate):
        self.app = app
        self.limits = limits
        self.rate = rate
        self.in_flight = 0
        self.log_windows = {}

    def log(self, event):
        now = time.monotonic()
        last, suppressed = self.log_windows.get(event, (now - 5, 0))
        if now - last >= 5:
            logger.warning("security_event=%s suppressed_since_previous=%d", event, suppressed)
            self.log_windows[event] = (now, 0)
        else:
            self.log_windows[event] = (last, suppressed + 1)

    async def __call__(self, scope, receive, send):
        if scope["type"] != "http":
            return await self.app(scope, receive, send)

        path = scope["path"]
        address = peer(scope)
        rules = [("global", "", self.limits.request_global), ("ip", address, self.limits.request_ip)]
        if path.rstrip("/") == "/auth/demo":
            rules.append(("auth", address, self.limits.auth_ip))
        if path.rstrip("/") == "/dashboard/data":
            rules.append(("dashboard", address, self.limits.dashboard_ip))

        async def reject(status, detail, headers=None):
            response = JSONResponse({"detail": detail}, status_code=status, headers=headers)
            await response(scope, receive, send)

        try:
            self.rate.check(*rules)
        except HTTPException as error:
            self.log("auth_rate_limited" if path.rstrip("/") == "/auth/demo" else "request_rate_limited")
            return await reject(error.status_code, error.detail, error.headers)

        if self.in_flight >= self.limits.max_in_flight:
            self.log("request_overload")
            return await reject(503, "Server temporarily busy", {"Retry-After": "1"})

        self.in_flight += 1
        try:
            try:
                body = await asyncio.wait_for(self.read_body(scope, receive), self.limits.body_timeout_seconds)
            except asyncio.TimeoutError:
                self.log("body_timeout")
                return await reject(408, "Request body timed out", {"Connection": "close"})
            except HTTPException as error:
                self.log("body_too_large" if error.status_code == 413 else "invalid_request")
                return await reject(error.status_code, error.detail)
            if body is None:
                return

            async def replay():
                nonlocal body
                if body is None:
                    return await receive()
                message = {"type": "http.request", "body": body, "more_body": False}
                body = None
                return message

            async def audited_send(message):
                if message["type"] == "http.response.start":
                    event = {
                        400: "invalid_request",
                        401: "auth_failed",
                        409: "registration_capacity" if path == "/auth/demo" else None,
                        422: "invalid_request",
                        429: "registration_limited" if path == "/auth/demo" else "player_rate_limited",
                        503: "database_busy",
                    }.get(message["status"])
                    if event:
                        self.log(event)
                await send(message)

            return await self.app(scope, replay, audited_send)
        finally:
            self.in_flight -= 1

    async def read_body(self, scope, receive):
        for key, value in scope["headers"]:
            if key == b"content-length":
                if len(value) > 20 or not value.isdigit():
                    raise HTTPException(400, "Invalid Content-Length")
                if int(value) > self.limits.max_body_bytes:
                    raise HTTPException(413, "Request body too large")
        buffer = bytearray()
        while True:
            message = await receive()
            if message["type"] == "http.disconnect":
                return None
            chunk = message.get("body", b"")
            if len(buffer) + len(chunk) > self.limits.max_body_bytes:
                raise HTTPException(413, "Request body too large")
            buffer.extend(chunk)
            if not message.get("more_body", False):
                return bytes(buffer)

