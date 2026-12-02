"""Choosing PPO checkpoints as skill tiers from held-out validation levels."""

from __future__ import annotations

import re
from dataclasses import dataclass

import pandas as pd

CHECKPOINT = re.compile(r"checkpoint-(\d+)$")
TIER_NAMES = ("ppo-novice", "ppo-intermediate", "ppo-expert")
SINGLE_NAME = "ppo"
TIER_FRACTIONS = (1 / 3, 2 / 3, 1.0)


@dataclass(frozen=True)
class TierChoice:
    name: str
    checkpoint: str
    steps: int
    validation_win_rate: float


def checkpoint_curve(validation: pd.DataFrame) -> pd.DataFrame:
    """Mean win rate over validation levels for each checkpoint, ordered by training steps."""
    checkpoints = validation[validation["policy"].str.match(CHECKPOINT.pattern)]
    per_level = checkpoints.groupby(["policy", "level_id"])["won"].mean().reset_index()
    curve = per_level.groupby("policy")["won"].mean().rename("win_rate").reset_index()
    curve["steps"] = curve["policy"].map(lambda name: int(CHECKPOINT.match(name).group(1)))
    return curve.sort_values("steps").reset_index(drop=True)


def anchors(validation: pd.DataFrame, names: tuple[str, ...]) -> dict[str, float]:
    present = validation[validation["policy"].isin(names)]
    per_level = present.groupby(["policy", "level_id"])["won"].mean().reset_index()
    return per_level.groupby("policy")["won"].mean().to_dict()


def choose_tiers(curve: pd.DataFrame) -> list[TierChoice]:
    first = curve.iloc[0]["win_rate"]
    best_index = int(curve["win_rate"].idxmax())
    best = curve.loc[best_index, "win_rate"]
    choices = []
    for name, fraction in zip(TIER_NAMES, TIER_FRACTIONS, strict=True):
        if fraction == 1.0:
            row = curve.loc[best_index]
        else:
            target = first + fraction * (best - first)
            candidates = curve.loc[:best_index]
            row = candidates.loc[(candidates["win_rate"] - target).abs().idxmin()]
        choices.append(TierChoice(name, row["policy"], int(row["steps"]), float(row["win_rate"])))
    return choices


def choose_best(curve: pd.DataFrame) -> list[TierChoice]:
    """The single best checkpoint, for when the run is not spread enough to form tiers."""
    row = curve.loc[int(curve["win_rate"].idxmax())]
    return [TierChoice(SINGLE_NAME, row["policy"], int(row["steps"]), float(row["win_rate"]))]


def has_duplicate_checkpoints(choices: list[TierChoice]) -> bool:
    return len({choice.checkpoint for choice in choices}) < len(choices)
