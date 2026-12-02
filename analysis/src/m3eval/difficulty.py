"""Turning raw episodes into per-level difficulty estimates."""

from __future__ import annotations

from dataclasses import dataclass
from itertools import pairwise

import numpy as np
import pandas as pd
from scipy import stats as scipy_stats

from m3eval.data import LABELS
from m3eval.stats import (
    cliffs_delta,
    holm,
    mcnemar_exact,
    percentile_interval,
    weighted_kappa,
    wilson_interval,
)

BAND_THRESHOLD = 0.5
BOOTSTRAP_SAMPLES = 2000
BOOTSTRAP_SEED = 2026
CONFIDENCE = 0.95


@dataclass(frozen=True)
class Ladder:
    """Policies ordered from weakest to strongest; the first three set the bands."""

    policies: tuple[str, ...]

    def present_in(self, episodes: pd.DataFrame) -> Ladder:
        available = set(episodes["policy"].unique())
        return Ladder(tuple(policy for policy in self.policies if policy in available))


def win_rates(episodes: pd.DataFrame) -> pd.DataFrame:
    rows = []
    for (level, label, policy), group in episodes.groupby(["level_id", "designer_label", "policy"]):
        wins = int(group["won"].sum())
        trials = len(group)
        low, high = wilson_interval(wins, trials)
        won = group[group["won"]]
        rows.append(
            {
                "level_id": level,
                "designer_label": label,
                "policy": policy,
                "episodes": trials,
                "wins": wins,
                "win_rate": wins / trials,
                "ci_low": low,
                "ci_high": high,
                "moves_left_on_win": won["moves_left"].mean() if len(won) else float("nan"),
                "mean_goal_progress": group["goal_progress"].mean(),
            }
        )
    return pd.DataFrame(rows)


def band_for(rates: dict[str, float], ladder: Ladder, threshold: float = BAND_THRESHOLD) -> str:
    """Easy if the weakest tier usually wins, medium if the middle one does, else hard."""
    weakest, middle = ladder.policies[0], ladder.policies[len(ladder.policies) // 2]
    if rates[weakest] >= threshold:
        return "easy"
    if rates[middle] >= threshold:
        return "medium"
    return "hard"


def deciding_tiers(band: str, ladder: Ladder) -> tuple[str, ...]:
    weakest, middle = ladder.policies[0], ladder.policies[len(ladder.policies) // 2]
    return {"easy": (weakest,), "medium": (weakest, middle), "hard": (middle,)}[band]


def bands(rates: pd.DataFrame, ladder: Ladder, threshold: float = BAND_THRESHOLD) -> pd.DataFrame:
    wide = rates.pivot(index=["level_id", "designer_label"], columns="policy", values="win_rate")
    intervals = rates.set_index(["level_id", "policy"])[["ci_low", "ci_high"]]
    rows = []
    for (level, label), row in wide.iterrows():
        per_policy = {policy: row[policy] for policy in ladder.policies}
        band = band_for(per_policy, ladder, threshold)
        borderline = any(
            intervals.loc[(level, tier), "ci_low"] < threshold <= intervals.loc[(level, tier), "ci_high"]
            for tier in deciding_tiers(band, ladder)
        )
        rows.append(
            {
                "level_id": level,
                "designer_label": label,
                "estimated_band": band,
                "borderline": borderline,
                "ladder_mean_win_rate": sum(per_policy.values()) / len(per_policy),
                **{f"win_{policy}": rate for policy, rate in per_policy.items()},
            }
        )
    frame = pd.DataFrame(rows)
    frame["agrees"] = frame["designer_label"] == frame["estimated_band"]
    return frame.sort_values(["ladder_mean_win_rate"], ascending=False).reset_index(drop=True)


def _kappa_and_tau(label: np.ndarray, band: np.ndarray, hardness: np.ndarray) -> tuple[float, float, float]:
    tau = scipy_stats.kendalltau(label, hardness, variant="b")
    kappa = weighted_kappa(label.tolist(), band.tolist(), len(LABELS))
    return kappa, float(tau.statistic), float(tau.pvalue)


def label_agreement(band_table: pd.DataFrame) -> dict[str, float]:
    """Agreement between band and designer label, with intervals that resample the levels."""
    label = band_table["designer_label"].map(LABELS.index).to_numpy()
    band = band_table["estimated_band"].map(LABELS.index).to_numpy()
    hardness = 1 - band_table["ladder_mean_win_rate"].to_numpy()
    kappa, tau, tau_p = _kappa_and_tau(label, band, hardness)
    agreeing = int((label == band).sum())
    agreement_low, agreement_high = wilson_interval(agreeing, len(label), CONFIDENCE)
    generator = np.random.default_rng(BOOTSTRAP_SEED)
    draws = generator.integers(0, len(label), size=(BOOTSTRAP_SAMPLES, len(label)))
    resampled = np.array([_kappa_and_tau(label[draw], band[draw], hardness[draw])[:2] for draw in draws])
    kappa_low, kappa_high = percentile_interval(resampled[:, 0], CONFIDENCE)
    tau_low, tau_high = percentile_interval(resampled[:, 1], CONFIDENCE)
    return {
        "levels": len(band_table),
        "agreeing_levels": agreeing,
        "exact_agreement": float(band_table["agrees"].mean()),
        "exact_agreement_low": agreement_low,
        "exact_agreement_high": agreement_high,
        "weighted_kappa": kappa,
        "weighted_kappa_low": kappa_low,
        "weighted_kappa_high": kappa_high,
        "kendall_tau_b": tau,
        "kendall_tau_b_low": tau_low,
        "kendall_tau_b_high": tau_high,
        "kendall_p": tau_p,
        "bootstrap_samples": BOOTSTRAP_SAMPLES,
    }


def adjacent_tier_tests(episodes: pd.DataFrame, ladder: Ladder) -> pd.DataFrame:
    """Paired exact McNemar test between neighbouring tiers on each level, Holm-adjusted."""
    rows = []
    for level, group in episodes.groupby("level_id"):
        wide = group.pivot(index="episode", columns="policy", values="won")
        for weaker, stronger in pairwise(ladder.policies):
            paired = wide[[weaker, stronger]].dropna().astype(bool)
            only_weaker = int((paired[weaker] & ~paired[stronger]).sum())
            only_stronger = int((~paired[weaker] & paired[stronger]).sum())
            moves_weaker = group[(group["policy"] == weaker) & group["won"]]["moves_left"]
            moves_stronger = group[(group["policy"] == stronger) & group["won"]]["moves_left"]
            rows.append(
                {
                    "level_id": level,
                    "weaker": weaker,
                    "stronger": stronger,
                    "pairs": len(paired),
                    "win_diff": paired[stronger].mean() - paired[weaker].mean(),
                    "only_weaker_won": only_weaker,
                    "only_stronger_won": only_stronger,
                    "p_value": mcnemar_exact(only_stronger, only_weaker),
                    "moves_left_cliffs_delta": cliffs_delta(moves_stronger, moves_weaker),
                }
            )
    table = pd.DataFrame(rows)
    table["p_holm"] = holm(table["p_value"].tolist())
    table["significant"] = table["p_holm"] < 0.05
    table["reversal"] = table["significant"] & (table["win_diff"] < 0)
    return table


def middle_tier_variant(
    episodes: pd.DataFrame, variant_episodes: pd.DataFrame, ladder: Ladder, threshold: float = BAND_THRESHOLD
) -> pd.DataFrame:
    """Bands when another policy stands in for the middle tier, with a paired test between the two."""
    variants = variant_episodes["policy"].unique()
    if len(variants) != 1:
        raise ValueError(f"expected one variant policy, found {sorted(variants)}")
    variant = str(variants[0])
    middle = ladder.policies[len(ladder.policies) // 2]
    swapped = Ladder(tuple(variant if policy == middle else policy for policy in ladder.policies))
    combined = pd.concat([episodes[episodes["policy"].isin(ladder.policies)], variant_episodes], ignore_index=True)
    rates = win_rates(combined).pivot(index="level_id", columns="policy", values="win_rate")
    tests = adjacent_tier_tests(combined, Ladder((middle, variant))).set_index("level_id")
    rows = []
    for level, row in rates.iterrows():
        per_policy = row.to_dict()
        rows.append(
            {
                "level_id": level,
                "middle": middle,
                "variant": variant,
                "middle_win_rate": per_policy[middle],
                "variant_win_rate": per_policy[variant],
                "difference": per_policy[variant] - per_policy[middle],
                "band": band_for(per_policy, ladder, threshold),
                "variant_band": band_for(per_policy, swapped, threshold),
                "p_holm": tests.loc[level, "p_holm"],
                "significant": bool(tests.loc[level, "significant"]),
            }
        )
    frame = pd.DataFrame(rows)
    frame["band_changes"] = frame["band"] != frame["variant_band"]
    return frame.sort_values(["difference", "level_id"], ascending=[False, True]).reset_index(drop=True)
