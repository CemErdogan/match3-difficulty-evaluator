import numpy as np
import pandas as pd
import pytest

from m3eval.skill import area, monotone, skill_at, summarise


def make_curve_episodes(level, label, rates, n=100):
    rows = []
    for skill, rate in rates.items():
        wins = round(rate * n)
        for episode in range(n):
            rows.append(
                {
                    "level_id": level,
                    "designer_label": label,
                    "policy": f"skill-{skill:.2f}",
                    "episode": episode,
                    "won": episode < wins,
                }
            )
    return pd.DataFrame(rows)


def test_monotone_pools_violators():
    assert monotone(np.array([0.1, 0.3, 0.2, 0.6])).tolist() == pytest.approx([0.1, 0.25, 0.25, 0.6])


def test_skill_at_interpolates_and_flags_off_grid_levels():
    grid = np.array([0.0, 0.5, 1.0])
    assert skill_at(np.array([0.2, 0.4, 0.8]), grid) == pytest.approx(0.5 + 0.1 / 0.4 * 0.5)
    assert skill_at(np.array([0.6, 0.9, 1.0]), grid) == float("-inf")
    assert skill_at(np.array([0.0, 0.1, 0.3]), grid) == float("inf")


def test_area_is_mean_height_of_the_curve():
    grid = np.array([0.0, 0.5, 1.0])
    assert area(np.array([0.0, 0.5, 1.0]), grid) == pytest.approx(0.5)
    assert area(np.ones(3), grid) == pytest.approx(1.0)


def test_summarise_orders_levels_and_brackets_the_estimate():
    easy = make_curve_episodes("easy-one", "easy", {0.0: 0.7, 0.5: 0.9, 1.0: 1.0})
    hard = make_curve_episodes("hard-one", "hard", {0.0: 0.0, 0.5: 0.3, 1.0: 0.7})
    summary = summarise(pd.concat([easy, hard], ignore_index=True))
    assert summary["level_id"].tolist() == ["easy-one", "hard-one"]
    hard_row = summary.iloc[1]
    assert hard_row["skill_50_low"] <= hard_row["skill_50"] <= hard_row["skill_50_high"]
    assert hard_row["area_low"] <= hard_row["area"] <= hard_row["area_high"]
