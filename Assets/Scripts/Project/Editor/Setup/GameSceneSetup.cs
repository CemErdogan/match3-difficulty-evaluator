using System.Linq;
using Agents.Learning.Runtime;
using Evaluation.Runtime;
using Game.Boards.Runtime;
using Game.Controls.Runtime;
using Game.Flow.Runtime;
using Project.Levels.Runtime;
using Project.Settings.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Project.Setup.Editor
{
    public static class GameSceneSetup
    {
        private const int BackdropOrder = -1;
        private const int BodyOrder = 1;
        private const float CameraDepth = -10f;
        private const int TestEpisodes = 500;
        private const int TestAgentsPerLevel = 25;
        private const string TestOutput = "results/episodes/ppo.csv";
        private const int ValidationEpisodes = 20;
        private const int ValidationAgentsPerLevel = 10;
        private const string ValidationOutput = "results/validation/checkpoints.csv";

        public static void BuildPrefabs(TileSprites sprites)
        {
            AssetUtility.EnsureFolder(SetupPaths.GamePrefabsFolder);
            var material = AssetDatabase.LoadAssetAtPath<Material>(SetupPaths.UnlitSpriteMaterial);

            var tile = new GameObject("Tile");
            var view = tile.AddComponent<TileView>();
            var body = CreateRenderer("Body", tile.transform, material, BodyOrder);
            body.sprite = sprites.Colors[0];
            AssetUtility.SetReference(view, "body", body);
            PrefabUtility.SaveAsPrefabAsset(tile, SetupPaths.TilePrefab);
            Object.DestroyImmediate(tile);

            var cell = new GameObject("Cell");
            var cellRenderer = cell.AddComponent<SpriteRenderer>();
            cellRenderer.sprite = sprites.Cell;
            cellRenderer.sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(cell, SetupPaths.CellPrefab);
            Object.DestroyImmediate(cell);
        }

        public static void BuildMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var settings = AssetDatabase.LoadAssetAtPath<GameSettings>(SetupPaths.GameSettings);
            var viewSettings = AssetDatabase.LoadAssetAtPath<ViewSettings>(SetupPaths.ViewSettings);
            var sprites = AssetDatabase.LoadAssetAtPath<TileSprites>(SetupPaths.TileSprites);
            var levels = AssetDatabase.LoadAssetAtPath<LevelCatalog>(SetupPaths.LevelCatalog);
            var tiers = AssetDatabase.LoadAssetAtPath<AgentTierCatalog>(SetupPaths.AgentTiers);
            var agent = AssetDatabase.LoadAssetAtPath<Match3Agent>(SetupPaths.AgentPrefab);
            var tilePrefab = AssetDatabase.LoadAssetAtPath<TileView>(SetupPaths.TilePrefab);
            var cellPrefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(SetupPaths.CellPrefab);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = viewSettings.Background;
            cameraObject.transform.position = new Vector3(0f, 0f, CameraDepth);

            var backdrop = new GameObject("Backdrop").AddComponent<SpriteRenderer>();
            backdrop.sprite = sprites.Backdrop;
            backdrop.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SetupPaths.UnlitSpriteMaterial);
            backdrop.sortingOrder = BackdropOrder;

            var boardView = new GameObject("Board").AddComponent<BoardView>();
            AssetUtility.SetReference(boardView, "tilePrefab", tilePrefab);
            AssetUtility.SetReference(boardView, "cellPrefab", cellPrefab);
            AssetUtility.SetReference(boardView, "sprites", sprites);
            AssetUtility.SetReference(boardView, "settings", viewSettings);
            AssetUtility.SetReference(boardView, "viewCamera", camera);
            AssetUtility.SetReference(boardView, "backdrop", backdrop);

            var input = new GameObject("Input").AddComponent<SwipeInput>();
            AssetUtility.SetReference(input, "board", boardView);
            AssetUtility.SetReference(input, "settings", viewSettings);

            var ui = InterfaceSetup.BuildCanvas(sprites);

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var controller = new GameObject("Game").AddComponent<GameController>();
            AssetUtility.SetReference(controller, "board", boardView);
            AssetUtility.SetReference(controller, "input", input);
            AssetUtility.SetReference(controller, "ui", ui);
            AssetUtility.SetReference(controller, "settings", settings);
            AssetUtility.SetReference(controller, "view", viewSettings);
            AssetUtility.SetReference(controller, "levels", levels);
            AssetUtility.SetReference(controller, "tiers", tiers);
            AssetUtility.SetReference(controller, "agentPrefab", agent);

            EditorSceneManager.SaveScene(scene, SetupPaths.MainScene);
        }

        public static void BuildEvaluationScene()
        {
            BuildRunnerScene(SetupPaths.EvaluationScene, SetupPaths.AgentTiers, false, TestEpisodes, TestAgentsPerLevel, TestOutput);
        }

        public static void BuildValidationScene()
        {
            BuildRunnerScene(SetupPaths.ValidationScene, SetupPaths.CheckpointCatalog, true, ValidationEpisodes, ValidationAgentsPerLevel, ValidationOutput);
        }

        private static void BuildRunnerScene(string scenePath, string tiersPath, bool validation, int episodes, int agentsPerLevel, string output)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var runner = new GameObject("EvaluationRunner").AddComponent<EvaluationRunner>();
            AssetUtility.SetReference(runner, "agentPrefab", AssetDatabase.LoadAssetAtPath<Match3Agent>(SetupPaths.AgentPrefab));
            AssetUtility.SetReference(runner, "levels", AssetDatabase.LoadAssetAtPath<LevelCatalog>(SetupPaths.LevelCatalog));
            AssetUtility.SetReference(runner, "tiers", AssetDatabase.LoadAssetAtPath<AgentTierCatalog>(tiersPath));
            AssetUtility.SetReference(runner, "settings", AssetDatabase.LoadAssetAtPath<GameSettings>(SetupPaths.GameSettings));
            var serialized = new SerializedObject(runner);
            serialized.FindProperty("useValidationLevels").boolValue = validation;
            serialized.FindProperty("episodesPerLevel").intValue = episodes;
            serialized.FindProperty("agentsPerLevel").intValue = agentsPerLevel;
            serialized.FindProperty("outputPath").stringValue = output;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        public static void RegisterBuildScenes()
        {
            EditorBuildSettings.scenes = new[] { SetupPaths.MainScene }
                .Select(path => new EditorBuildSettingsScene(path, true))
                .ToArray();
        }

        private static SpriteRenderer CreateRenderer(string name, Transform parent, Material material, int order)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
