using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Evaluation.Estimates.Editor;
using Match3.Episodes.Runtime;
using Match3.Levels.Runtime;
using Project.Levels.Runtime;
using Project.Settings.Runtime;
using UnityEditor;
using UnityEngine;

namespace Evaluation.Window.Editor
{
    public class DifficultyEvaluatorWindow : EditorWindow
    {
        private const string MenuPath = "Match3/Difficulty Evaluator";
        private const string Title = "Difficulty Evaluator";
        private const int MinEpisodes = 50;
        private const int MaxEpisodes = 2000;
        private const int DefaultEpisodes = 300;
        private const float BarHeight = 18f;
        private const float LabelWidth = 90f;
        private const float RateWidth = 150f;

        private static readonly Color BarColor = new(0.22f, 0.53f, 0.9f);
        private static readonly Color TrackColor = new(0.2f, 0.2f, 0.22f);

        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private GameSettings settings;
        [SerializeField] private int levelIndex;
        [SerializeField] private int episodes = DefaultEpisodes;

        private List<PolicyEstimate> _results;
        private CancellationTokenSource _cancel;
        private float _progress;
        private bool _running;

        [MenuItem(MenuPath)]
        public static void Open()
        {
            GetWindow<DifficultyEvaluatorWindow>(Title).Show();
        }

        private void OnEnable()
        {
            catalog ??= FindAsset<LevelCatalog>();
            settings ??= FindAsset<GameSettings>();
        }

        private void OnGUI()
        {
            catalog = (LevelCatalog)EditorGUILayout.ObjectField("Levels", catalog, typeof(LevelCatalog), false);
            settings = (GameSettings)EditorGUILayout.ObjectField("Settings", settings, typeof(GameSettings), false);
            if (catalog == null || settings == null || catalog.Levels.Count == 0)
            {
                EditorGUILayout.HelpBox("Run Match3/Setup/Rebuild Project Assets first.", MessageType.Info);
                return;
            }

            var names = catalog.Levels.Select(l => $"{l.displayName}  ({l.designerLabel.ToString().ToLowerInvariant()})").ToArray();
            levelIndex = Mathf.Clamp(EditorGUILayout.Popup("Level", levelIndex, names), 0, names.Length - 1);
            episodes = EditorGUILayout.IntSlider("Episodes per agent", episodes, MinEpisodes, MaxEpisodes);
            var level = catalog.Levels[levelIndex];
            EditorGUILayout.LabelField("Layout", $"{level.width}×{level.height}, {level.colorCount} colors, {level.moveLimit} moves, {Goal(level)}");

            using (new EditorGUI.DisabledScope(_running))
            {
                if (GUILayout.Button("Estimate difficulty"))
                {
                    Estimate(level);
                }
            }

            if (_running)
            {
                var rect = GUILayoutUtility.GetRect(1f, BarHeight);
                EditorGUI.ProgressBar(rect, _progress, $"{_progress:P0}");
                if (GUILayout.Button("Cancel"))
                {
                    _cancel.Cancel();
                }

                Repaint();
                return;
            }

            if (_results == null)
            {
                EditorGUILayout.HelpBox("Random, greedy and lookahead agents each play the level on the same seeded boards. PPO tiers are added by the full evaluation (Assets/Scenes/Evaluation.unity).", MessageType.None);
                return;
            }

            DrawResults(level);
        }

        private void DrawResults(LevelData level)
        {
            EditorGUILayout.Space();
            foreach (var estimate in _results)
            {
                var rect = GUILayoutUtility.GetRect(1f, BarHeight + 4f);
                var label = new Rect(rect.x, rect.y, LabelWidth, BarHeight);
                var bar = new Rect(rect.x + LabelWidth, rect.y + 2f, rect.width - LabelWidth - RateWidth, BarHeight - 4f);
                var text = new Rect(bar.xMax + 6f, rect.y, RateWidth, BarHeight);
                EditorGUI.LabelField(label, estimate.Policy);
                EditorGUI.DrawRect(bar, TrackColor);
                EditorGUI.DrawRect(new Rect(bar.x, bar.y, bar.width * (float)estimate.WinRate, bar.height), BarColor);
                EditorGUI.LabelField(text, $"{estimate.WinRate:P0}  [{estimate.Low:P0}, {estimate.High:P0}]");
            }

            var band = DifficultyBands.Estimate(_results.Select(r => r.WinRate).ToList());
            var agrees = band == level.designerLabel;
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                agrees
                    ? $"Estimated {band.ToString().ToLowerInvariant()}, matching the designer label."
                    : $"Estimated {band.ToString().ToLowerInvariant()}, but the level is labelled {level.designerLabel.ToString().ToLowerInvariant()}.",
                agrees ? MessageType.Info : MessageType.Warning);
        }

        private async void Estimate(LevelData level)
        {
            _running = true;
            _progress = 0f;
            _results = null;
            _cancel = new CancellationTokenSource();
            var scoring = settings.Scoring;
            var count = episodes;
            var token = _cancel.Token;
            try
            {
                _results = await Task.Run(() => HeuristicEstimator.Run(level, scoring, count, token, p => _progress = p), token);
            }
            catch (System.OperationCanceledException)
            {
                _results = null;
            }

            _running = false;
            Repaint();
        }

        private static string Goal(LevelData level)
        {
            return level.goalType == GoalType.Score
                ? $"score {level.targetScore:N0}"
                : "collect " + string.Join(", ", level.collectTargets.Select(t => $"{t.count}× color {t.color}"));
        }

        private static T FindAsset<T>() where T : Object
        {
            var guid = AssetDatabase.FindAssets($"t:{typeof(T).Name}").FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
