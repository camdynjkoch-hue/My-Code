using System;
using System.Collections.Generic;

using MelonLoader;

namespace BlackWall.Util
{
    internal static class Log
    {
        private static readonly HashSet<string> _reported = new HashSet<string>();

        public static void Msg(string message) => MelonLogger.Msg(message);

        public static void Warn(string message) => MelonLogger.Warning(message);

        public static void Error(string message) => MelonLogger.Error(message);

        /// <summary>Logs a failure once per <paramref name="key"/> so a broken effect can't spam the console every frame.</summary>
        public static void ErrorOnce(string key, Exception e)
        {
            if (_reported.Add(key))
                MelonLogger.Error($"[{key}] {e}");
        }

        public static void WarnOnce(string key, string message)
        {
            if (_reported.Add(key))
                MelonLogger.Warning(message);
        }

        /// <summary>Runs <paramref name="action"/>; on failure logs once and returns false.</summary>
        public static bool Safe(string key, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception e)
            {
                ErrorOnce(key, e);
                return false;
            }
        }
    }
}
