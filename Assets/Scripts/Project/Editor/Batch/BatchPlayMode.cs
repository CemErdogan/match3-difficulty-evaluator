using Project.Setup.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Project.Batch.Editor
{
    public static class BatchPlayMode
    {
        public static void RecordDemonstrations()
        {
            Play(SetupPaths.DemonstrationScene);
        }

        public static void Train()
        {
            Play(SetupPaths.TrainingScene);
        }

        public static void Validate()
        {
            Play(SetupPaths.ValidationScene);
        }

        public static void Evaluate()
        {
            Play(SetupPaths.EvaluationScene);
        }

        private static void Play(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
    }
}
