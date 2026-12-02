"""Builds results/summary.md and the README figures from episode CSVs."""

from __future__ import annotations

from pathlib import Path

import numpy as np
import pandas as pd

from m3eval import figures, skill, validation
from m3eval.difficulty import (
    BAND_THRESHOLD,
    Ladder,
    adjacent_tier_tests,
    bands,
    label_agreement,
    middle_tier_variant,
    win_rates,
)
from m3eval.stats import tost_two_proportions

PPO_LADDER = Ladder(("ppo-novice", "ppo-intermediate", "ppo-expert"))
HEURISTIC_LADDER = Ladder(("random", "greedy", "lookahead"))
POLICY_ORDER = ["random", "greedy", "lookahead", "ppo", "ppo-novice", "ppo-intermediate", "ppo-expert", "human"]
HUMAN = "human"
HUMAN_MIN_EPISODES = 30
EQUIVALENCE_MARGIN = 0.10
ALPHA = 0.05
VALIDATION_EXTREMES = ("greedy", "lookahead")
PERCENTAGE_POINTS = 100


def choose_ladder(episodes: pd.DataFrame) -> Ladder:
    ppo = PPO_LADDER.present_in(episodes)
    return ppo if len(ppo.policies) == len(PPO_LADDER.policies) else HEURISTIC_LADDER.present_in(episodes)


def human_equivalence(episodes: pd.DataFrame, ladder: Ladder) -> pd.DataFrame:
    rows = []
    humans = episodes[episodes["policy"] == HUMAN]
    for level, group in humans.groupby("level_id"):
        n_human = len(group)
        for tier in ladder.policies:
            agent = episodes[(episodes["level_id"] == level) & (episodes["policy"] == tier)]
            if n_human < HUMAN_MIN_EPISODES or agent.empty:
                verdict, p = "insufficient data", float("nan")
            else:
                p = tost_two_proportions(int(group["won"].sum()), n_human, int(agent["won"].sum()), len(agent),
                                         EQUIVALENCE_MARGIN)
                verdict = "equivalent" if p < ALPHA else "not shown equivalent"
            rows.append({"level_id": level, "tier": tier, "human_episodes": n_human, "p_tost": p, "verdict": verdict})
    return pd.DataFrame(rows)


def _pct(value: float) -> str:
    return "—" if pd.isna(value) else f"{value:.0%}"


TRAINING_RUNS = {
    "match3-ppo-v1": "From scratch",
    "match3-ppo-v3": "+ swap preview, tuned",
    "match3-ppo-v6-bc": "+ imitation warm start",
    "match3-ppo-v7-sim": "+ simulated swap values",
}
WIN_BONUS = 1.0
MOVES_LEFT_BONUS = 0.5


def reward_equivalents(validation: pd.DataFrame) -> dict[str, float]:
    """What each heuristic would score under the PPO training reward on validation levels."""
    reward = validation["goal_progress"] + validation["won"] * (
        WIN_BONUS + MOVES_LEFT_BONUS * validation["moves_left"] / validation["move_limit"]
    )
    return validation.assign(reward=reward).groupby("policy")["reward"].mean().to_dict()


def _skill_section(skill_episodes: pd.DataFrame, agreement: dict[str, float], out_dir: Path,
                   figure_dir: Path) -> list[str]:
    summary = skill.summarise(skill_episodes)
    summary.to_csv(out_dir / "skill_summary.csv", index=False, float_format="%.4f")
    figures.skill_curves(skill.curves(skill_episodes), summary, skill.TARGET, figure_dir / "skill_curves.png")
    rank = skill.label_rank_agreement(summary)
    grid = sorted(skill.skill_of(skill_episodes["policy"]).unique())
    per_level = summary["episodes"].iloc[0]
    lines = [
        "",
        "## Skill curve",
        "",
        f"A mixed agent plays each move with lookahead with probability *s* and uniformly at random otherwise. "
        f"*s* runs over {len(grid)} values from {grid[0]:g} to {grid[-1]:g}, {per_level} episodes each, on the "
        "same board seeds. *s* = 0 is the random agent and *s* = 1 the lookahead agent, move for move.",
        "",
        "- **Area** is the mean win rate over the curve: 1 means every mixture wins, 0 means none does. It needs "
        "no threshold and is never off the scale.",
        "- **Skill for 50%** is where the curve (made non-decreasing) first reaches half. It is off the scale "
        "when even the random agent wins half its games, or when lookahead does not.",
        "- Brackets are 95% bootstrap intervals over episodes.",
        "",
        "| Level | Designer | Area | Skill for 50% |",
        "|---|---|---|---|",
    ]
    for _, row in summary.iterrows():
        bracket = ""
        if np.isfinite(row["skill_50"]):
            bracket = f" <sub>[{skill.describe_skill_50(row['skill_50_low'], short=True)}, " \
                      f"{skill.describe_skill_50(row['skill_50_high'], short=True)}]</sub>"
        lines.append(f"| {row['level_id']} | {row['designer_label'].capitalize()} | {row['area']:.2f} "
                     f"<sub>[{row['area_low']:.2f}, {row['area_high']:.2f}]</sub> | "
                     f"{skill.describe_skill_50(row['skill_50'])}{bracket} |")
    lines += [
        "",
        f"- Kendall τ-b between designer label and (1 − area): {rank['kendall_tau_b']:.2f} "
        f"(p = {rank['kendall_p']:.3g}); with the mean ladder win rate it is {agreement['kendall_tau_b']:.2f}.",
        f"- Off the scale: {int((summary['skill_50'] == float('-inf')).sum())} levels below, "
        f"{int((summary['skill_50'] == float('inf')).sum())} above.",
    ]
    return lines


def _variant_section(episodes: pd.DataFrame, variant_episodes: pd.DataFrame, ladder: Ladder,
                     out_dir: Path) -> list[str]:
    table = middle_tier_variant(episodes, variant_episodes, ladder)
    table.to_csv(out_dir / "middle_variant.csv", index=False, float_format="%.6g")
    middle, variant = table["middle"].iloc[0], table["variant"].iloc[0]
    lines = [
        "",
        "## Does the middle tier's definition move the bands?",
        "",
        f"`{variant}` stands in for `{middle}` as the middle tier, on the same board seeds. The two are compared "
        f"on every level with an exact McNemar test on paired episodes, Holm-corrected over {len(table)} tests.",
        "",
        f"| Level | `{middle}` | `{variant}` | Difference | Band | Band with `{variant}` |",
        "|---|---|---|---|---|---|",
    ]
    for _, row in table.iterrows():
        changed = row["variant_band"].capitalize()
        lines.append(
            f"| {row['level_id']} | {row['middle_win_rate']:.1%} | {row['variant_win_rate']:.1%} | "
            f"{row['difference'] * 100:+.1f}{' \\*' if row['significant'] else ''} | {row['band'].capitalize()} | "
            f"{f'**{changed}**' if row['band_changes'] else changed} |"
        )
    moved = table[table["band_changes"]]
    moved_text = ", ".join(f"{row['level_id']} ({row['band']} → {row['variant_band']})" for _, row in moved.iterrows())
    lines += [
        "",
        "Differences are in percentage points. \\* marks a significant difference. Bold marks a band that changes.",
        "",
        f"- Bands that change: {len(moved)}{f' — {moved_text}' if len(moved) else ''}",
        f"- Significant differences: {int(table['significant'].sum())} of {len(table)}",
    ]
    return lines


def _validation_section(heuristics: pd.DataFrame, checkpoints: pd.DataFrame, baselines: pd.DataFrame,
                        out_dir: Path) -> list[str]:
    held_out = validation.held_out(heuristics, checkpoints, baselines)
    agents, pairs = held_out.agents, held_out.pairs
    agents.to_csv(out_dir / "validation_summary.csv", index=False, float_format="%.6g")
    pairs.to_csv(out_dir / "validation_pairs.csv", index=False, float_format="%.6g")
    interval = f"{validation.CONFIDENCE:.0%} interval"
    lines = [
        "",
        "## Held-out procedural levels",
        "",
        f"The agents play {held_out.levels} procedural levels, {held_out.episodes_per_level} episodes each, on "
        f"the same board seeds for every agent; the `{held_out.best.name}` row is "
        f"`{held_out.best.checkpoint}`, the best of {held_out.checkpoints} checkpoints chosen on these same levels, "
        "so its win rate is optimistic.",
        "",
        f"| Agent | Wins | Win rate | {interval} |",
        "|---|---|---|---|",
    ]
    for _, row in agents.iterrows():
        lines.append(f"| `{row['agent']}` | {row['wins']:,} / {row['episodes']:,} | {row['win_rate']:.1%} | "
                     f"<sub>[{row['ci_low']:.1%}, {row['ci_high']:.1%}]</sub> |")
    lines += [
        "",
        f"| Pair | Difference in percentage points | {interval} |",
        "|---|---|---|",
    ]
    for _, row in pairs.iterrows():
        lines.append(f"| `{row['agent']}` − `{row['baseline']}` | {row['difference'] * PERCENTAGE_POINTS:+.1f} | "
                     f"<sub>[{row['ci_low'] * PERCENTAGE_POINTS:+.1f}, "
                     f"{row['ci_high'] * PERCENTAGE_POINTS:+.1f}]</sub> |")
    lines.append("")
    for _, row in agents[agents["agent"].isin(VALIDATION_EXTREMES)].iterrows():
        lines.append(f"- `{row['agent']}` wins every episode on {row['levels_winning_every_episode']} of "
                     f"{held_out.levels} levels and no episode on {row['levels_winning_no_episode']}.")
    lines += [
        "",
        f"The intervals are {validation.CONFIDENCE:.0%} percentile bootstrap intervals that resample the "
        f"{held_out.levels} levels {validation.BOOTSTRAP_SAMPLES:,} times: episodes within a level are not "
        "independent of the level, which is why levels are resampled and not episodes.",
    ]
    return lines


def build(
    episodes: pd.DataFrame,
    out_dir: Path,
    training_dir: Path | None = None,
    validation_heuristics: pd.DataFrame | None = None,
    skill_episodes: pd.DataFrame | None = None,
    middle_variant: pd.DataFrame | None = None,
    validation_checkpoints: pd.DataFrame | None = None,
    validation_baselines: pd.DataFrame | None = None,
) -> str:
    out_dir.mkdir(parents=True, exist_ok=True)
    figure_dir = out_dir / "figures"
    figure_dir.mkdir(exist_ok=True)

    ladder = choose_ladder(episodes)
    rates = win_rates(episodes)
    band_table = bands(rates, ladder)
    agreement = label_agreement(band_table)
    tests = adjacent_tier_tests(episodes, ladder)
    policies = [policy for policy in POLICY_ORDER if policy in set(episodes["policy"])]

    rates.to_csv(out_dir / "win_rates.csv", index=False, float_format="%.4f")
    band_table.to_csv(out_dir / "bands.csv", index=False, float_format="%.4f")
    tests.to_csv(out_dir / "tier_tests.csv", index=False, float_format="%.6g")

    level_order = band_table["level_id"].tolist()
    figures.win_rate_heatmap(rates, level_order, policies, figure_dir / "win_rates.png")
    figures.ladder_dots(rates, band_table, list(ladder.policies), BAND_THRESHOLD, figure_dir / "ladder.png")
    if training_dir is not None and validation_heuristics is not None:
        curves = {
            label: pd.read_csv(training_dir / f"{run}.csv")
            for run, label in TRAINING_RUNS.items()
            if (training_dir / f"{run}.csv").exists()
        }
        references = reward_equivalents(validation_heuristics)
        ordered = {name: references[name] for name in HEURISTIC_LADDER.policies if name in references}
        figures.training_attempts(curves, ordered, figure_dir / "training_attempts.png")

    lines = [
        "# Results",
        "",
        f"Generated by `m3eval report` from {len(episodes):,} episodes. Do not edit by hand.",
        "",
        f"Difficulty ladder: {' < '.join(ladder.policies)}. A level is **easy** if `{ladder.policies[0]}` "
        f"wins at least half its episodes, **medium** if `{ladder.policies[len(ladder.policies) // 2]}` does, "
        "otherwise **hard**.",
        "",
        "| Level | Designer | Estimated | " + " | ".join(figures.display_name(policy) for policy in policies) + " |",
        "|---|---|---|" + "---|" * len(policies),
    ]
    rate_lookup = rates.set_index(["level_id", "policy"])
    for _, row in band_table.iterrows():
        band = row["estimated_band"].capitalize()
        estimate = band if row["agrees"] else f"**{band}**"
        if row["borderline"]:
            estimate += " †"
        cells = []
        for policy in policies:
            if (row["level_id"], policy) in rate_lookup.index:
                r = rate_lookup.loc[(row["level_id"], policy)]
                cells.append(f"{r['win_rate']:.0%} <sub>[{r['ci_low']:.0%}, {r['ci_high']:.0%}]</sub>")
            else:
                cells.append("—")
        lines.append(f"| {row['level_id']} | {row['designer_label'].capitalize()} | {estimate} | "
                     + " | ".join(cells) + " |")

    reversals = int(tests["reversal"].sum())
    lines += [
        "",
        "Brackets are 95% Wilson intervals. Bold estimates disagree with the designer label. † marks a borderline "
        "call: the interval of a tier that decides the band contains 50%.",
        "",
        "## Label agreement",
        "",
        f"- Exact agreement: {agreement['exact_agreement']:.0%} of {agreement['levels']} levels "
        f"<sub>[{agreement['exact_agreement_low']:.0%}, {agreement['exact_agreement_high']:.0%}]</sub>",
        f"- Cohen's κ with linear weights (band vs label): {agreement['weighted_kappa']:.2f} "
        f"<sub>[{agreement['weighted_kappa_low']:.2f}, {agreement['weighted_kappa_high']:.2f}]</sub>",
        f"- Kendall τ-b between designer label and (1 − mean ladder win rate): "
        f"{agreement['kendall_tau_b']:.2f} <sub>[{agreement['kendall_tau_b_low']:.2f}, "
        f"{agreement['kendall_tau_b_high']:.2f}]</sub> (p = {agreement['kendall_p']:.3g})",
        "",
        f"Brackets are 95% intervals. The one for exact agreement is a Wilson interval. The ones for κ and τ-b "
        f"are percentile bootstrap intervals that resample the {agreement['levels']} levels "
        f"{agreement['bootstrap_samples']:,} times.",
        "",
        "## Are the tiers really ordered?",
        "",
        f"Adjacent tiers compared on every level with an exact McNemar test on paired episodes "
        f"(same board seed), Holm-corrected over {len(tests)} tests.",
        "",
        f"- Stronger tier significantly better: {int((tests['significant'] & (tests['win_diff'] > 0)).sum())}",
        f"- No significant difference: {int((~tests['significant']).sum())}",
        f"- Significant reversals (weaker tier better): {reversals}",
    ]

    if validation_heuristics is not None and validation_checkpoints is not None and validation_baselines is not None:
        lines += _validation_section(validation_heuristics, validation_checkpoints, validation_baselines, out_dir)

    if middle_variant is not None:
        lines += _variant_section(episodes, middle_variant, ladder, out_dir)

    if skill_episodes is not None:
        lines += _skill_section(skill_episodes, agreement, out_dir, figure_dir)

    human = human_equivalence(episodes, ladder)
    lines += ["", "## Humans", ""]
    if human.empty:
        lines.append("No human sessions recorded yet. Play levels in the game and pass the exported CSV with "
                     "`--episodes`; equivalence is tested with TOST at a ±10 point margin once a level has "
                     f"{HUMAN_MIN_EPISODES}+ sessions.")
    else:
        human.to_csv(out_dir / "human_equivalence.csv", index=False)
        lines.append("| Level | Tier | Human episodes | TOST p | Verdict |")
        lines.append("|---|---|---|---|---|")
        for _, row in human.iterrows():
            lines.append(f"| {row['level_id']} | {row['tier']} | {row['human_episodes']} | "
                         f"{_pct(row['p_tost']) if pd.isna(row['p_tost']) else f'{row.p_tost:.3g}'} | "
                         f"{row['verdict']} |")

    text = "\n".join(lines) + "\n"
    (out_dir / "summary.md").write_text(text)
    return text
