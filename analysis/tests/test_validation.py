import pandas as pd
import pytest

from m3eval.validation import held_out, level_wins

EPISODES = 10
HEURISTIC_WINS = {
    "random": [0, 2, 1, 0, 5, 3],
    "greedy": [10, 6, 4, 0, 10, 7],
    "lookahead": [10, 10, 7, 0, 10, 9],
}
BASELINE_WINS = {
    "preview": [3, 2, 2, 0, 6, 4],
    "simulatedswap": [10, 7, 5, 1, 10, 8],
}
CHECKPOINT_WINS = {
    "checkpoint-00100000": [4, 3, 2, 0, 5, 3],
    "checkpoint-00200000": [10, 8, 5, 1, 10, 8],
    "checkpoint-00300000": [10, 6, 4, 2, 10, 10],
    "checkpoint-00400000": [9, 5, 4, 0, 9, 6],
}


def make_episodes(wins_by_policy, n=EPISODES):
    rows = []
    for policy, wins_by_level in wins_by_policy.items():
        for level, wins in enumerate(wins_by_level):
            for episode in range(n):
                rows.append(
                    {
                        "level_id": f"proc-{level:03d}",
                        "designer_label": "medium",
                        "policy": policy,
                        "episode": episode,
                        "board_seed": 1000 * level + episode,
                        "won": episode < wins,
                    }
                )
    return pd.DataFrame(rows)


def summarise(checkpoint_wins=None):
    return held_out(
        make_episodes(HEURISTIC_WINS), make_episodes(checkpoint_wins or CHECKPOINT_WINS), make_episodes(BASELINE_WINS)
    )


def test_best_checkpoint_stands_for_ppo_and_a_tie_goes_to_the_earlier_one():
    result = summarise()
    assert result.checkpoints == 4
    assert result.best.checkpoint == "checkpoint-00200000"
    ppo = result.agents.set_index("agent").loc["ppo"]
    assert ppo["policy"] == "checkpoint-00200000"
    assert ppo["wins"] == 42
    assert ppo["win_rate"] == pytest.approx(0.7)


def test_agents_are_listed_in_order_with_wins_of_all_episodes():
    result = summarise()
    assert result.levels == 6
    assert result.episodes_per_level == EPISODES
    assert result.agents["agent"].tolist() == ["random", "greedy", "lookahead", "preview", "simulatedswap", "ppo"]
    assert (result.agents["episodes"] == 60).all()
    assert result.agents.set_index("agent")["wins"].to_dict() == {
        "random": 11, "greedy": 37, "lookahead": 46, "preview": 17, "simulatedswap": 41, "ppo": 42,
    }


def test_identical_policies_differ_by_zero_with_a_zero_interval():
    result = summarise({"checkpoint-00100000": HEURISTIC_WINS["greedy"]})
    pair = result.pairs.set_index(["agent", "baseline"]).loc[("ppo", "greedy")]
    assert pair["difference"] == 0
    assert (pair["ci_low"], pair["ci_high"]) == (0, 0)


def test_pairs_are_differences_of_win_rates_inside_their_intervals():
    result = summarise()
    assert list(zip(result.pairs["agent"], result.pairs["baseline"], strict=True)) == [
        ("ppo", "greedy"), ("ppo", "simulatedswap"), ("lookahead", "greedy"), ("greedy", "random"),
    ]
    rates = result.agents.set_index("agent")["win_rate"]
    for _, pair in result.pairs.iterrows():
        assert pair["difference"] == pytest.approx(rates[pair["agent"]] - rates[pair["baseline"]])
        assert pair["ci_low"] <= pair["difference"] <= pair["ci_high"]
    ahead = result.pairs.set_index(["agent", "baseline"]).loc[("greedy", "random")]
    assert ahead["ci_low"] > 0


def test_each_interval_contains_the_win_rate():
    for _, row in summarise().agents.iterrows():
        assert row["ci_low"] <= row["win_rate"] <= row["ci_high"]
        assert row["ci_low"] < row["ci_high"]


def test_results_repeat_across_calls():
    first, second = summarise(), summarise()
    pd.testing.assert_frame_equal(first.agents, second.agents)
    pd.testing.assert_frame_equal(first.pairs, second.pairs)


def test_levels_won_every_time_and_never_are_counted():
    agents = summarise().agents.set_index("agent")
    assert agents.loc["greedy", "levels_winning_every_episode"] == 2
    assert agents.loc["greedy", "levels_winning_no_episode"] == 1
    assert agents.loc["lookahead", "levels_winning_every_episode"] == 3
    assert agents.loc["lookahead", "levels_winning_no_episode"] == 1
    assert agents.loc["random", "levels_winning_every_episode"] == 0
    assert agents.loc["random", "levels_winning_no_episode"] == 2


def test_unbalanced_or_unpaired_episodes_are_rejected():
    episodes = make_episodes({**HEURISTIC_WINS, **BASELINE_WINS, "ppo": CHECKPOINT_WINS["checkpoint-00200000"]})
    wins, per_level = level_wins(episodes)
    assert per_level == EPISODES
    assert wins["ppo"].tolist() == CHECKPOINT_WINS["checkpoint-00200000"]
    short = episodes[~((episodes["policy"] == "greedy") & (episodes["episode"] == 0))]
    with pytest.raises(ValueError, match="same number of episodes"):
        level_wins(short)
    reseeded = episodes.assign(board_seed=episodes["board_seed"] + (episodes["policy"] == "greedy"))
    with pytest.raises(ValueError, match="board seed"):
        level_wins(reseeded)
    with pytest.raises(ValueError, match="missing agents"):
        level_wins(episodes[episodes["policy"] != "preview"])
