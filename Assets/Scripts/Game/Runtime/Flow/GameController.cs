using System;
using System.Collections.Generic;
using Agents.Learning.Runtime;
using Game.Boards.Runtime;
using Game.Controls.Runtime;
using Game.Interface.Runtime;
using Match3.Boards.Runtime;
using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Match3.Policies.Runtime;
using Match3.Sessions.Runtime;
using Project.Levels.Runtime;
using Project.Sessions.Runtime;
using Project.Settings.Runtime;
using UnityEngine;

namespace Game.Flow.Runtime
{
    public class GameController : MonoBehaviour
    {
        [SerializeField] private BoardView board;
        [SerializeField] private SwipeInput input;
        [SerializeField] private GameInterface ui;
        [SerializeField] private GameSettings settings;
        [SerializeField] private ViewSettings view;
        [SerializeField] private LevelCatalog levels;
        [SerializeField] private AgentTierCatalog tiers;
        [SerializeField] private Match3Agent agentPrefab;

        private readonly List<PlayerOption> _players = new();
        private int _selectedPlayer;
        private LevelData _level;
        private GameSession _session;
        private IPolicy _policy;
        private Match3Agent _agent;
        private bool _busy;
        private bool _waitingForAgentSession;
        private float _nextAiMoveAt;

        public GameSession Session => _session;
        public bool IsBusy => _busy || board.IsAnimating;

        private void Start()
        {
            _players.Add(new PlayerOption(PlayerOption.HumanName, PlayerKind.Human));
            foreach (var name in HeuristicPolicies.All)
            {
                _players.Add(new PlayerOption(name, PlayerKind.Heuristic));
            }

            if (tiers != null)
            {
                for (var i = 0; i < tiers.Tiers.Count; i++)
                {
                    _players.Add(new PlayerOption(tiers.Tiers[i].name, PlayerKind.Learned, i));
                }
            }

            input.MoveRequested += OnHumanMove;
            ui.LevelChosen += level => Begin(level, _players[_selectedPlayer]);
            ui.PlayerChosen += index =>
            {
                _selectedPlayer = index;
                ui.SelectPlayer(index);
            };
            ui.RetryRequested += () => Begin(_level, _players[_selectedPlayer]);
            ui.MenuRequested += ShowMenu;
            ShowMenu();
        }

        public void Begin(LevelData level, PlayerOption player)
        {
            Begin(level, player, (ulong)DateTime.UtcNow.Ticks);
        }

        public void Begin(LevelData level, PlayerOption player, ulong seed)
        {
            _level = level;
            _policy = null;
            _busy = false;
            switch (player.Kind)
            {
                case PlayerKind.Learned:
                    StartAgent(level, player, seed);
                    return;
                case PlayerKind.Heuristic:
                    _policy = HeuristicPolicies.Create(player.Name, seed);
                    break;
            }

            Attach(new GameSession(level, settings.Scoring, seed), player.Name);
        }

        private void ShowMenu()
        {
            _session = null;
            input.Accepting = false;
            ui.ShowMenu(levels.Levels, _players, _selectedPlayer);
        }

        private void Attach(GameSession session, string playerName)
        {
            _session = session;
            board.Show(session);
            ui.Bind(session, playerName);
            _nextAiMoveAt = Time.time + view.AiThinkSeconds;
        }

        private void StartAgent(LevelData level, PlayerOption player, ulong seed)
        {
            if (_agent == null)
            {
                _agent = Instantiate(agentPrefab, transform);
                _agent.AutoRequestDecisions = false;
                _agent.RecordSteps = true;
                _agent.SessionStarted += OnAgentSessionStarted;
                _agent.MoveResolved += (session, resolution) => Animate(session, resolution);
            }

            InferenceSetup.UseModel(_agent, tiers.Tiers[player.TierIndex]);
            _agent.LevelProvider = new FixedLevelProvider(level, (int)(seed % int.MaxValue));
            _waitingForAgentSession = true;
            if (_agent.gameObject.activeSelf)
            {
                _agent.EndEpisode();
            }
            else
            {
                _agent.gameObject.SetActive(true);
            }
        }

        private void OnAgentSessionStarted(GameSession session)
        {
            if (!_waitingForAgentSession || session == null)
            {
                return;
            }

            _waitingForAgentSession = false;
            Attach(session, _players[_selectedPlayer].Name);
        }

        private void Update()
        {
            if (_session == null || _session.Status != SessionStatus.Playing)
            {
                input.Accepting = false;
                return;
            }

            var player = _players[_selectedPlayer];
            input.Accepting = player.Kind == PlayerKind.Human && !IsBusy;
            if (IsBusy || player.Kind == PlayerKind.Human || Time.time < _nextAiMoveAt)
            {
                return;
            }

            if (player.Kind == PlayerKind.Heuristic)
            {
                Animate(_session, _session.Apply(_policy.Choose(_session)));
            }
            else if (_agent != null && _agent.Session == _session)
            {
                _busy = true;
                _agent.RequestMove();
            }
        }

        private void OnHumanMove(Move move)
        {
            if (IsBusy || _session == null)
            {
                return;
            }

            if (_session.IsValid(move))
            {
                Animate(_session, _session.Apply(move));
                return;
            }

            if (!move.IsTap)
            {
                _ = board.PlayRejectedSwap(move);
            }
        }

        private async void Animate(GameSession session, MoveResolution resolution)
        {
            if (session != _session)
            {
                _busy = false;
                return;
            }

            _busy = true;
            try
            {
                await board.Play(resolution);
            }
            finally
            {
                _busy = false;
            }

            if (session != _session)
            {
                return;
            }

            ui.Refresh(session);
            _nextAiMoveAt = Time.time + view.AiThinkSeconds;
            if (session.Status == SessionStatus.Playing)
            {
                return;
            }

            if (_players[_selectedPlayer].Kind == PlayerKind.Human)
            {
                HumanSessionLog.Append(session);
            }

            ui.ShowResult(session);
        }
    }
}
