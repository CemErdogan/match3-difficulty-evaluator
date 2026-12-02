using System;
using System.IO;
using System.Linq;
using Agents.Learning.Runtime;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEngine;

namespace Project.Setup.Editor
{
    public static class ModelSetup
    {
        private const string CheckpointPrefix = "checkpoint-";
        private const string TiersJson = "results/tiers.json";

        [Serializable]
        private class TierChoice
        {
            public string name;
            public string checkpoint;
            public int steps;
        }

        [Serializable]
        private class TierChoices
        {
            public TierChoice[] items;
        }

        [MenuItem(SetupPaths.MenuRoot + "Models/Register Checkpoints")]
        public static void RegisterCheckpoints()
        {
            AssetUtility.EnsureFolder(SetupPaths.CheckpointsFolder);
            AssetDatabase.ImportAsset(SetupPaths.CheckpointsFolder, ImportAssetOptions.ImportRecursive);
            var tiers = AssetDatabase.FindAssets("t:ModelAsset", new[] { SetupPaths.CheckpointsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path)
                .Select(path => new AgentTier
                {
                    name = Path.GetFileNameWithoutExtension(path),
                    model = AssetDatabase.LoadAssetAtPath<ModelAsset>(path),
                    trainingSteps = int.Parse(Path.GetFileNameWithoutExtension(path).Substring(CheckpointPrefix.Length))
                })
                .ToArray();
            Fill(AssetUtility.LoadOrCreate<AgentTierCatalog>(SetupPaths.CheckpointCatalog), tiers);
            Debug.Log($"Registered {tiers.Length} checkpoints");
        }

        [MenuItem(SetupPaths.MenuRoot + "Models/Register Tiers From results/tiers.json")]
        public static void RegisterTiers()
        {
            var choices = JsonUtility.FromJson<TierChoices>("{\"items\":" + File.ReadAllText(TiersJson) + "}").items;
            AssetUtility.EnsureFolder(SetupPaths.ModelsFolder);
            var tiers = choices.Select(choice =>
            {
                var target = $"{SetupPaths.ModelsFolder}/{choice.name}.onnx";
                File.Copy($"{SetupPaths.CheckpointsFolder}/{choice.checkpoint}.onnx", target, true);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
                return new AgentTier { name = choice.name, model = AssetDatabase.LoadAssetAtPath<ModelAsset>(target), trainingSteps = choice.steps };
            }).ToArray();
            Fill(AssetUtility.LoadOrCreate<AgentTierCatalog>(SetupPaths.AgentTiers), tiers);
            Debug.Log($"Registered tiers: {string.Join(", ", tiers.Select(t => t.name))}");
        }

        private static void Fill(AgentTierCatalog catalog, AgentTier[] tiers)
        {
            var serialized = new SerializedObject(catalog);
            var array = serialized.FindProperty("tiers");
            array.arraySize = tiers.Length;
            for (var i = 0; i < tiers.Length; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("name").stringValue = tiers[i].name;
                element.FindPropertyRelative("model").objectReferenceValue = tiers[i].model;
                element.FindPropertyRelative("trainingSteps").intValue = tiers[i].trainingSteps;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }
}
