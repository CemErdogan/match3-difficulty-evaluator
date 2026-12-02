import math

import numpy as np
import pytest
from statsmodels.stats.contingency_tables import mcnemar
from statsmodels.stats.inter_rater import cohens_kappa
from statsmodels.stats.multitest import multipletests
from statsmodels.stats.proportion import proportion_confint

from m3eval.stats import (
    cliffs_delta,
    holm,
    mcnemar_exact,
    percentile_interval,
    tost_two_proportions,
    weighted_kappa,
    wilson_interval,
)


@pytest.mark.parametrize(("k", "n"), [(0, 10), (3, 10), (10, 10), (147, 500), (1, 1)])
def test_wilson_matches_statsmodels(k, n):
    expected = proportion_confint(k, n, alpha=0.05, method="wilson")
    assert wilson_interval(k, n) == pytest.approx(expected, abs=1e-12)


def test_wilson_with_no_trials_is_uninformative():
    assert wilson_interval(0, 0) == (0.0, 1.0)


@pytest.mark.parametrize(("b", "c"), [(0, 0), (5, 1), (12, 30), (40, 41)])
def test_mcnemar_matches_statsmodels(b, c):
    table = np.array([[100, b], [c, 100]])
    assert mcnemar_exact(b, c) == pytest.approx(mcnemar(table, exact=True).pvalue, abs=1e-12)


def test_holm_matches_statsmodels():
    p = [0.01, 0.04, 0.03, 0.2, 0.001]
    assert holm(p) == pytest.approx(multipletests(p, method="holm")[1].tolist())


def test_cliffs_delta_extremes_and_ties():
    assert cliffs_delta([3, 4], [1, 2]) == 1.0
    assert cliffs_delta([1, 2], [3, 4]) == -1.0
    assert cliffs_delta([1, 1], [1, 1]) == 0.0
    assert cliffs_delta([], [1]) == 0.0


def test_tost_rejects_when_proportions_match_and_samples_are_large():
    assert tost_two_proportions(500, 1000, 505, 1000, margin=0.1) < 0.001


def test_tost_does_not_claim_equivalence_from_tiny_samples():
    assert tost_two_proportions(2, 4, 2, 4, margin=0.1) > 0.05


def test_tost_does_not_claim_equivalence_for_large_gaps():
    p = tost_two_proportions(800, 1000, 500, 1000, margin=0.1)
    assert p > 0.5
    assert not math.isnan(p)


def test_weighted_kappa_matches_statsmodels():
    a = [0, 0, 1, 1, 2, 2, 2, 1, 0, 2, 1, 0]
    b = [0, 1, 1, 2, 2, 1, 2, 1, 0, 2, 0, 0]
    table = np.zeros((3, 3))
    for x, y in zip(a, b, strict=True):
        table[x, y] += 1
    expected = cohens_kappa(table, wt="linear").kappa
    assert weighted_kappa(a, b, 3) == pytest.approx(expected)


def test_percentile_interval_skips_undefined_samples():
    samples = [float("nan"), *range(1, 101)]
    assert percentile_interval(samples, 0.9) == (5.0, 95.0)
    assert all(math.isnan(bound) for bound in percentile_interval([float("nan")]))
