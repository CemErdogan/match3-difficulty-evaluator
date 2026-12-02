"""Skill curves: win rate of a random/lookahead mixture as the share of lookahead moves goes from 0 to 1."""

from __future__ import annotations

import numpy as np
import pandas as pd
from scipy import stats as scipy_stats

from m3eval.data import LABELS
from m3eval.stats import percentile_interval

SKILL_PREFIX = "skill-"
TARGET = 0.5
BOOTSTRAP_SAMPLES = 2000
BOOTSTRAP_SEED = 2026
CONFIDENCE = 0.95


def skill_of(policy: pd.Series) -> pd.Series:
    return policy.str.removeprefix(SKILL_PREFIX).astype(float)


def curve_matrix(episodes: pd.DataFrame, level: str) -> tuple[np.ndarray, np.ndarray]:
    """Wins as an (episode x skill) matrix for one level, plus the sorted skill grid."""
    rows = episodes[episodes["level_id"] == level].assign(skill=lambda frame: skill_of(frame["policy"]))
    wide = rows.pivot(index="episode", columns="skill", values="won").sort_index(axis=1)
    if wide.isna().any().any():
        raise ValueError(f"level {level} has missing skill episodes")
    return wide.to_numpy(dtype=float), wide.columns.to_numpy(dtype=float)


def monotone(values: np.ndarray) -> np.ndarray:
    """Pool-adjacent-violators: the closest non-decreasing curve in least squares."""
    blocks: list[list[float]] = []
    for value in values:
        blocks.append([float(value), 1.0])
        while len(blocks) > 1 and blocks[-2][0] > blocks[-1][0]:
            value_b, weight_b = blocks.pop()
            value_a, weight_a = blocks.pop()
            weight = weight_a + weight_b
            blocks.append([(value_a * weight_a + value_b * weight_b) / weight, weight])
    return np.concatenate([np.full(int(weight), value) for value, weight in blocks])


def area(curve: np.ndarray, grid: np.ndarray) -> float:
    return float(np.trapezoid(curve, grid) / (grid[-1] - grid[0]))


def skill_at(curve: np.ndarray, grid: np.ndarray, target: float = TARGET) -> float:
    """Smallest skill where the monotone curve reaches the target; -inf or +inf when it lies off the grid."""
    smooth = monotone(curve)
    if smooth[0] >= target:
        return float("-inf")
    if smooth[-1] < target:
        return float("inf")
    upper = int(np.argmax(smooth >= target))
    low, high = smooth[upper - 1], smooth[upper]
    return float(grid[upper - 1] + (target - low) / (high - low) * (grid[upper] - grid[upper - 1]))


def summarise(episodes: pd.DataFrame) -> pd.DataFrame:
    """Per level: area under the skill curve and the skill needed for a 50% win rate, with bootstrap intervals.

    Episodes are resampled as whole rows so every skill keeps its paired board seeds.
    """
    generator = np.random.default_rng(BOOTSTRAP_SEED)
    rows = []
    labels = episodes.drop_duplicates("level_id").set_index("level_id")["designer_label"]
    for level in sorted(episodes["level_id"].unique()):
        wins, grid = curve_matrix(episodes, level)
        curve = wins.mean(axis=0)
        draws = generator.integers(0, len(wins), size=(BOOTSTRAP_SAMPLES, len(wins)))
        boot_curves = wins[draws].mean(axis=1)
        boot_area = np.array([area(sample, grid) for sample in boot_curves])
        boot_skill = np.array([skill_at(sample, grid) for sample in boot_curves])
        area_low, area_high = percentile_interval(boot_area, CONFIDENCE)
        skill_low, skill_high = percentile_interval(boot_skill, CONFIDENCE)
        rows.append(
            {
                "level_id": level,
                "designer_label": labels[level],
                "episodes": len(wins),
                "area": area(curve, grid),
                "area_low": area_low,
                "area_high": area_high,
                "skill_50": skill_at(curve, grid),
                "skill_50_low": skill_low,
                "skill_50_high": skill_high,
            }
        )
    return pd.DataFrame(rows).sort_values("area", ascending=False).reset_index(drop=True)


def curves(episodes: pd.DataFrame) -> pd.DataFrame:
    frame = episodes.assign(skill=skill_of(episodes["policy"]))
    return frame.groupby(["level_id", "designer_label", "skill"], as_index=False)["won"].mean()


def label_rank_agreement(summary: pd.DataFrame) -> dict[str, float]:
    ordinal = summary["designer_label"].map(LABELS.index)
    tau = scipy_stats.kendalltau(ordinal, 1 - summary["area"], variant="b")
    return {"kendall_tau_b": float(tau.statistic), "kendall_p": float(tau.pvalue)}


def describe_skill_50(value: float, short: bool = False) -> str:
    if value == float("-inf"):
        return "< 0" if short else "< 0 (random already wins half)"
    if value == float("inf"):
        return "> 1" if short else "> 1 (lookahead wins under half)"
    return f"{value:.2f}"
