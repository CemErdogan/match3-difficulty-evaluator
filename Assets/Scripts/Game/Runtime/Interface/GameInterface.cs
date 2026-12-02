using System;
using System.Collections.Generic;
using Game.Boards.Runtime;
using Game.Flow.Runtime;
using Match3.Levels.Runtime;
using Match3.Sessions.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Interface.Runtime
{
    public class GameInterface : MonoBehaviour
    {
        [SerializeField] private TileSprites sprites;

        [Header("Menu")]
        [SerializeField] private GameObject menu;
        [SerializeField] private RectTransform playerList;
        [SerializeField] private RectTransform levelList;
        [SerializeField] private PlayerButton playerButtonPrefab;
        [SerializeField] private LevelCard levelCardPrefab;

        [Header("Hud")]
        [SerializeField] private GameObject hud;
        [SerializeField] private TMP_Text levelName;
        [SerializeField] private DifficultyChip levelChip;
        [SerializeField] private TMP_Text moves;
        [SerializeField] private TMP_Text score;
        [SerializeField] private RectTransform goalList;
        [SerializeField] private GoalItem goalPrefab;
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private TMP_Text player;

        [Header("Result")]
        [SerializeField] private GameObject result;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultDetails;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;

        private readonly List<PlayerButton> _playerButtons = new();
        private readonly List<GoalItem> _goals = new();

        public event Action<LevelData> LevelChosen;
        public event Action<int> PlayerChosen;
        public event Action RetryRequested;
        public event Action MenuRequested;

        private void Awake()
        {
            retryButton.onClick.AddListener(() => RetryRequested?.Invoke());
            menuButton.onClick.AddListener(() => MenuRequested?.Invoke());
        }

        public void ShowMenu(IReadOnlyList<LevelData> levels, IReadOnlyList<PlayerOption> players, int selected)
        {
            Clear(playerList);
            _playerButtons.Clear();
            for (var i = 0; i < players.Count; i++)
            {
                var index = i;
                var button = Instantiate(playerButtonPrefab, playerList);
                button.Bind(players[i].Name, () => PlayerChosen?.Invoke(index));
                _playerButtons.Add(button);
            }

            SelectPlayer(selected);
            Clear(levelList);
            foreach (var level in levels)
            {
                Instantiate(levelCardPrefab, levelList).Bind(level, chosen => LevelChosen?.Invoke(chosen));
            }

            menu.SetActive(true);
            hud.SetActive(false);
            result.SetActive(false);
        }

        public void SelectPlayer(int index)
        {
            for (var i = 0; i < _playerButtons.Count; i++)
            {
                _playerButtons[i].SetSelected(i == index);
            }
        }

        public void Bind(GameSession session, string playerName)
        {
            menu.SetActive(false);
            result.SetActive(false);
            hud.SetActive(true);
            var level = session.Level;
            levelName.text = level.displayName;
            levelChip.Show(level.designerLabel);
            player.text = string.Format(InterfaceText.PlayerFormat, playerName);
            Clear(goalList);
            _goals.Clear();
            if (level.goalType != GoalType.Score)
            {
                foreach (var _ in level.collectTargets)
                {
                    _goals.Add(Instantiate(goalPrefab, goalList));
                }
            }

            Refresh(session);
        }

        public void Refresh(GameSession session)
        {
            var level = session.Level;
            moves.text = session.MovesLeft.ToString();
            var isScore = level.goalType == GoalType.Score;
            score.gameObject.SetActive(isScore);
            score.text = isScore ? string.Format(InterfaceText.ScoreFormat, session.Score, level.targetScore) : string.Empty;
            for (var i = 0; i < _goals.Count; i++)
            {
                var target = level.collectTargets[i];
                var remaining = Mathf.Max(0, target.count - session.Collected[target.color]);
                _goals[i].Show(sprites.Colors[target.color], remaining);
            }

            progressFill.anchorMax = new Vector2(Mathf.Clamp01(session.GoalProgress), 1f);
        }

        public void ShowResult(GameSession session)
        {
            resultTitle.text = session.Status == SessionStatus.Won ? InterfaceText.Won : InterfaceText.Lost;
            resultDetails.text = string.Format(InterfaceText.ResultFormat, session.Score, session.MovesLeft);
            result.SetActive(true);
        }

        private static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }
    }
}
