"""Export a finished run: reward curve as CSV and checkpoints for validation in Unity.

Usage: uv run python export_run.py match3-ppo --every 200000
"""

from __future__ import annotations

import argparse
import csv
import re
import shutil
from pathlib import Path

from tensorboard.backend.event_processing.event_accumulator import EventAccumulator

ROOT = Path(__file__).resolve().parent.parent
REWARD_TAG = "Environment/Cumulative Reward"
CHECKPOINT = re.compile(r"Match3-(\d+)\.onnx$")


def export_curve(run_dir: Path, out_path: Path) -> None:
    events = EventAccumulator(str(run_dir / "Match3"))
    events.Reload()
    out_path.parent.mkdir(parents=True, exist_ok=True)
    with out_path.open("w", newline="") as handle:
        writer = csv.writer(handle)
        writer.writerow(["step", "value"])
        for scalar in events.Scalars(REWARD_TAG):
            writer.writerow([scalar.step, f"{scalar.value:.5f}"])


def export_checkpoints(run_dir: Path, out_dir: Path, every: int) -> list[int]:
    out_dir.mkdir(parents=True, exist_ok=True)
    kept = []
    buckets = set()
    for path in sorted((run_dir / "Match3").glob("Match3-*.onnx"), key=lambda p: int(CHECKPOINT.search(p.name).group(1))):
        step = int(CHECKPOINT.search(path.name).group(1))
        bucket = round(step / every)
        if bucket in buckets:
            continue
        buckets.add(bucket)
        rounded = round(step / 10_000) * 10_000
        shutil.copy(path, out_dir / f"checkpoint-{rounded:08d}.onnx")
        kept.append(rounded)
    return kept


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("run_ids", nargs="+")
    parser.add_argument("--every", type=int, default=200_000)
    parser.add_argument("--curves-only", action="store_true")
    args = parser.parse_args()
    for run_id in args.run_ids:
        run_dir = Path(__file__).resolve().parent / "results" / run_id
        export_curve(run_dir, ROOT / "results" / "training" / f"{run_id}.csv")
        if not args.curves_only:
            steps = export_checkpoints(run_dir, ROOT / "Assets" / "Models" / "Checkpoints", args.every)
            print(f"{run_id}: exported {len(steps)} checkpoints: {steps}")
    print("exported reward curves")


if __name__ == "__main__":
    main()
