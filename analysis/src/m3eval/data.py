"""Loading and validating episode CSVs written by the Unity runner and the CLI."""

from __future__ import annotations

from pathlib import Path

import pandas as pd

COLUMNS = [
    "level_id",
    "designer_label",
    "policy",
    "episode",
    "board_seed",
    "won",
    "moves_used",
    "moves_left",
    "move_limit",
    "final_score",
    "goal_progress",
    "cascades",
    "shuffles",
    "specials_created",
]

LABELS = ["easy", "medium", "hard"]


def load_episodes(*paths: Path) -> pd.DataFrame:
    frames = [pd.read_csv(path, dtype={"board_seed": "uint64"}) for path in paths]
    episodes = pd.concat(frames, ignore_index=True)
    missing = [column for column in COLUMNS if column not in episodes.columns]
    if missing:
        raise ValueError(f"episode files are missing columns: {missing}")
    episodes["won"] = episodes["won"].astype(bool)
    duplicated = episodes.duplicated(["level_id", "policy", "episode"])
    if duplicated.any():
        raise ValueError(f"{duplicated.sum()} duplicated (level, policy, episode) rows")
    return episodes
