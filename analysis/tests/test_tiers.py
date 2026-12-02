import pandas as pd

from m3eval.tiers import checkpoint_curve, choose_best, choose_tiers, has_duplicate_checkpoints


def validation_frame(rates):
    rows = []
    for name, rate in rates.items():
        for level in range(4):
            for episode in range(10):
                won = episode < rate * 10
                rows.append({"policy": name, "level_id": f"proc-{level:03d}", "episode": episode, "won": won})
    return pd.DataFrame(rows)


def test_curve_is_ordered_by_steps_and_ignores_heuristics():
    frame = validation_frame({"checkpoint-00200000": 0.4, "checkpoint-00100000": 0.2, "greedy": 0.9})
    curve = checkpoint_curve(frame)
    assert curve["steps"].tolist() == [100000, 200000]
    assert curve["win_rate"].tolist() == [0.2, 0.4]


def test_tiers_are_spread_between_first_and_best():
    frame = validation_frame(
        {
            "checkpoint-00100000": 0.1,
            "checkpoint-00200000": 0.3,
            "checkpoint-00300000": 0.5,
            "checkpoint-00400000": 0.7,
            "checkpoint-00500000": 0.6,
        }
    )
    tiers = choose_tiers(checkpoint_curve(frame))
    assert [t.steps for t in tiers] == [200000, 300000, 400000]
    assert tiers[2].validation_win_rate == 0.7
    assert tiers[0].validation_win_rate < tiers[1].validation_win_rate <= tiers[2].validation_win_rate


def test_single_best_and_duplicate_detection():
    frame = validation_frame({"checkpoint-00100000": 0.2, "checkpoint-00200000": 0.3, "checkpoint-00300000": 0.3})
    curve = checkpoint_curve(frame)
    best = choose_best(curve)
    assert best[0].name == "ppo" and best[0].steps == 200000
    tiers = choose_tiers(curve)
    assert has_duplicate_checkpoints(tiers)
