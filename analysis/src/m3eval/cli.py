"""Command line entry point: `m3eval report` and `m3eval select-tiers`."""

from __future__ import annotations

import argparse
import json
from dataclasses import asdict
from pathlib import Path

from m3eval import figures
from m3eval.data import load_episodes
from m3eval.report import HEURISTIC_LADDER, build
from m3eval.tiers import anchors, checkpoint_curve, choose_best, choose_tiers, has_duplicate_checkpoints


def main(argv: list[str] | None = None) -> None:
    parser = argparse.ArgumentParser(prog="m3eval")
    commands = parser.add_subparsers(dest="command", required=True)
    report = commands.add_parser("report", help="build results/summary.md and figures")
    report.add_argument("--episodes", type=Path, nargs="+", required=True)
    report.add_argument("--out", type=Path, default=Path("../results"))
    report.add_argument("--training-dir", type=Path, default=None)
    report.add_argument("--validation-heuristics", type=Path, default=None)
    report.add_argument("--validation-checkpoints", type=Path, default=None,
                        help="PPO checkpoint episodes on the validation levels; needs the other two validation files")
    report.add_argument("--validation-baselines", type=Path, default=None,
                        help="preview and simulatedswap episodes on the validation levels")
    report.add_argument("--skill-curve", type=Path, default=None)
    report.add_argument("--middle-variant", type=Path, default=None,
                        help="episodes of one policy to try in place of the middle tier")
    select = commands.add_parser("select-tiers", help="pick PPO checkpoints as tiers from validation episodes")
    select.add_argument("--validation", type=Path, nargs="+", required=True)
    select.add_argument("--out", type=Path, default=Path("../results"))
    select.add_argument("--single", action="store_true", help="register only the best checkpoint as 'ppo'")
    args = parser.parse_args(argv)

    if args.command == "report":
        held_out = (args.validation_checkpoints, args.validation_baselines)
        if any(held_out) and not (all(held_out) and args.validation_heuristics):
            parser.error("--validation-checkpoints and --validation-baselines go together with "
                         "--validation-heuristics")
        episodes = load_episodes(*args.episodes)
        validation = load_episodes(args.validation_heuristics) if args.validation_heuristics else None
        skill_episodes = load_episodes(args.skill_curve) if args.skill_curve else None
        middle_variant = load_episodes(args.middle_variant) if args.middle_variant else None
        checkpoints = load_episodes(args.validation_checkpoints) if args.validation_checkpoints else None
        baselines = load_episodes(args.validation_baselines) if args.validation_baselines else None
        print(build(episodes, args.out, args.training_dir, validation, skill_episodes, middle_variant,
                    checkpoints, baselines))
    elif args.command == "select-tiers":
        validation = load_episodes(*args.validation)
        curve = checkpoint_curve(validation)
        chosen = choose_best(curve) if args.single else choose_tiers(curve)
        if has_duplicate_checkpoints(chosen):
            raise SystemExit("two tiers landed on the same checkpoint; the run is not spread enough, use --single")
        references = anchors(validation, HEURISTIC_LADDER.policies)
        args.out.mkdir(parents=True, exist_ok=True)
        (args.out / "figures").mkdir(exist_ok=True)
        curve.to_csv(args.out / "validation_curve.csv", index=False, float_format="%.4f")
        (args.out / "tiers.json").write_text(json.dumps([asdict(choice) for choice in chosen], indent=2) + "\n")
        figure = args.out / "figures" / "validation_curve.png"
        figures.validation_curve(curve, references, [c.steps for c in chosen], figure)
        for choice in chosen:
            print(f"{choice.name:18} {choice.checkpoint}  validation win rate {choice.validation_win_rate:.1%}")
        for name, value in references.items():
            print(f"{name:18} validation win rate {value:.1%}")


if __name__ == "__main__":
    main()
