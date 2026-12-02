"""Agents compared on held-out procedural levels, with intervals that resample the levels."""

from __future__ import annotations

from dataclasses import dataclass

import numpy as np
import pandas as pd

from m3eval.stats import percentile_interval
from m3eval.tiers import SINGLE_NAME, TierChoice, checkpoint_curve, choose_best

AGENTS = ("random", "greedy", "lookahead", "preview", "simulatedswap", SINGLE_NAME)
PAIRS = ((SINGLE_NAME, "greedy"), (SINGLE_NAME, "simulatedswap"), ("lookahead", "greedy"), ("greedy", "random"))
BOOTSTRAP_SAMPLES = 2000
BOOTSTRAP_SEED = 2026
CONFIDENCE = 0.95


@dataclass(frozen=True)
class HeldOut:
    """Agent and pair tables on the held-out levels, with the checkpoint that stands for PPO."""

    levels: int
    episodes_per_level: int
    checkpoints: int
    best: TierChoice
    agents: pd.DataFrame
    pairs: pd.DataFrame


def level_wins(episodes: pd.DataFrame) -> tuple[pd.DataFrame, int]:
    """Wins as a (level x agent) table, plus the episodes each agent plays on every level."""
    present = episodes[episodes["policy"].isin(AGENTS)]
    missing = [agent for agent in AGENTS if agent not in set(present["policy"])]
    if missing:
        raise ValueError(f"validation episodes are missing agents: {missing}")
    if (present.groupby(["level_id", "episode"])["board_seed"].nunique() != 1).any():
        raise ValueError("agents do not share one board seed on every validation episode")
    counts = present.groupby(["level_id", "policy"])["won"].agg(["sum", "size"])
    played = counts["size"].unstack("policy")
    if played.isna().any().any() or played.stack().nunique() != 1:
        raise ValueError("every agent must play the same number of episodes on every validation level")
    wins = counts["sum"].unstack("policy")[list(AGENTS)].astype(int)
    return wins, int(played.iloc[0, 0])


def level_draws(levels: int) -> np.ndarray:
    """Level indices drawn with replacement, one row per bootstrap sample."""
    generator = np.random.default_rng(BOOTSTRAP_SEED)
    return generator.integers(0, levels, size=(BOOTSTRAP_SAMPLES, levels))


def level_interval(per_level: np.ndarray, draws: np.ndarray) -> tuple[float, float]:
    """Percentile interval of the mean over resampled levels."""
    return percentile_interval(per_level[draws].mean(axis=1), CONFIDENCE)


def agent_table(wins: pd.DataFrame, per_level: int, policies: dict[str, str], draws: np.ndarray) -> pd.DataFrame:
    episodes = per_level * len(wins)
    rows = []
    for agent in AGENTS:
        low, high = level_interval(wins[agent].to_numpy() / per_level, draws)
        total = int(wins[agent].sum())
        rows.append(
            {
                "agent": agent,
                "policy": policies.get(agent, agent),
                "levels": len(wins),
                "episodes": episodes,
                "wins": total,
                "win_rate": total / episodes,
                "ci_low": low,
                "ci_high": high,
                "levels_winning_every_episode": int((wins[agent] == per_level).sum()),
                "levels_winning_no_episode": int((wins[agent] == 0).sum()),
            }
        )
    return pd.DataFrame(rows)


def pair_table(wins: pd.DataFrame, per_level: int, draws: np.ndarray) -> pd.DataFrame:
    """Win rate of the first agent minus the second, both resampled on the same drawn levels."""
    rows = []
    for agent, baseline in PAIRS:
        ahead = (wins[agent] - wins[baseline]).to_numpy()
        low, high = level_interval(ahead / per_level, draws)
        rows.append(
            {
                "agent": agent,
                "baseline": baseline,
                "difference": int(ahead.sum()) / (per_level * len(wins)),
                "ci_low": low,
                "ci_high": high,
            }
        )
    return pd.DataFrame(rows)


def held_out(heuristics: pd.DataFrame, checkpoints: pd.DataFrame, baselines: pd.DataFrame) -> HeldOut:
    """Win rates and paired differences on held-out levels; PPO is its best checkpoint on those same levels."""
    curve = checkpoint_curve(checkpoints)
    best = choose_best(curve)[0]
    chosen = checkpoints[checkpoints["policy"] == best.checkpoint].assign(policy=best.name)
    wins, per_level = level_wins(pd.concat([heuristics, baselines, chosen], ignore_index=True))
    draws = level_draws(len(wins))
    return HeldOut(
        levels=len(wins),
        episodes_per_level=per_level,
        checkpoints=len(curve),
        best=best,
        agents=agent_table(wins, per_level, {best.name: best.checkpoint}, draws),
        pairs=pair_table(wins, per_level, draws),
    )
