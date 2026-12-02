import pandas as pd
import pytest

from m3eval.difficulty import (
    Ladder,
    adjacent_tier_tests,
    band_for,
    bands,
    label_agreement,
    middle_tier_variant,
    win_rates,
)

LADDER = Ladder(("weak", "mid", "strong"))


def make_episodes(level, label, rates, n=200):
    rows = []
    for policy, rate in rates.items():
        wins = round(rate * n)
        for episode in range(n):
            rows.append(
                {
                    "level_id": level,
                    "designer_label": label,
                    "policy": policy,
                    "episode": episode,
                    "won": episode < wins,
                    "moves_left": 3 if episode < wins else 0,
                    "goal_progress": 1.0 if episode < wins else 0.5,
                }
            )
    return pd.DataFrame(rows)


def test_band_rule():
    assert band_for({"weak": 0.6, "mid": 0.9, "strong": 1.0}, LADDER) == "easy"
    assert band_for({"weak": 0.2, "mid": 0.5, "strong": 0.9}, LADDER) == "medium"
    assert band_for({"weak": 0.0, "mid": 0.3, "strong": 0.6}, LADDER) == "hard"


def test_bands_flag_mislabelled_level():
    episodes = pd.concat(
        [
            make_episodes("a", "easy", {"weak": 0.8, "mid": 0.9, "strong": 1.0}),
            make_episodes("b", "hard", {"weak": 0.7, "mid": 0.9, "strong": 1.0}),
            make_episodes("c", "hard", {"weak": 0.0, "mid": 0.1, "strong": 0.4}),
        ]
    )
    table = bands(win_rates(episodes), LADDER).set_index("level_id")
    assert table.loc["a", "agrees"]
    assert not table.loc["b", "agrees"]
    assert table.loc["b", "estimated_band"] == "easy"
    assert table.loc["c", "estimated_band"] == "hard"
    assert label_agreement(table.reset_index())["exact_agreement"] == 2 / 3


def test_adjacent_tests_detect_real_gaps_and_no_reversals():
    episodes = make_episodes("a", "medium", {"weak": 0.1, "mid": 0.5, "strong": 0.9})
    table = adjacent_tier_tests(episodes, LADDER)
    assert table["significant"].all()
    assert not table["reversal"].any()


def test_ladder_keeps_only_present_policies():
    episodes = make_episodes("a", "easy", {"weak": 0.5, "strong": 0.5})
    assert LADDER.present_in(episodes).policies == ("weak", "strong")


def test_bands_flag_a_level_whose_deciding_interval_straddles_the_threshold():
    clear = make_episodes("clear", "hard", {"weak": 0.0, "mid": 0.1, "strong": 0.4})
    close = make_episodes("close", "hard", {"weak": 0.0, "mid": 0.5, "strong": 0.8})
    table = bands(win_rates(pd.concat([clear, close], ignore_index=True)), LADDER).set_index("level_id")
    assert not table.loc["clear", "borderline"]
    assert table.loc["close", "borderline"]
    assert table.loc["close", "estimated_band"] == "medium"


def test_label_agreement_intervals_contain_the_estimates_and_repeat():
    episodes = pd.concat(
        [
            make_episodes("a", "easy", {"weak": 0.9, "mid": 1.0, "strong": 1.0}),
            make_episodes("b", "easy", {"weak": 0.6, "mid": 0.9, "strong": 1.0}),
            make_episodes("c", "medium", {"weak": 0.7, "mid": 0.9, "strong": 1.0}),
            make_episodes("d", "medium", {"weak": 0.2, "mid": 0.7, "strong": 0.9}),
            make_episodes("e", "hard", {"weak": 0.1, "mid": 0.6, "strong": 0.8}),
            make_episodes("f", "hard", {"weak": 0.0, "mid": 0.2, "strong": 0.5}),
        ]
    )
    table = bands(win_rates(episodes), LADDER)
    agreement = label_agreement(table)
    assert agreement["agreeing_levels"] == 4
    for name in ("exact_agreement", "weighted_kappa", "kendall_tau_b"):
        assert agreement[f"{name}_low"] <= agreement[name] <= agreement[f"{name}_high"]
        assert agreement[f"{name}_low"] < agreement[f"{name}_high"]
    assert label_agreement(table) == agreement


def test_middle_tier_variant_reports_a_band_that_moves():
    rates = {"weak": 0.0, "mid": 0.45, "strong": 0.9}
    steady = make_episodes("steady", "easy", {"weak": 0.8, "mid": 0.9, "strong": 1.0})
    close = make_episodes("close", "hard", rates)
    variant = pd.concat(
        [make_episodes("steady", "easy", {"alt": 0.9}), make_episodes("close", "hard", {"alt": 0.55})],
        ignore_index=True,
    )
    table = middle_tier_variant(pd.concat([steady, close], ignore_index=True), variant, LADDER).set_index("level_id")
    assert table.loc["close", "band"] == "hard"
    assert table.loc["close", "variant_band"] == "medium"
    assert table.loc["close", "band_changes"]
    assert table.loc["close", "significant"]
    assert table.loc["close", "difference"] == pytest.approx(0.10)
    assert not table.loc["steady", "band_changes"]
    assert not table.loc["steady", "significant"]
