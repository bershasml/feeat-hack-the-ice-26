from datetime import date
from typing import Annotated, Literal

from pydantic import BaseModel, BeforeValidator, ConfigDict, Field, StringConstraints

CASE_ID = "missing_smiles"
Clue = Literal["match3_clue", "words_clue", "academy_clue"]
CLUES: tuple[Clue, ...] = ("match3_clue", "words_clue", "academy_clue")
RewardKind = Literal["investigation", "demo_thanks"]
REWARDS = {
    "investigation": {"coins": 100, "xp": 50, "test_thanks": 0},
    "demo_thanks": {"coins": 0, "xp": 0, "test_thanks": 50},
}
REQUIRED_DAYS = 3
OFFER_DAYS = 14
MAX_ENERGY = 5


def parse_day(value):
    if isinstance(value, str) and len(value) == 10:
        result = date.fromisoformat(value)
        if result.isoformat() == value:
            return result
    raise ValueError("Date must have format YYYY-MM-DD")


Day = Annotated[date, BeforeValidator(parse_day)]
OptionalDay = Annotated[Day | None, BeforeValidator(lambda value: None if value == "" else value)]
Counter = Annotated[int, Field(strict=True, ge=0, le=2_147_483_647)]
Flag = Annotated[bool, Field(strict=True)]
ItemId = Annotated[str, StringConstraints(pattern=r"^[a-zA-Z0-9_.-]{1,64}$")]


class Payload(BaseModel):
    model_config = ConfigDict(extra="forbid")


class DemoAuth(Payload):
    device_key: Annotated[str, StringConstraints(pattern=r"^[a-zA-Z0-9_-]{32,128}$")] | None = None


class PaymentInput(Payload):
    day: Day


class CaseStart(Payload):
    started_on: Day


class ClueInput(Payload):
    clue_id: Clue


class ClaimInput(Payload):
    reward: RewardKind


class Snapshot(Payload):
    coins: Counter = 0
    xp: Counter = 0
    energy: Counter = MAX_ENERGY
    level: Counter = 1
    completed_quests: Counter = 0
    onboarding_seen: Flag = False
    emulator_day: OptionalDay = None
    unlocked_decorations: list[ItemId] = Field(default_factory=list, max_length=128)
    installed_decorations: list[ItemId] = Field(default_factory=list, max_length=128)
    smile_connected: Flag = False
    payment_days: list[Day] = Field(default_factory=list, max_length=10000)
    case_started_on: OptionalDay = None
    case_payment_days: list[Day] = Field(default_factory=list, max_length=10000)
    clues: list[Clue] = Field(default_factory=list, max_length=3)
    case_completed: Flag = False
    case_reward_claimed: Flag = False
    demo_reward_claimed: Flag = False
    demo_reward_claim_rule: Literal[1, 2] = 2
