import hmac
import json
import os
import secrets
from pathlib import Path
from typing import Annotated

from fastapi import Depends, FastAPI, HTTPException, Response
from fastapi.openapi.docs import get_swagger_ui_html
from fastapi.responses import FileResponse
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from fastapi.staticfiles import StaticFiles

from models import MAX_ENERGY, CaseStart, ClaimInput, ClueInput, DemoAuth, PaymentInput, Snapshot
from storage import (
    Storage, add_clue, case_status, complete_case, player_row, player_state,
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
    storage = Storage(path)
    dashboard_token = get_dashboard_token(path.parent)
    app = FastAPI(title="Бюро улыбок · демонстрационный API", version="1.0.0", docs_url=None, redoc_url=None)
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
    def auth(body: DemoAuth, response: Response):
        response.headers["Cache-Control"] = "no-store"
        return storage.auth_demo(body.device_key)

    @app.get("/player")
    def get_player(token: Token):
        with storage.transaction() as db:
            return player_state(db, storage.authenticate(db, token))

    @app.post("/player/sync")
    def sync(body: Snapshot, token: Token):
        with storage.transaction(write=True) as db:
            return sync_snapshot(db, storage.authenticate(db, token), body)

    @app.post("/smile/connect")
    def connect_smile(token: Token):
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            db.execute("UPDATE players SET smile_connected = 1 WHERE id = ?", (player["id"],))
        return {"smile_connected": True, "demo": True}

    @app.post("/payments/demo")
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
                progress = json.loads(player["progress"])
                progress["energy"] = MAX_ENERGY
                db.execute("UPDATE players SET smile_connected = 1, progress = ? WHERE id = ?",
                           (json.dumps(progress), player_id))
            return {"day": day, "newly_registered": registered, **player_state(db, player_row(db, player_id))}

    @app.get("/investigations")
    def investigations(token: Token):
        with storage.transaction() as db:
            return [case_status(db, storage.authenticate(db, token))]

    @app.post("/investigations/start")
    def start(body: CaseStart, token: Token):
        with storage.transaction(write=True) as db:
            player = start_case(db, storage.authenticate(db, token), body.started_on.isoformat())
            return case_status(db, player)

    @app.post("/investigations/clue")
    def clue(body: ClueInput, token: Token):
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            added = add_clue(db, player, body.clue_id)
            return {"newly_collected": added, **case_status(db, player)}

    @app.post("/investigations/complete")
    def complete(token: Token):
        with storage.transaction(write=True) as db:
            player = storage.authenticate(db, token)
            completed = complete_case(db, player)
            return {"newly_completed": completed, **case_status(db, player_row(db, player["id"]))}

    @app.post("/rewards/claim")
    def claim(body: ClaimInput, token: Token):
        with storage.transaction(write=True) as db:
            return record_reward(db, storage.authenticate(db, token), body.reward)

    @app.get("/offers")
    def offers(token: Token):
        with storage.transaction() as db:
            storage.authenticate(db, token)
        return OFFERS

    @app.get("/dashboard", include_in_schema=False)
    def dashboard():
        return FileResponse(ROOT / "dashboard.html")

    @app.get("/dashboard/data")
    def dashboard_data(token: Token, response: Response):
        if not dashboard_token or not hmac.compare_digest(token.encode(), dashboard_token.encode()):
            raise HTTPException(401, "Invalid dashboard token")
        response.headers["Cache-Control"] = "no-store"
        with storage.transaction() as db:
            players = db.execute("SELECT * FROM players ORDER BY created_at DESC, id").fetchall()
            return {"players": [player_state(db, player) for player in players]}

    return app
