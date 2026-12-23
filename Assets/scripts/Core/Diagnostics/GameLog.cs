// @trace DR-31 SYS-14 (diagnostics)
namespace ZombieDoomsday.Core.Diagnostics
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Single logging entry point with tag classification. Tests can capture output
    /// by installing a sink; the default sink writes to the Unity console.
    /// </summary>
    public static class GameLog
    {
        public const string Session = "Session";
        public const string Clock = "Clock";
        public const string Input = "Input";
        public const string Event = "Event";
        public const string Config = "Config";
        public const string Cleanup = "Cleanup";
        public const string Pool = "Pool";

        private static Action<string, LogType, string> sink;

        public static void SetSink(Action<string, LogType, string> value)
        {
            sink = value;
        }

        public static void Info(string tag, string message)
        {
            Emit(tag, LogType.Log, message);
        }

        public static void Warning(string tag, string message)
        {
            Emit(tag, LogType.Warning, message);
        }

        public static void Error(string tag, string message)
        {
            Emit(tag, LogType.Error, message);
        }

        private static void Emit(string tag, LogType type, string message)
        {
            if (sink != null)
            {
                sink(tag, type, message);
                return;
            }

            var line = "[" + tag + "] " + message;
            switch (type)
            {
                case LogType.Warning:
                    Debug.LogWarning(line);
                    break;
                case LogType.Error:
                    Debug.LogError(line);
                    break;
                default:
                    Debug.Log(line);
                    break;
            }
        }
    }
}
