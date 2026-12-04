import hmac
import json
import os
import secrets
import sqlite3
from pathlib import Path
from typing import Annotated

from fastapi import Depends, FastAPI, HTTPException, Query, Request, Response
from fastapi.exceptions import RequestValidationError
from fastapi.openapi.docs import get_swagger_ui_html
from fastapi.responses import FileResponse, JSONResponse
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from fastapi.staticfiles import StaticFiles

from models import MAX_ENERGY, CaseStart, ClaimInput, ClueInput, DemoAuth, PaymentInput, Snapshot
from protection import Limits, RateLimiter, RequestGuard, peer
from storage import (
    Storage, add_clue, case_status, check_payment_capacity, complete_case, player_row, player_state,
    record_reward, start_case, sync_snapshot,
)

ROOT = Path(__file__).resolve().parent
OFFERS = (
    {"id": "tasty_break", "title": "Вкусный перерыв", "category": "Еда и напитки",
     "description": "Пример предложения партнёра", "demo": True},
    {"id": "shopping", "title": "Покупки с выгодой", "category": "Покупки",
     "description": "Пример предложения для покупок", "demo": True},
)
bearer = HTTPBearer(auto_error=False)
Credentials = Annotated[HTTPAuthorizationCredentials | None, Depends(bearer)]


def get_dashboard_token(folder):
    if supplied := os.environ.get("BUREAU_DASHBOARD_TOKEN"):
        return supplied
    path = folder / "dashboard-token.txt"
    try:
        with path.open("x", encoding="utf-8") as token_file:
            token_file.write(secrets.token_urlsafe(24) + "\n")
    except FileExistsError:
        pass
    return path.read_text(encoding="utf-8").strip()


def require_bearer(credentials: Credentials) -> str:
    if credentials is None or not 1 <= len(credentials.credentials) <= 128:
        raise HTTPException(401, "Bearer token required", headers={"WWW-Authenticate": "Bearer"})
    return credentials.credentials


Token = Annotated[str, Depends(require_bearer)]


def create_app(db_path=None):
    path = Path(db_path or os.environ.get("BUREAU_DB_PATH", ROOT / ".data" / "bureau.sqlite3"))
    limits = Limits.from_env()
    rate = RateLimiter(limits.window_seconds, limits.max_buckets)
    storage = Storage(path, busy_ms=limits.sqlite_busy_ms, max_accounts=limits.max_accounts)
    dashboard_token = get_dashboard_token(path.parent)
    app = FastAPI(title="Бюро улыбок · демонстрационный API", version="1.0.0", docs_url=None, redoc_url=None)
    app.add_middleware(RequestGuard, limits=limits, rate=rate)

    @app.exception_handler(RequestValidationError)
    async def invalid_payload(request: Request, error: RequestValidationError):
        details = [{key: item[key] for key in ("loc", "type", "msg")} for item in error.errors()[:16]]
        return JSONResponse({"detail": details}, status_code=422)

    @app.exception_handler(sqlite3.OperationalError)
    async def sqlite_error(request: Request, error: sqlite3.OperationalError):
        code = getattr(error, "sqlite_errorcode", None)
        if (code is not None and (code & 0xFF) in (5, 6)) or str(error) in {
            "database is locked", "database table is locked",
        }:
            return JSONResponse({"detail": "Database temporarily busy"}, status_code=503,
                                headers={"Retry-After": "1"})
        raise error

    def limit_player(request: Request, token: Token):
        with storage.transaction() as db:
            player_id = storage.authenticate(db, token)["id"]
        path = request.url.path
        if path == "/payments/demo":
            group, maximum = "payment", limits.payment_player
        elif path == "/rewards/claim":
            group, maximum = "reward", limits.reward_player
        else:
            group, maximum = "player", limits.api_player
        rate.check((group, player_id, maximum))

    app.mount("/swagger-assets", StaticFiles(directory=ROOT / "swagger"), name="swagger-assets")

    @app.get("/docs", include_in_schema=False)
    def swagger():
        return get_swagger_ui_html(
            openapi_url=app.openapi_url, title=app.title, swagger_js_url="/swagger-assets/swagger-ui-bundle.js",
            swagger_css_url="/swagger-assets/swagger-ui.css", swagger_favicon_url="data:,",
        )

    @app.get("/health")
    def health():
        return {"status": "ok", "demo": True}

    @app.post("/auth/demo")
    def auth(body: DemoAuth, request: Request, response: Response):
        response.headers["Cache-Control"] = "no-store"
        address = peer(request.scope)
        return storage.auth_demo(body.device_key, lambda: rate.check(
            ("registration", address, limits.registration_ip),
            ("registrations", "", limits.registration_global),
        ))

    @app.get("/player", dependencies=[Depends(limit_player)])
    def get_player(token: Token):
        with storage.transaction() as db:
            return player_state(db, storage.authenticate(db, token))

    @app.post("/player/sync", dependencies=[Depends(limit_player)])
    def sync(body: Snapshot, token: Token):
        with storage.transaction(write=True) as db:
            return sync_snapshot(db, storage.authenticate(db, token), body, limits.max_payment_days)

    @app.post("/smile/connect", dependencies=[Depends(limit_player)])
    def connect_smile(token: Token):
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            db.execute("UPDATE players SET smile_connected = 1 WHERE id = ?", (player["id"],))
        return {"smile_connected": True, "demo": True}

    @app.post("/payments/demo", dependencies=[Depends(limit_player)])
    def payment(body: PaymentInput, token: Token):
        day = body.day.isoformat()
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            player_id = player["id"]
            started = player["case_started_on"]
            counted = bool(started and day >= started and not player["case_completed"])
            cursor = db.execute(
                "INSERT OR IGNORE INTO payments (player_id, day, counted_in_case) VALUES (?, ?, ?)",
                (player_id, day, int(counted)),
            )
            registered = cursor.rowcount == 1
            if registered:
                check_payment_capacity(db, player_id, limits.max_payment_days)
                progress = json.loads(player["progress"])
                progress["energy"] = MAX_ENERGY
                db.execute("UPDATE players SET smile_connected = 1, progress = ? WHERE id = ?",
                           (json.dumps(progress), player_id))
            return {"day": day, "newly_registered": registered, **player_state(db, player_row(db, player_id))}

    @app.get("/investigations", dependencies=[Depends(limit_player)])
    def investigations(token: Token):
        with storage.transaction() as db:
            return [case_status(db, storage.authenticate(db, token))]

    @app.post("/investigations/start", dependencies=[Depends(limit_player)])
    def start(body: CaseStart, token: Token):
        with storage.transaction(write=True) as db:
            player = start_case(db, storage.authenticate(db, token), body.started_on.isoformat())
            return case_status(db, player)

    @app.post("/investigations/clue", dependencies=[Depends(limit_player)])
    def clue(body: ClueInput, token: Token):
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            added = add_clue(db, player, body.clue_id)
            return {"newly_collected": added, **case_status(db, player)}

    @app.post("/investigations/complete", dependencies=[Depends(limit_player)])
    def complete(token: Token):
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            completed = complete_case(db, player)
            return {"newly_completed": completed, **case_status(db, player_row(db, player["id"]))}

    @app.post("/rewards/claim", dependencies=[Depends(limit_player)])
    def claim(body: ClaimInput, token: Token):
        with storage.transaction(write=True) as db:
            return record_reward(db, storage.authenticate(db, token), body.reward)

    @app.get("/offers", dependencies=[Depends(limit_player)])
    def offers(token: Token):
        with storage.transaction() as db:
            storage.authenticate(db, token)
        return OFFERS

    @app.get("/dashboard", include_in_schema=False)
    def dashboard():
        return FileResponse(ROOT / "dashboard.html", headers={
            "Cache-Control": "no-store", "X-Frame-Options": "DENY", "Referrer-Policy": "no-referrer",
        })

    @app.get("/dashboard/data")
    def dashboard_data(token: Token, response: Response, offset: int = Query(0, ge=0, le=2_147_483_647),
                       limit: int = Query(10, ge=1, le=25)):
        if not dashboard_token or not hmac.compare_digest(token.encode(), dashboard_token.encode()):
            raise HTTPException(401, "Invalid dashboard token")
        response.headers["Cache-Control"] = "no-store"
        with storage.transaction() as db:
            players = db.execute(
                "SELECT * FROM players ORDER BY created_at DESC, id LIMIT ? OFFSET ?", (limit, offset),
            ).fetchall()
            total = db.execute("SELECT COUNT(*) FROM players").fetchone()[0]
            return {"players": [player_state(db, player) for player in players], "total": total}

    return app
