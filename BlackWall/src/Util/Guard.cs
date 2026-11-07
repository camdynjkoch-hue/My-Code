using System;

namespace BlackWall.Util
{
    /// <summary>
    /// Runs one subsystem (an effect, the audio, the post-processing...) so that if it throws — e.g. a Unity/URP member
    /// changed in a game update — the failure is logged once and, after a few repeats, the subsystem is switched off.
    /// The core ability keeps working without it.
    /// </summary>
    internal sealed class Guard
    {
        private const int MaxConsecutiveFailures = 3;

        private readonly string _name;
        private int _failures;

        public Guard(string name)
        {
            _name = name;
        }

        public bool Disabled { get; private set; }

        public bool Run(Action action)
        {
            if (Disabled)
                return false;

            try
            {
                action();
                _failures = 0;
                return true;
            }
            catch (Exception e)
            {
                Log.ErrorOnce(_name, e);

                if (++_failures >= MaxConsecutiveFailures)
                {
                    Disabled = true;
                    Log.Warn($"BlackWall: '{_name}' disabled after repeated errors. Everything else keeps working.");
                }

                return false;
            }
        }

        public void Reset()
        {
            _failures = 0;
            Disabled = false;
        }
    }
}
