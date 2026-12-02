using System.Collections.Generic;
using Agents.Boards.Runtime;
using Match3.Policies.Runtime;
using Match3.Sessions.Runtime;
using NUnit.Framework;
using Unity.MLAgents.Actuators;

namespace Agents.Tests
{
    public class TeacherHeuristicTests
    {
        private const int MovesPerEpisode = 8;
        private const int UnsetAction = -1;

        private static readonly ulong[] Seeds = { 1UL, 7UL, 42UL, 99UL };

        private static List<int> PlayWithTeacher(string teacher, ulong seed, List<bool> teacherWouldTap)
        {
            var actions = new List<int>();
            var session = AgentTestSessions.Create(AgentTestSessions.MaskedLevel(), seed);
            AgentTestSessions.PlaceSpecials(session);
            using var harness = new SessionBoardHarness(session);
            harness.Actuator.Teacher = HeuristicPolicies.Create(teacher, seed);
            var shadow = HeuristicPolicies.Create(teacher, seed);
            for (var move = 0; move < MovesPerEpisode && harness.Session.Status == SessionStatus.Playing; move++)
            {
                var label = $"{teacher} seed {seed} move {move}";
                teacherWouldTap?.Add(shadow.Choose(harness.Session).IsTap);
                var mask = harness.WriteMask();
                var buffer = new[] { UnsetAction };
                harness.Actuator.Heuristic(new ActionBuffers(System.Array.Empty<float>(), buffer));
                var index = buffer[0];
                Assert.That(index, Is.Not.EqualTo(UnsetAction), label);
                Assert.That(mask.IsEnabled(index), Is.True, label);
                var boardMove = SessionBoard.ToBoardMove(Unity.MLAgents.Integrations.Match3.Move.FromMoveIndex(index, SessionBoard.MaxSize));
                Assert.That(boardMove.IsTap, Is.False, label);
                Assert.That(harness.Session.IsValid(boardMove), Is.True, label);
                actions.Add(index);
                var movesBefore = harness.Session.MovesUsed;
                harness.Actuator.OnActionReceived(new ActionBuffers(System.Array.Empty<float>(), new[] { index }));
                Assert.That(harness.Session.MovesUsed, Is.EqualTo(movesBefore + 1), label);
            }

            return actions;
        }

        [Test]
        public void Heuristic_WithTeacher_WritesValidSwap_OnBoardWithSpecials()
        {
            var teacherWouldTap = new List<bool>();
            foreach (var teacher in HeuristicPolicies.All)
            {
                foreach (var seed in Seeds)
                {
                    PlayWithTeacher(teacher, seed, teacherWouldTap);
                }
            }

            Assert.That(teacherWouldTap, Does.Contain(true));
        }

        [Test]
        public void Heuristic_WithTeacher_IsDeterministicForSeed()
        {
            foreach (var teacher in HeuristicPolicies.All)
            {
                foreach (var seed in Seeds)
                {
                    var first = PlayWithTeacher(teacher, seed, null);
                    var second = PlayWithTeacher(teacher, seed, null);
                    Assert.That(second, Is.EqualTo(first), $"{teacher} seed {seed}");
                }
            }
        }
    }
}
