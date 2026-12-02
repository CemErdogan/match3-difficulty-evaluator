"""Declare the actuator's action branch in demo headers and fix the pairing.

DemonstrationRecorder copies BehaviorParameters.BrainParameters, which only
describes the agent's own (empty) action spec. Our moves come from an
ActuatorComponent, so the recorded actions have one discrete branch that the
header doesn't mention. This rewrites the header so the trainer accepts them.

The recorder also stores each record's observation with the action taken one
step earlier. When a file is paired that way, every record is re-paired with the
action taken from its own observation, and terminal records, which have no
action of their own, and a trailing record without a successor are dropped.
Files whose actions are already legal under their own masks are left as they are.
"""

from __future__ import annotations

import argparse
from pathlib import Path

from google.protobuf.internal.decoder import _DecodeVarint32
from mlagents.trainers.demo_loader import INITIAL_POS, write_demo
from mlagents_envs.communicator_objects.agent_info_action_pair_pb2 import AgentInfoActionPairProto
from mlagents_envs.communicator_objects.brain_parameters_pb2 import BrainParametersProto
from mlagents_envs.communicator_objects.demonstration_meta_pb2 import DemonstrationMetaProto

LEGAL_SHARE = 0.95
SWAP_ACTIONS = 370


def read(path: Path):
    data = path.read_bytes()
    pos, index = 0, 0
    meta, brain, pairs = None, None, []
    while pos < len(data):
        size, pos = _DecodeVarint32(data, pos)
        if index == 0:
            meta = DemonstrationMetaProto()
            meta.ParseFromString(data[pos : pos + size])
            pos = INITIAL_POS
        elif index == 1:
            brain = BrainParametersProto()
            brain.ParseFromString(data[pos : pos + size])
            pos += size
        else:
            pair = AgentInfoActionPairProto()
            pair.ParseFromString(data[pos : pos + size])
            pairs.append(pair)
            if len(pairs) == meta.number_steps:
                break
            pos += size
        index += 1
    return meta, brain, pairs


def legal(pair, action: int) -> bool:
    mask = pair.agent_info.action_mask
    return 0 <= action < len(mask) and not mask[action]


def action_of(pair) -> int:
    actions = pair.action_info.discrete_actions
    return actions[0] if len(actions) == 1 else -1


def legal_share(pairs, following: int) -> float:
    checked = legal_count = 0
    for index, pair in enumerate(pairs):
        if pair.agent_info.done or index + following >= len(pairs):
            continue
        checked += 1
        legal_count += legal(pair, action_of(pairs[index + following]))
    return legal_count / checked if checked else 0.0


def repair(pairs):
    kept = []
    for index, pair in enumerate(pairs[:-1]):
        if pair.agent_info.done:
            continue
        fixed = AgentInfoActionPairProto()
        fixed.CopyFrom(pair)
        fixed.action_info.CopyFrom(pairs[index + 1].action_info)
        kept.append(fixed)
    return kept


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path)
    parser.add_argument("--branch", type=int, default=SWAP_ACTIONS)
    args = parser.parse_args()
    total = shifted = correct = 0
    files = sorted(args.directory.glob("*.demo"))
    for path in files:
        meta, brain, pairs = read(path)
        brain.action_spec.num_continuous_actions = 0
        brain.action_spec.num_discrete_actions = 1
        del brain.action_spec.discrete_branch_sizes[:]
        brain.action_spec.discrete_branch_sizes.append(args.branch)
        actions = [pair.action_info.discrete_actions for pair in pairs]
        assert all(len(a) == 1 and 0 <= a[0] < args.branch for a in actions), path
        own, next_share = legal_share(pairs, 0), legal_share(pairs, 1)
        if own >= LEGAL_SHARE:
            correct += 1
        elif next_share >= LEGAL_SHARE:
            pairs = repair(pairs)
            meta.number_steps = len(pairs)
            shifted += 1
        else:
            raise SystemExit(f"{path.name}: actions legal {own:.0%} in own record, {next_share:.0%} shifted")
        assert all(
            legal(pair, action_of(pair)) for pair in pairs if not pair.agent_info.done
        ), path
        write_demo(str(path), meta, brain, pairs)
        total += len(pairs)
    print(f"patched {len(files)} files, {total} steps, {shifted} shifted, {correct} already correct")


if __name__ == "__main__":
    main()
