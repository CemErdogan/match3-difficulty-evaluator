# Methodology

This project is my own rewrite of a 2023 BSc capstone that I co-wrote at Dokuz Eylül University. I credit the original in the README. The question hasn't changed: can agents of different skill tell a level designer whether a match-3 level is easy, medium or hard? Most of the method is new, because the original had problems I only understood later.

## What was wrong in 2023 and what replaced it

### Skill tiers

The 2023 skill tiers weren't really tiers. The "novice" model was rewarded +0.5 per match and −0.25 per move. The "intermediate" model got +1 and −0.5. Scaling every reward by the same constant doesn't change the optimal policy, so the two models were trained toward the same behaviour. The only intended difference between them was a number that cancels out.

For the rewrite I planned to use [PPO](https://en.wikipedia.org/wiki/Proximal_policy_optimization) checkpoints as tiers. Seven training runs didn't produce a spread of skill, so the ladder is random < greedy < lookahead. I test that ordering instead of assuming it (see Statistics below), and I report the best PPO checkpoint as an extra agent.

- The first six runs stayed close to the random agent. None of them ran long, and all six were trained under earlier rules, before special swaps, combos, the disco ball and crates were added. The three committed curves stop at 740k, 300k and 200k steps, and the other three stopped at 300k or earlier (read from their run folders, which are not committed). That is too short to say whether PPO can learn the game from the raw board. Two problems are known. First, the swap-preview channels only held, for each swap, the number of cubes it matches at once, with colours that are not an unfinished target on a collect level weighted 0.2, and the total capped at six. A scripted policy that follows that value exactly (`preview`) wins 31.6% on the held-out levels under the current rules, so that input was worth little. Second, the imitation run used demonstrations that paired each observation with the previous step's action. In a one-off check (not regenerated from `results/`), only about 14% of those labels were legal moves. `training/patch_demos.py` now re-pairs them. I did not test either problem on its own: the seventh run fixed both at once and ran longer, so the effect of each one is unknown.
- The seventh run replaces the count with the value of a one-move simulation of each swap, scored the way greedy scores it. It starts by cloning a scripted policy that picks the highest value (`simulatedswap`, 64.9%). The cloning weight is annealed to zero over the first 1M steps. The run reaches 65.5%, level with greedy (64.5%) and with its teacher. The first checkpoint, at 100k steps, already scores 62.4%, and the eight checkpoints up to 3M steps stay between 62% and 66%. Compared on the same levels and seeds, the best checkpoint is 1.0 points ahead of greedy (95% interval −0.6 to +2.7) and 0.6 ahead of its teacher (−0.5 to +1.7). Those intervals resample the 60 levels. So there is still nothing to build tiers from. Cloning reproduced the teacher, I have no evidence that the reinforcement learning added anything, and the agent never gets past the heuristic it is shown.
- I chose the best checkpoint on the same held-out levels I report it on, so its 65.5% is slightly optimistic. Two checkpoints tie at 786 wins of 1,200. One is from 300k steps, when cloning was still being annealed out (it ends at 1M). The other is the last one, at 3M. I use the earlier one.
- Four of the runs are committed as CSVs in `results/training/` and plotted in `results/figures/training_attempts.png`. Its dashed baselines use the current rules, so for the three early runs they are only a rough reference. The `preview` and `simulatedswap` baselines are in `results/validation/observation_baselines.csv`. The eight ONNX checkpoints of the seventh run are in `Assets/Models/Checkpoints`, and `Assets/Models/ppo.onnx` is a copy of the chosen one. The raw ML-Agents run folders (`training/results/`) and the demonstrations are not in the repository.

### Reward

The 2023 reward didn't ask for a win: it was paid per destroyed gem. That teaches the agent to make big explosions and gives it no reason to finish the level. The reward is now the change in goal progress (0 → 1 over a level) plus a bonus for winning that grows with the moves left.

### Test levels

In 2023 the test levels were the training levels. Each model was trained and then judged on the same three hand-made levels, which says nothing about a level it hasn't seen, and judging unseen levels is the whole point of the tool. Training now uses [procedurally generated](https://en.wikipedia.org/wiki/Procedural_generation) levels with random size, colours, holes, goal type, move limit and target. The agent never sees the designed levels during training.

### Statistics

The 2023 statistics answered a different question. The original ran [t-tests](https://en.wikipedia.org/wiki/Student%27s_t-test) on move counts:
- It used one human per tier.
- A failed episode was coded as "move limit + 1".
- A p-value above 0.025 was read as "the AI plays like a human".

A non-significant result only means the test couldn't tell the two apart, and with one person per group it had almost no power to see anything.

In the rewrite I do this instead:
- Each (level, agent) pair is played 500 times on seeded boards. Win rate is the primary measure, reported with a 95% [Wilson interval](https://en.wikipedia.org/wiki/Binomial_proportion_confidence_interval#Wilson_score_interval).
- Every agent plays the same 500 board seeds. Neighbouring tiers are compared with an exact [McNemar test](https://en.wikipedia.org/wiki/McNemar%27s_test) on the paired win/loss outcomes. The p-values are [Holm](https://en.wikipedia.org/wiki/Holm%E2%80%93Bonferroni_method)-corrected across all levels and pairs.
- Moves left on winning episodes are compared with [Cliff's delta](https://en.wikipedia.org/wiki/Effect_size), which needs no normality assumption and isn't distorted by failures.
- A claim that agents play like humans needs an [equivalence test (TOST)](https://en.wikipedia.org/wiki/Equivalence_test#TOST_procedure) with a margin chosen in advance (±10 percentage points) and at least 30 human sessions per level. The game logs human sessions in the same CSV format. Until real sessions exist, I make no claim about humans.

### Level labels

The 2023 levels didn't match their labels. In the report, "easy" was 10 moves for 10,000 points and "medium" was 12 moves for 5,000 points. I recreated the three levels with their original labels, taking board size, colours, moves and target from the report's screenshots, and asked the evaluator to judge them.

The points are on the same scale in both versions. The 2023 code, printed in the report's appendix, gives 100 points per destroyed gem and 200 more for a match of four or more. This rewrite gives 100 per cleared tile and 200 per special item created, and a match of four or more always creates one.

They are played under this rewrite's rules, which differ from the original game's in other ways. In 2023 a match of four or more exploded a 3 × 3 area at once. Here a match of four leaves a rocket, an L or T shape leaves a bomb, and a straight run of five leaves a disco ball. So "mislabelled" is a verdict on the recreations and may not hold for the original game.

### Reproducibility

Nothing in 2023 was reproducible. The game used `UnityEngine.Random` and stepped the training through animation timers of 0.3 to 0.5 s. The simulation is now pure C# with a seeded [PCG32](https://en.wikipedia.org/wiki/Permuted_congruential_generator) generator, so the same seed and moves always give the same board. Views only replay what the simulation already decided.

## Definitions

- An episode is one attempt at a level, from a seeded board until the goal is met (win) or the moves run out (loss).
- The board seed is `SeedSchedule.BoardSeed(levelId, episode)`. Every agent shares it, so episode *k* starts from the same board for all of them.
- Refills come from one stream per column. The *n*-th item to drop into column *x* is a hash of the board seed, *x* and *n*. Two agents on the same seed get the same items in a column in the same order, but each gets them only as fast as it clears that column, so boards still drift apart. In a one-off check made during the change (on the 17 levels that existed then, not regenerated from `results/`), this barely reduced the number of discordant pairs compared with one shared stream.
- The policy seed is derived from the board seed and the policy name. Policies that simulate ahead (greedy, lookahead) only touch clones with their own seed and never see the real refills.
- Greedy and lookahead use [common random numbers](https://en.wikipedia.org/wiki/Variance_reduction#Common_Random_Numbers_.28CRN.29). Within one decision, greedy scores every candidate swap on clones with the same refill seed, and lookahead gives sample *i* of every candidate the same seed. That way every candidate is judged on the same luck. In a one-off check made during the change, this made greedy and lookahead about one point stronger on average.
- The difficulty band is easy if the weakest tier wins at least 50% of episodes, medium if the middle tier does, and hard otherwise.
- Label agreement is measured by:
  - Exact agreement between band and designer label.
  - [Cohen's κ](https://en.wikipedia.org/wiki/Cohen%27s_kappa#Weighted_kappa) with linear weights between them, which counts easy-vs-hard as a bigger miss than easy-vs-medium.
  - [Kendall's τ-b](https://en.wikipedia.org/wiki/Kendall_rank_correlation_coefficient#Tau-b) between the label (easy < medium < hard) and 1 − mean ladder win rate.
  - Exact agreement has a 95% Wilson interval. κ and τ-b have 95% percentile [bootstrap](https://en.wikipedia.org/wiki/Bootstrapping_%28statistics%29) intervals that resample the 19 levels 2,000 times.
- In the middle-tier check, `simulatedswap` plays the 19 levels on the same board seeds and takes greedy's place in the band rule. It scores a swap the way greedy does. It differs in four details: it never taps a special item, its clones always use the same refill seed for a given number of moves left, it rounds the values to 255 steps, and it breaks ties by board position (swaps to the right first, then the lowest row) where greedy breaks them at random. The two are compared per level with an exact McNemar test, Holm-corrected over the 19 levels.
- The skill curve comes from a mixed agent that plays each move with lookahead with probability *s* and at random otherwise. At *s* = 0 it plays move for move like the random agent, and at *s* = 1 like lookahead, because it reuses their seeds. Its own coin has a separate stream. *s* takes 11 values from 0 to 1, with 200 episodes each.
  - The area is the mean height of the curve, a score between 0 and 1 with no threshold.
  - Skill for 50% is where the curve, made [non-decreasing](https://en.wikipedia.org/wiki/Isotonic_regression), reaches 50%. It is off the scale when random already wins half its games (8 of 19 levels; `two-orders` is the ninth easy level in the bands, but random wins only 94 of its first 200 episodes there, and the curve uses 200) or lookahead does not (`lopsided`).
  - [Bootstrap](https://en.wikipedia.org/wiki/Bootstrapping_%28statistics%29) intervals resample whole episodes, so every *s* keeps its paired board seeds.
  - On these 19 levels the area ranks the labels slightly worse than the mean ladder win rate (τ-b 0.42 against 0.46). I did not test that difference. I keep the area because it gives the hard end a scale, which the three-tier band lacks. The bands still come from the ladder.

## Rules

- A run of three or more same-coloured cubes clears. A run of four leaves a rocket that clears its row or column. An L or T shape leaves a bomb that clears a 3 × 3 area. A straight run of five leaves a disco ball. Rockets, bombs and disco balls have no colour, so they never take part in a colour match.
- A special item can be tapped, which fires it in place and costs one move, or swapped with any neighbour, which fires it on its new cell.
  - A disco ball swapped with a cube clears every cube of that cube's colour. Tapped or set off by an explosion, it clears the most common colour on the board (ties go to the lower colour index).
  - Two specials swapped together combine. Rocket + rocket clears a row and a column, rocket + bomb three rows and three columns, bomb + bomb a 5 × 5 area, and disco + disco the whole board. Disco + rocket or bomb fires a rocket or a bomb blast from the cell of every cube of the most common colour. Each rocket gets a random direction from the session's seeded RNG. Those cubes are cleared as cubes, so they count toward a collect goal and earn no bonus for creating a special.
  - Taps don't count when deciding whether a board is stuck. A shuffle only looks for a valid swap.
- A blocker (crate) has no colour, can't be swapped or matched, and falls like any other item. In a level's mask, `X`, `Y` and `Z` place a crate with one, two or three layers. A match next to it or an explosion over it removes one layer per cascade pass, however many cells touch it. A one-layer crate is then gone. Each hit scores like a cleared tile but counts toward no collect goal. Spawns never create blockers, and a shuffle leaves them in place.
- A level may set `spawnWeights`, one non-negative weight per colour, to bias refills. Without weights, refills are uniform. The starting board is always uniform. Weights only apply to refills.
- Only cubes count toward a collect goal. A cleared rocket, bomb or disco ball counts toward none.
- Boards are generated in one pass. Each cell gets a colour that doesn't complete a run. If the result has no valid move, the generator recolours two cells next to a swap so that one exists. A stuck board is shuffled once (specials stay in place) and repaired the same way, with no retry loop.

## Agents

| Agent | How it plays |
|---|---|
| `random` | Picks uniformly among the valid moves (swaps and taps). |
| [`greedy`](https://en.wikipedia.org/wiki/Greedy_algorithm) | Simulates every valid move once on a cloned board and takes the one with the best goal progress. |
| `lookahead` | For every valid move, runs 6 [Monte-Carlo](https://en.wikipedia.org/wiki/Monte_Carlo_method) rollouts of depth 3 with random continuation. |
| `skill-`*s* | Plays lookahead with probability *s* and random otherwise. It is used only for the skill curve and is outside the ladder. |
| `ppo` | The best PPO checkpoint, trained with ML-Agents on procedural levels. It is reported alongside the ladder and is outside it. |
| `preview`, `simulatedswap` | Pick the swap with the highest value in the old and the current swap channel. They are baselines for what the PPO input is worth and are outside the ladder. |

The PPO agent observes two things:
- A 10 × 20 board with 14 channels. Ten are one-hot: 6 colours, 3 special types and a playable mask. The other four describe swaps. For the swap to the right and the swap upward, they give its simulated value and whether it would create a special. The value is what greedy would score for that swap on a clone of the session, scaled so the best swap on the board is 1. A disco ball sets all three special channels.
- 16 numbers: moves left (as a fraction of the limit and on a fixed scale), goal type, remaining goal overall, and for each colour whether it is a target and how much of it remains.

Its actions are every adjacent swap on the largest board (370), masked down to the valid ones. ML-Agents' match-3 action space has no taps, so PPO can only fire a special by swapping it.

## Known limits

- The bands use a 50% threshold on a three-agent ladder, which is only a convention: a studio would calibrate the threshold against its own player data.
- The band is decided on the point estimate and ignores the interval. A level whose deciding interval contains 50% is a borderline call, and the report marks it with †. One is `hourglass`, where greedy wins 233 of 500. It is hard by the rule and could equally be medium. The other is `two-orders` (random wins 251 of 500, [46%, 55%]), which is easy by the rule and could equally be medium.
- The band also depends on how the middle agent is written. With `simulatedswap` in greedy's place, `hourglass` moves from hard to medium (46.6% to 51.4%). That difference is not significant, and the level is already marked as borderline. On `triple-order` the two differ by 8.6 points (76.0% to 84.6%), which is significant, though the band stays medium. It is the only significant difference on the 19 levels, and `simulatedswap` is never more than 0.4 points behind greedy, although greedy can also tap. I did not test which of the four details causes the `triple-order` difference.
- I set the labels of the 16 new levels myself, so label agreement measures the evaluator against one designer. With only 19 levels the intervals are wide: 0.13 to 0.75 for κ and 0.12 to 0.74 for τ-b. So the agreement is better than chance, but I can't say by how much.
- Agreement depends on when a label was set. It is 10 of 12 on the first designed levels, 1 of 3 on the 2023 recreations and 0 of 4 on the crate and spawn-weight levels, the only ones I know I labelled before evaluating them. I did not record whether the first 12 were labelled before I first ran the evaluator on them, so some of those labels may have been shaped by early results. If they were, the 58% overstates how well the estimate would match an independent label.
- Crates never count toward a goal. In many commercial match-3 games clearing blockers is itself a level goal. Here a goal is a score or a number of cubes of one colour, so the bands mostly measure the move budget against how fast the board clears.
- Blockers fall with gravity. Most commercial games keep crates fixed and refill around them, which makes them harder. Fixed blockers would need a diagonal refill rule, and this simulation does not have one.
- The PPO agent was trained on levels without blockers or spawn weights, and its board channels show a crate of any strength as an empty playable cell. The simulated swap values do account for both, and on `crates`, `stone-garden`, `iron-crates` and `lopsided` it is level with greedy or ahead.
- PPO's observation contains a one-move simulation, so it is not a model-free agent learning from the raw board.
- The skill curve mixes random and lookahead moves, but a real player's mistakes are near-misses. So *s* is a scale for ranking levels and should not be read as a model of a player.
- Agents never get tired or bored. Win rate measures how hard the puzzle is and says nothing about frustration.
- Refill randomness is a large part of match-3 difficulty, so even a perfect agent loses some seeds.
