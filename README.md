# Match-3 Difficulty Evaluator

This project estimates how hard a [match-3](https://en.wikipedia.org/wiki/Tile-matching_video_game) level is. Three scripted agents of different skill play the level 500 times each, all on the same seeded boards. If the random agent wins at least half its games, the level is easy. If the [greedy](https://en.wikipedia.org/wiki/Greedy_algorithm) agent does, it is medium. Otherwise it is hard, and the lookahead agent's win rate shows how hard.

This is my own rewrite of the 2023 BSc capstone that I wrote with Olcay Akdağ at Dokuz Eylül University (advisor: Dr. Ayşe Övgü Kınay). The rewrite and its conclusions are mine alone. It runs on Unity 6 and ML-Agents 4.2. The simulation is plain C# with no Unity dependency, and the analysis is in Python.

![Random agent (left) and lookahead agent (right) on the same board](docs/media/ladder.gif)

Same level (`hourglass`) and same seed: the random agent runs out of moves, and the lookahead agent wins with 6 moves left. Rockets and disco balls appear along the way. I recorded the GIF before taps were added to the rules. The same episode (`hourglass`, episode 1) still ends the same way under the current rules.

## Results

| Level | Designer label | Estimate | Random | Greedy | Lookahead |
|---|---|---|---|---|---|
| `thesis-medium` | Medium | **Easy** | 97% | 100% | 100% |
| `thesis-hard` | Hard | **Easy** | 75% | 100% | 100% |
| `iron-crates` | Easy | **Medium** | 22% | 59% | 88% |
| `lopsided` | Medium | **Hard** | 1% | 5% | 25% |

The table shows 4 of the 19 levels. The full table, with 95% [confidence intervals](https://en.wikipedia.org/wiki/Binomial_proportion_confidence_interval#Wilson_score_interval) and the two borderline calls, is in [results/summary.md](results/summary.md).

- The estimate agrees with the designer label on 11 of 19 levels (58%, 95% interval 36% to 77%). [Cohen's κ](https://en.wikipedia.org/wiki/Cohen%27s_kappa#Weighted_kappa) with linear weights is 0.46 (0.13 to 0.75) and [Kendall's τ-b](https://en.wikipedia.org/wiki/Kendall_rank_correlation_coefficient#Tau-b) is 0.46 (0.12 to 0.74, p = 0.01). These intervals are wide, because there are only 19 levels. I wrote the labels of the 16 new levels myself, and for 12 of them I did not record whether the label came before the first evaluation (see [docs/METHODOLOGY.md](docs/METHODOLOGY.md)).
- Two of the three levels from the 2023 project come out easier than their labels. The clear case is `thesis-hard`, where the random agent wins 75% of its games (95% CI 71% to 79%). The levels are rebuilt under this rewrite's rules, which differ from the original game's (see [docs/METHODOLOGY.md](docs/METHODOLOGY.md)).
- Four levels use crates or spawn weights that make the goal colour scarce. A crate is a blocker that loses a layer when a match or an explosion touches it. I labelled each of these levels before evaluating it, and all four are off by one band: `iron-crates` and `lopsided` are harder than I thought, `crates` and `stone-garden` are easier.
- The stronger agent wins significantly more often in 28 of 38 comparisons (exact [McNemar test](https://en.wikipedia.org/wiki/McNemar%27s_test), [Holm](https://en.wikipedia.org/wiki/Holm%E2%80%93Bonferroni_method)-corrected). The other 10 are greedy against lookahead on levels where both win at least 98% of the time. The weaker agent never comes out significantly ahead.
- The bands depend a little on how the middle agent is written. With `simulatedswap` (a close variant of greedy) in its place, one band changes: `hourglass` goes from hard to medium. That level was already a borderline call.
- I did not test human players, so the estimate tells you nothing about human win rates. The game logs your own sessions in the same CSV format, so that comparison can be added later.

![Win rate of each agent per level](results/figures/ladder.png)

Each row is a level. A level is easy if the blue dot is to the right of the dashed line, medium if the orange dot is, and hard otherwise. The labels on the right are the designer's. Bold ones mark the eight disagreements.

![Skill curves](results/figures/skill_curves.png)

Each panel is a level. At the left edge every move is random, and at the right edge every move is lookahead. The shaded area gives a continuous score that needs no threshold. It doesn't rank the levels any closer to the labels than the mean ladder win rate does (τ-b 0.42 against 0.46), so the bands still come from the ladder.

### PPO agent

I also trained a [PPO](https://en.wikipedia.org/wiki/Proximal_policy_optimization) agent. It wins 65.5% of its games on 60 held-out procedural levels, about the same as greedy (64.5%). Random wins 24.5% there and lookahead 75.0%. On the same levels and seeds PPO is 1.0 points ahead of greedy (95% interval −0.6 to +2.7) and 0.6 ahead of the scripted policy it was cloned from (−0.5 to +1.7). Greedy wins every episode on 20 of the 60 levels and none on 10, so about half the set says little about that gap.

That result needs two caveats. First, for every valid swap, PPO's observation contains the value of simulating that swap one move ahead, which is what greedy computes. A scripted policy that just picks the highest of those values wins 64.9%. Second, the run starts by [cloning](https://en.wikipedia.org/wiki/Imitation_learning#Behavior_Cloning) that scripted policy, and the first checkpoint, at 100k steps, already wins 62.4%. So cloning reproduced the teacher, and I have no evidence that reinforcement learning added anything: the agent never gets past the heuristic it is shown. PPO doesn't add a skill level of its own, which is why the tiers are the three scripted agents and PPO only appears as an extra column.

- On 17 of the 19 designed levels PPO is within three points of greedy. It is 5 points ahead on `iron-crates` and 7 on `triple-order`, and the scripted policy it was cloned from is ahead of greedy there too (by 5.0 and 8.6 points).
- The 65.5% belongs to the best of eight checkpoints. I picked it on the same held-out set, so the number is a little optimistic.
- Six earlier runs stayed close to the random agent. They were short and were trained under earlier rules, so they can't tell me whether PPO can learn this game from the raw board.
- PPO can only swap. Unlike the three ladder agents, it can't tap a special item to fire it.

![Win rates](results/figures/win_rates.png)

The same win rates as a heatmap, with PPO as a fourth column.

![PPO training runs](results/figures/training_attempts.png)

Four of the seven training runs, the only ones committed (in `results/training/`). The dashed lines show what the scripted agents score under the same reward and the current rules, so for the three earlier runs they are only a rough reference. [docs/METHODOLOGY.md](docs/METHODOLOGY.md) explains what was wrong in the 2023 version and what replaced it.

## Related work

Estimating match-3 difficulty with agents is an established idea, and this project doesn't add a new method. It is a small version that anyone can rerun, with the statistics written out.

- [Gudmundsson et al. (2018)](https://doi.org/10.1109/CIG.2018.8490442) train a network on player data from Candy Crush Saga and Candy Crush Soda Saga to predict the move a human would make, and use it to estimate level difficulty.
- [Kristensen, Valdivia and Burelli (2020)](https://arxiv.org/abs/2306.14626) compare a reinforcement learning agent with the completion rates of real players in Lily's Garden. The agent doesn't match the players overall, but its results per level track theirs.
- [Shin et al. (2020)](https://doaj.org/article/2ab9580c4542494ab96e9a7ee8827101) define five strategic plays for a match-3 game and train reinforcement learning agents on them.
- [Roohi et al. (2021)](https://arxiv.org/abs/2107.12061) predict pass and churn rates from AI players. They add Monte Carlo tree search to a reinforcement learning agent and find that an agent's best runs predict better than its average.

All four check their agents against real player data. This project has none, which is its main limit.

## Project layout

```
Assets/Scripts/Match3      Simulation, rules, seeded RNG, scripted agents (no UnityEngine)
Assets/Scripts/Project     Level catalog, settings, human session log, editor setup that builds scenes and assets
Assets/Scripts/Agents      ML-Agents sensor, actuator, agent, training areas
Assets/Scripts/Game        Board view, swipe input, uGUI menu and HUD
Assets/Scripts/Evaluation  Batch evaluation, Difficulty Evaluator editor window
tools/Match3.Cli           Command-line evaluator for the scripted agents
analysis/                  Statistics, report and figures (Python 3.12)
training/                  ML-Agents config and scripts (Python 3.10)
```

## Running

Open the project in Unity 6000.3 and run `Assets/Scenes/Main.unity`. Pick a player (yourself or an agent) and then a level. The Difficulty Evaluator window is under `Match3 > Difficulty Evaluator`.

![Menu](docs/media/menu.png)

To reproduce the results:

```bash
dotnet run -c Release --project tools/Match3.Cli -- evaluate --levels Assets/Levels --episodes 500 --out results/episodes/heuristics.csv
```

```bash
dotnet run -c Release --project tools/Match3.Cli -- procedural --seed 2026 --count 60 --episodes 20 --out results/validation/heuristics.csv
```

```bash
dotnet run -c Release --project tools/Match3.Cli -- skill-curve --levels Assets/Levels --episodes 200 --out results/episodes/skill_curve.csv
```

```bash
dotnet run -c Release --project tools/Match3.Cli -- procedural --seed 2026 --count 60 --episodes 20 --policies preview,simulatedswap --out results/validation/observation_baselines.csv
```

```bash
dotnet run -c Release --project tools/Match3.Cli -- evaluate --levels Assets/Levels --episodes 500 --policies simulatedswap --out results/episodes/simulatedswap.csv
```

```bash
cd analysis && uv run m3eval select-tiers --validation ../results/validation/checkpoints.csv ../results/validation/heuristics.csv --out ../results --single
```

```bash
cd analysis && uv run m3eval report --episodes ../results/episodes/heuristics.csv ../results/episodes/ppo.csv --out ../results --training-dir ../results/training --validation-heuristics ../results/validation/heuristics.csv --skill-curve ../results/episodes/skill_curve.csv --middle-variant ../results/episodes/simulatedswap.csv --validation-checkpoints ../results/validation/checkpoints.csv --validation-baselines ../results/validation/observation_baselines.csv
```

`results/episodes/ppo.csv` and `results/validation/checkpoints.csv` come from the PPO agent, so they need Unity. Enter Play mode in `Assets/Scenes/Evaluation.unity` for the designed levels, or in `Assets/Scenes/Validation.unity` for the held-out ones. Both scenes run `EvaluationRunner`. PPO samples its actions without a fixed seed, so a rerun shifts its win rates by a few points. The eight checkpoints that the `Validation` scene plays are in `Assets/Models/Checkpoints`, and `Assets/Models/ppo.onnx` is a copy of the chosen one (300k steps).

Training (`training/train.sh`) runs against the Unity Editor. It starts by [cloning behaviour](https://en.wikipedia.org/wiki/Imitation_learning#Behavior_Cloning) from demos in `training/demos-sim/`. Record those in `Assets/Scenes/Demonstrations.unity` with the `simulatedswap` teacher (`-demoTeacher simulatedswap -demoDirectory training/demos-sim`), then run `training/patch_demos.py` to fix their headers and action pairing. The demos are not committed.

To run the tests:

```bash
dotnet test tests/Match3.Core.Tests
```

```bash
cd analysis && uv run pytest
```

## AI assistance

I built this rewrite with an AI coding assistant ([Claude Code](https://claude.com/claude-code)).

## License

MIT. All the code here is new. The tiles, interface, background and font are from [Kenney](https://kenney.nl) (CC0) and live in `Assets/Art/Kenney`. The sprites in `Assets/Sprites/Game` (rocket, bomb, disco ball, crate, cell and panel) are the project's own and are also under the MIT license. `Assets/TextMesh Pro` holds Unity's TextMesh Pro essential resources, which the editor setup imports. They are not under the MIT license. They stay under the Unity Companion License, the Liberation Sans font under the SIL Open Font License (`Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`) and the emoji sprites under the terms in `Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt`. Unity's copyright notice and the other third-party notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
