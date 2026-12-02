"""Small, dependency-light statistics used by the report.

Each function is checked against scipy/statsmodels in the tests.
"""

from __future__ import annotations

import math
from collections.abc import Sequence

import numpy as np
from scipy import stats


def wilson_interval(successes: int, trials: int, confidence: float = 0.95) -> tuple[float, float]:
    """Wilson score interval for a binomial proportion."""
    if trials == 0:
        return (0.0, 1.0)
    z = stats.norm.ppf(1 - (1 - confidence) / 2)
    p = successes / trials
    denominator = 1 + z**2 / trials
    centre = (p + z**2 / (2 * trials)) / denominator
    half = z * math.sqrt(p * (1 - p) / trials + z**2 / (4 * trials**2)) / denominator
    return (max(0.0, centre - half), min(1.0, centre + half))


def mcnemar_exact(only_a: int, only_b: int) -> float:
    """Two-sided exact McNemar p-value from the discordant pair counts.

    only_a: pairs where A won and B lost; only_b: the reverse.
    """
    discordant = only_a + only_b
    if discordant == 0:
        return 1.0
    return float(stats.binomtest(min(only_a, only_b), discordant, 0.5).pvalue)


def holm(p_values: Sequence[float]) -> list[float]:
    """Holm-Bonferroni adjusted p-values (same order as the input)."""
    m = len(p_values)
    order = np.argsort(p_values)
    adjusted = np.empty(m)
    running = 0.0
    for rank, index in enumerate(order):
        running = max(running, (m - rank) * p_values[index])
        adjusted[index] = min(1.0, running)
    return adjusted.tolist()


def cliffs_delta(x: Sequence[float], y: Sequence[float]) -> float:
    """Cliff's delta: P(X > Y) - P(X < Y). Returns 0 when either side is empty."""
    x_arr = np.asarray(x, dtype=float)
    y_arr = np.asarray(y, dtype=float)
    if x_arr.size == 0 or y_arr.size == 0:
        return 0.0
    greater = (x_arr[:, None] > y_arr[None, :]).sum()
    less = (x_arr[:, None] < y_arr[None, :]).sum()
    return float((greater - less) / (x_arr.size * y_arr.size))


def tost_two_proportions(
    successes_a: int, trials_a: int, successes_b: int, trials_b: int, margin: float
) -> float:
    """TOST equivalence p-value for two independent proportions (Wald, unpooled).

    Equivalence is claimed when the returned p-value is below alpha: the
    difference p_a - p_b lies inside (-margin, +margin).
    """
    p_a = successes_a / trials_a
    p_b = successes_b / trials_b
    se = math.sqrt(p_a * (1 - p_a) / trials_a + p_b * (1 - p_b) / trials_b)
    if se == 0:
        return 0.0 if abs(p_a - p_b) < margin else 1.0
    diff = p_a - p_b
    p_lower = 1 - stats.norm.cdf((diff + margin) / se)
    p_upper = stats.norm.cdf((diff - margin) / se)
    return float(max(p_lower, p_upper))


def percentile_interval(samples: Sequence[float], confidence: float = 0.95) -> tuple[float, float]:
    """Percentile interval of bootstrap samples; undefined (NaN) samples are left out."""
    values = np.asarray(samples, dtype=float)
    values = values[~np.isnan(values)]
    if values.size == 0:
        return (float("nan"), float("nan"))
    tail = (1 - confidence) / 2
    low = np.quantile(values, tail, method="inverted_cdf")
    high = np.quantile(values, 1 - tail, method="inverted_cdf")
    return float(low), float(high)


def weighted_kappa(rater_a: Sequence[int], rater_b: Sequence[int], categories: int) -> float:
    """Cohen's kappa with linear disagreement weights for ordinal labels coded 0..categories-1."""
    observed = np.zeros((categories, categories))
    for a, b in zip(rater_a, rater_b, strict=True):
        observed[a, b] += 1
    observed /= observed.sum()
    expected = np.outer(observed.sum(axis=1), observed.sum(axis=0))
    index = np.arange(categories)
    weights = np.abs(index[:, None] - index[None, :]) / (categories - 1)
    expected_disagreement = (weights * expected).sum()
    if expected_disagreement == 0:
        return 1.0
    return float(1 - (weights * observed).sum() / expected_disagreement)
