"""README figures. Single-hue sequential heatmap and single-series line charts."""

from __future__ import annotations

from pathlib import Path

import matplotlib
import matplotlib.ticker

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import pandas as pd  # noqa: E402
from matplotlib.colors import LinearSegmentedColormap  # noqa: E402

SURFACE = "#fcfcfb"
TEXT_PRIMARY = "#0b0b0b"
TEXT_SECONDARY = "#52514e"
GRID = "#e4e3df"
SERIES_1 = "#2a78d6"
CATEGORICAL = ["#2a78d6", "#eb6834", "#1baf7a", "#8a5bd6"]
SEQUENTIAL = ["#cde2fb", "#9ec5f4", "#6da7ec", "#3987e5", "#256abf", "#184f95", "#0d366b"]
LIGHT_TEXT_FROM = 0.55
PPO = "ppo"
PPO_DISPLAY = "PPO"


def display_name(policy: str) -> str:
    return PPO_DISPLAY + policy[len(PPO):] if policy.startswith(PPO) else policy.capitalize()


def _style(ax: plt.Axes) -> None:
    ax.set_facecolor(SURFACE)
    for side in ("top", "right"):
        ax.spines[side].set_visible(False)
    for side in ("left", "bottom"):
        ax.spines[side].set_color(GRID)
    ax.tick_params(colors=TEXT_SECONDARY, labelsize=9)


def win_rate_heatmap(rates: pd.DataFrame, level_order: list[str], policy_order: list[str], path: Path) -> None:
    grid = rates.pivot(index="level_id", columns="policy", values="win_rate").loc[level_order, policy_order]
    labels = rates.drop_duplicates("level_id").set_index("level_id")["designer_label"]
    cmap = LinearSegmentedColormap.from_list("seq_blue", SEQUENTIAL)
    fig, ax = plt.subplots(figsize=(1.2 * len(policy_order) + 3.2, 0.42 * len(level_order) + 1.4))
    fig.patch.set_facecolor(SURFACE)
    ax.imshow(grid.values, cmap=cmap, vmin=0, vmax=1, aspect="auto")
    for row in range(grid.shape[0]):
        for column in range(grid.shape[1]):
            value = grid.values[row, column]
            ax.text(
                column,
                row,
                f"{value:.0%}",
                ha="center",
                va="center",
                fontsize=8.5,
                color="white" if value >= LIGHT_TEXT_FROM else TEXT_PRIMARY,
            )
    ax.set_xticks(range(len(policy_order)), [display_name(policy) for policy in policy_order])
    ax.set_yticks(range(len(level_order)), [f"{level}  ({labels[level].capitalize()})" for level in level_order])
    ax.tick_params(length=0, colors=TEXT_SECONDARY, labelsize=9)
    ax.xaxis.tick_top()
    for spine in ax.spines.values():
        spine.set_visible(False)
    ax.set_xticks([x - 0.5 for x in range(1, len(policy_order))], minor=True)
    ax.set_yticks([y - 0.5 for y in range(1, len(level_order))], minor=True)
    ax.grid(which="minor", color=SURFACE, linewidth=2)
    ax.tick_params(which="minor", length=0)
    ax.set_title("Win rate per level and agent (designer label in brackets)", loc="left", color=TEXT_PRIMARY,
                 fontsize=11, pad=28)
    fig.tight_layout()
    fig.savefig(path, dpi=160, facecolor=SURFACE)
    plt.close(fig)


def validation_curve(curve: pd.DataFrame, references: dict[str, float], chosen: list[int], path: Path) -> None:
    fig, ax = plt.subplots(figsize=(7.2, 3.6))
    fig.patch.set_facecolor(SURFACE)
    _style(ax)
    ax.plot(curve["steps"], curve["win_rate"], color=SERIES_1, linewidth=2, marker="o", markersize=4)
    picked = curve[curve["steps"].isin(chosen)]
    ax.scatter(picked["steps"], picked["win_rate"], s=64, color=SERIES_1, edgecolor=SURFACE, linewidth=2, zorder=3)
    for name, value in references.items():
        ax.axhline(value, color=TEXT_SECONDARY, linewidth=0.8, linestyle=(0, (4, 3)))
        ax.text(1.01, value, display_name(name), va="center", ha="left", fontsize=9, color=TEXT_SECONDARY,
                transform=ax.get_yaxis_transform())
    ax.set_ylim(0, 1)
    ax.yaxis.set_major_formatter(matplotlib.ticker.PercentFormatter(1.0))
    ax.grid(axis="y", color=GRID, linewidth=0.8)
    ax.set_xlabel("Training steps", color=TEXT_SECONDARY, fontsize=9)
    ax.set_ylabel("Validation win rate", color=TEXT_SECONDARY, fontsize=9)
    ax.set_title("PPO checkpoints on 60 unseen procedural levels (dashed: heuristic baselines)", loc="left",
                 color=TEXT_PRIMARY, fontsize=11)
    fig.tight_layout()
    fig.subplots_adjust(right=0.87)
    fig.savefig(path, dpi=160, facecolor=SURFACE)
    plt.close(fig)


def training_attempts(curves: dict[str, pd.DataFrame], references: dict[str, float], path: Path) -> None:
    fig, ax = plt.subplots(figsize=(7.6, 3.8))
    fig.patch.set_facecolor(SURFACE)
    _style(ax)
    right = max(curve["step"].max() for curve in curves.values())
    ax.set_xlim(0, right)
    for name, value in references.items():
        ax.axhline(value, color=TEXT_SECONDARY, linewidth=0.8, linestyle=(0, (4, 3)))
        ax.text(1.01, value, display_name(name), va="center", ha="left", fontsize=9, color=TEXT_SECONDARY,
                transform=ax.get_yaxis_transform())
    for color, (label, curve) in zip(CATEGORICAL, curves.items(), strict=False):
        smooth = curve["value"].rolling(5, min_periods=1).mean()
        ax.plot(curve["step"], smooth, color=color, linewidth=2, label=label, solid_capstyle="round")
    ax.grid(axis="y", color=GRID, linewidth=0.8)
    ax.set_xlabel("Training steps", color=TEXT_SECONDARY, fontsize=9)
    ax.set_ylabel("Mean episode reward", color=TEXT_SECONDARY, fontsize=9)
    ax.set_title("PPO attempts vs. heuristic baselines (dashed, same reward)", loc="left", color=TEXT_PRIMARY,
                 fontsize=11)
    legend = ax.legend(frameon=False, fontsize=9, loc="center right", bbox_to_anchor=(1.0, 0.45))
    for text in legend.get_texts():
        text.set_color(TEXT_PRIMARY)
    fig.tight_layout()
    fig.subplots_adjust(right=0.87)
    fig.savefig(path, dpi=160, facecolor=SURFACE)
    plt.close(fig)


def ladder_dots(rates: pd.DataFrame, band_table: pd.DataFrame, policies: list[str], threshold: float,
                path: Path) -> None:
    levels = band_table["level_id"].tolist()
    lookup = rates.set_index(["level_id", "policy"])
    fig, ax = plt.subplots(figsize=(8.4, 0.38 * len(levels) + 1.6))
    fig.patch.set_facecolor(SURFACE)
    _style(ax)
    offsets = [(index - (len(policies) - 1) / 2) * 0.22 for index in range(len(policies))]
    for color, offset, policy in zip(CATEGORICAL, offsets, policies, strict=False):
        rows = [(position, lookup.loc[(level, policy)]) for position, level in enumerate(levels)
                if (level, policy) in lookup.index]
        y = [position + offset for position, _ in rows]
        x = [row["win_rate"] for _, row in rows]
        low = [row["win_rate"] - row["ci_low"] for _, row in rows]
        high = [row["ci_high"] - row["win_rate"] for _, row in rows]
        ax.errorbar(x, y, xerr=[low, high], fmt="none", ecolor=color, elinewidth=1.2, capsize=0)
        ax.scatter(x, y, s=34, color=color, edgecolor=SURFACE, linewidth=1.2, zorder=3, label=display_name(policy))
    ax.axvline(threshold, color=TEXT_SECONDARY, linewidth=0.8, linestyle=(0, (4, 3)))
    ax.set_xlim(-0.02, 1.02)
    ax.set_ylim(len(levels) - 0.5, -0.5)
    ax.xaxis.set_major_formatter(matplotlib.ticker.PercentFormatter(1.0))
    ax.set_yticks(range(len(levels)), levels)
    ax.tick_params(axis="y", length=0)
    ax.grid(axis="x", color=GRID, linewidth=0.8)
    for position, (_, row) in enumerate(band_table.iterrows()):
        label, band = row["designer_label"].capitalize(), row["estimated_band"].capitalize()
        text = label if row["agrees"] else f"{label} \u2192 {band}"
        ax.text(1.03, position, text, va="center", ha="left", fontsize=9, transform=ax.get_yaxis_transform(),
                color=TEXT_PRIMARY if not row["agrees"] else TEXT_SECONDARY,
                fontweight="normal" if row["agrees"] else "bold")
    ax.text(1.03, -0.9, "Designer label", va="center", ha="left", fontsize=9, color=TEXT_SECONDARY,
            transform=ax.get_yaxis_transform())
    ax.set_xlabel("Win rate (95% Wilson interval)", color=TEXT_SECONDARY, fontsize=9)
    ax.set_title("Win rate of each ladder agent; dashed line is the 50% band threshold", loc="left",
                 color=TEXT_PRIMARY, fontsize=11, pad=26)
    legend = ax.legend(frameon=False, fontsize=9, ncol=len(policies), loc="lower left", bbox_to_anchor=(0, 1.0),
                       handletextpad=0.3, columnspacing=1.2, borderaxespad=0.2)
    for text in legend.get_texts():
        text.set_color(TEXT_PRIMARY)
    fig.tight_layout()
    fig.subplots_adjust(right=0.80)
    fig.savefig(path, dpi=160, facecolor=SURFACE)
    plt.close(fig)


def skill_curves(curves: pd.DataFrame, summary: pd.DataFrame, threshold: float, path: Path) -> None:
    levels = summary["level_id"].tolist()
    columns = 6
    rows = -(-len(levels) // columns)
    fig, axes = plt.subplots(rows, columns, figsize=(1.75 * columns + 0.6, 1.55 * rows + 0.9), sharex=True,
                             sharey=True, squeeze=False)
    fig.patch.set_facecolor(SURFACE)
    for ax, (_, row) in zip(axes.flat, summary.iterrows(), strict=False):
        _style(ax)
        level = curves[curves["level_id"] == row["level_id"]]
        ax.fill_between(level["skill"], level["won"], color=SEQUENTIAL[0], linewidth=0)
        ax.plot(level["skill"], level["won"], color=SERIES_1, linewidth=1.8, solid_capstyle="round")
        ax.axhline(threshold, color=TEXT_SECONDARY, linewidth=0.7, linestyle=(0, (3, 3)))
        ax.set_title(f"{row['level_id']}\n{row['designer_label'].capitalize()} · area {row['area']:.2f}", loc="left",
                     fontsize=8.5, color=TEXT_PRIMARY)
        ax.set_ylim(0, 1.02)
        ax.set_xlim(0, 1)
        ax.yaxis.set_major_formatter(matplotlib.ticker.PercentFormatter(1.0, decimals=0))
        ax.tick_params(labelsize=7.5)
    for ax in list(axes.flat)[len(levels):]:
        ax.set_visible(False)
    fig.supxlabel("Skill: share of moves chosen by lookahead (rest random)", color=TEXT_SECONDARY, fontsize=9)
    fig.supylabel("Win rate", color=TEXT_SECONDARY, fontsize=9)
    fig.suptitle("Skill curve per level, easiest first (shaded area: larger is easier)", x=0.01, ha="left",
                 color=TEXT_PRIMARY, fontsize=11)
    fig.tight_layout()
    fig.savefig(path, dpi=160, facecolor=SURFACE)
    plt.close(fig)
