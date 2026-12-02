using System;
using System.Globalization;
using UnityEngine;

namespace Agents.Training.Runtime
{
    public static class BatchRun
    {
        public const int SuccessCode = 0;
        public const int FailureCode = 1;

        public static bool IsActive => Application.isBatchMode;

        public static bool HasArgument(string name)
        {
            return ValueOf(name) != null;
        }

        public static string Argument(string name, string fallback)
        {
            return ValueOf(name) ?? fallback;
        }

        public static int Argument(string name, int fallback)
        {
            return int.Parse(Argument(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
        }

        public static void WatchForExceptions()
        {
            if (IsActive)
            {
                Application.logMessageReceived += FailOnException;
            }
        }

        public static void StopWatchingForExceptions()
        {
            Application.logMessageReceived -= FailOnException;
        }

        public static void Succeed(string message)
        {
            Debug.Log(message);
            Exit(SuccessCode);
        }

        public static void Fail(string message)
        {
            Debug.LogError(message);
            Exit(FailureCode);
        }

        private static string ValueOf(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private static void FailOnException(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception)
            {
                Exit(FailureCode);
            }
        }

        private static void Exit(int code)
        {
            if (!IsActive)
            {
                return;
            }

            StopWatchingForExceptions();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
