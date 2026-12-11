using MelonLoader;

namespace ImpactFrames
{
    /// <summary>Logging through the mod's MelonLoader logger. Debug lines only appear with Debug Logging on.</summary>
    internal static class ImpactLog
    {
        private static MelonLogger.Instance _logger;

        public static void Initialize(MelonLogger.Instance logger) => _logger = logger;

        public static void Msg(string message)
        {
            if (_logger != null)
                _logger.Msg(message);
            else
                MelonLogger.Msg($"[Impact Frames] {message}");
        }

        public static void Warning(string message)
        {
            if (_logger != null)
                _logger.Warning(message);
            else
                MelonLogger.Warning($"[Impact Frames] {message}");
        }

        public static void Error(string message)
        {
            if (_logger != null)
                _logger.Error(message);
            else
                MelonLogger.Error($"[Impact Frames] {message}");
        }

        public static void Debug(string message)
        {
            if (Settings.ImpactSettings.Category != null && Settings.ImpactSettings.DebugLogging)
                Msg("[debug] " + message);
        }
    }
}
