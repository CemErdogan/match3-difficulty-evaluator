using System.Linq;
using Agents.Boards.Runtime;
using Agents.Learning.Runtime;
using Agents.Training.Runtime;
using Game.Boards.Runtime;
using Project.Art.Editor;
using Project.Levels.Runtime;
using Project.Settings.Runtime;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Demonstrations;
using Unity.MLAgents.Policies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Project.Setup.Editor
{
    public static class ProjectSetup
    {
        private const string TrainingAreaName = "TrainingArea";
        private const string DemonstrationAreaName = "DemonstrationArea";

        [MenuItem(SetupPaths.MenuRoot + "Setup/Rebuild Project Assets")]
        public static void Run()
        {
            var settings = AssetUtility.LoadOrCreate<GameSettings>(SetupPaths.GameSettings);
            AssetUtility.LoadOrCreate<ViewSettings>(SetupPaths.ViewSettings);
            AssetUtility.LoadOrCreate<AgentTierCatalog>(SetupPaths.AgentTiers);
            BuildLevelCatalog();
            BuildAgentPrefab(settings);
            var sprites = ArtSetup.Build();
            GameSceneSetup.BuildPrefabs(sprites);
            InterfaceSetup.BuildAssets();
            AssetDatabase.SaveAssets();
            BuildTrainingScene();
            AssetUtility.LoadOrCreate<AgentTierCatalog>(SetupPaths.CheckpointCatalog);
            GameSceneSetup.BuildEvaluationScene();
            GameSceneSetup.BuildValidationScene();
            BuildDemonstrationScene();
            GameSceneSetup.BuildMainScene();
            GameSceneSetup.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
        }

        public static LevelCatalog BuildLevelCatalog()
        {
            var catalog = AssetUtility.LoadOrCreate<LevelCatalog>(SetupPaths.LevelCatalog);
            var files = AssetDatabase.FindAssets("t:TextAsset", new[] { SetupPaths.LevelsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".json"))
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();
            var serialized = new SerializedObject(catalog);
            var property = serialized.FindProperty("levels");
            property.arraySize = files.Length;
            for (var i = 0; i < files.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = files[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        public static void BuildAgentPrefab(GameSettings settings)
        {
            AssetUtility.EnsureFolder(SetupPaths.PrefabsFolder);
            var root = new GameObject("Agent-Match3");
            var board = root.AddComponent<SessionBoard>();
            var sensor = root.AddComponent<BoardSensorComponent>();
            AssetUtility.SetReference(sensor, "board", board);
            var actuator = root.AddComponent<SessionActuatorComponent>();
            AssetUtility.SetReference(actuator, "board", board);
            var agent = root.AddComponent<Match3Agent>();
            var behavior = root.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = AgentObservations.BehaviorName;
            behavior.BrainParameters.VectorObservationSize = AgentObservations.Size;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeContinuous(0);
            behavior.BehaviorType = BehaviorType.Default;
            AssetUtility.SetReference(agent, "board", board);
            AssetUtility.SetReference(agent, "settings", settings);
            root.AddComponent<DemonstrationRecorder>().Record = false;
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, SetupPaths.AgentPrefab);
            Object.DestroyImmediate(root);
        }

        public static void BuildTrainingScene()
        {
            AssetUtility.EnsureFolder(SetupPaths.ScenesFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var agentPrefab = AssetDatabase.LoadAssetAtPath<Match3Agent>(SetupPaths.AgentPrefab);
            var settings = AssetDatabase.LoadAssetAtPath<GameSettings>(SetupPaths.GameSettings);
            var area = new GameObject(TrainingAreaName).AddComponent<TrainingArea>();
            AssetUtility.SetReference(area, "agentPrefab", agentPrefab);
            AssetUtility.SetReference(area, "settings", settings);
            EditorSceneManager.SaveScene(scene, SetupPaths.TrainingScene);
        }

        public static void BuildDemonstrationScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var area = new GameObject(DemonstrationAreaName).AddComponent<DemonstrationArea>();
            AssetUtility.SetReference(area, "agentPrefab", AssetDatabase.LoadAssetAtPath<Match3Agent>(SetupPaths.AgentPrefab));
            AssetUtility.SetReference(area, "settings", AssetDatabase.LoadAssetAtPath<GameSettings>(SetupPaths.GameSettings));
            EditorSceneManager.SaveScene(scene, SetupPaths.DemonstrationScene);
        }
    }
}
