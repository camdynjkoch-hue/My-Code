using System;
using System.Collections.Generic;

using BoneLib;

using ImpactFrames.Audio;
using ImpactFrames.Detection;
using ImpactFrames.Settings;

using UnityEngine;

namespace ImpactFrames.Effects
{
    /// <summary>
    /// Plays impact frame sequences. Requests made during physics/gameplay are started in LateUpdate of the
    /// same frame, so the sound and the first frame land on exactly the same rendered frame.
    ///
    /// A sequence is:
    ///   frame 0 (held longer, the "hit" beat): black screen, white silhouettes
    ///   frame 1: white screen, black silhouettes
    ///   ... alternating, more frames for harder hits ...
    ///   afterglow: the high-contrast black-and-white grade fades back to color
    ///
    /// All timing uses unscaled real time, so slow-motion mods do not stretch the flashes.
    /// </summary>
    public sealed class ImpactFrameDirector
    {
        private const int MaxFrames = 16;
        private const float FirstFrameHold = 1.6f;

        private static readonly Color Black = new Color(0f, 0f, 0f, 1f);
        private static readonly Color White = new Color(1f, 1f, 1f, 1f);

        private readonly ScreenShell _shell = new ScreenShell();
        private readonly SilhouetteSwapper _silhouettes = new SilhouetteSwapper();
        private readonly MonochromeGrade _grade = new MonochromeGrade();
        private readonly List<Component> _roots = new List<Component>(8);
        private readonly float[] _frameEnds = new float[MaxFrames];

        private bool _shellBroken;
        private bool _silhouettesBroken;
        private bool _gradeBroken;

        private ImpactEvent _pending;
        private bool _pendingForced;

        private bool _playing;
        private bool _framesDone;
        private int _frameCount;
        private int _currentFrame;
        private float _framesEnd;
        private float _afterglowDuration;
        private float _nextAllowed;
        private float _opacity;
        private bool _useSilhouettes;
        private bool _useGrade;
        private Camera _camera;

        public bool IsPlaying => _playing;

        /// <summary>
        /// Asks for a sequence. Returns false if it is rejected by the cooldown, or a stronger request is already
        /// queued for this frame. Safe to call from Harmony patches.
        /// </summary>
        public bool Request(ImpactEvent evt)
        {
            if (evt == null || !ImpactSettings.Enabled)
                return false;

            float now = Time.unscaledTime;

            if (now < _nextAllowed)
                return false;

            if (_pending != null && _pending.Power >= evt.Power)
                return false;

            _pending = evt;
            _pendingForced = false;
            return true;
        }

        /// <summary>BoneMenu test button: full-power sequence on you (and nothing else), ignoring the cooldown.</summary>
        public void TriggerTest()
        {
            _pending = new ImpactEvent { Kind = ImpactKind.Test, SoundKind = ImpactKind.Test, Power = 1f, Detail = "BoneMenu test" };
            _pendingForced = true;
        }

        public void LateUpdate()
        {
            float now = Time.unscaledTime;

            if (_pending != null)
            {
                var evt = _pending;
                _pending = null;

                if (ImpactSettings.Enabled || _pendingForced)
                    Begin(evt, now);
            }

            if (_playing)
                Advance(now);
        }

        /// <summary>Stops everything immediately and restores all materials and camera settings.</summary>
        public void Cancel()
        {
            _pending = null;
            _playing = false;

            SafeRun(() => _silhouettes.Restore(), ref _silhouettesBroken, "silhouettes");
            SafeRun(() => _shell.Hide(), ref _shellBroken, "screen");
            SafeRun(() => _grade.Hide(), ref _gradeBroken, "black-and-white grade");
        }

        public void Shutdown()
        {
            Cancel();
            SafeRun(() => _shell.Destroy(), ref _shellBroken, "screen");
            SafeRun(() => _grade.Destroy(), ref _gradeBroken, "black-and-white grade");
        }

        // ------------------------------------------------------------------ sequence

        private void Begin(ImpactEvent evt, float now)
        {
            if (_playing)
                Cancel();

            float power = Clamp01(evt.Power);
            bool scale = ImpactSettings.ScaleWithPower;

            int frames = ImpactSettings.FrameCount + (scale ? (int)MathF.Round(power * 3f) : 0);
            _frameCount = Math.Min(frames, MaxFrames);

            float hold = ImpactSettings.FrameDuration * (scale ? Lerp(0.9f, 1.3f, power) : 1f);
            float t = now;
            for (int i = 0; i < _frameCount; i++)
            {
                t += i == 0 ? hold * FirstFrameHold : hold;
                _frameEnds[i] = t;
            }

            _framesEnd = t;
            _afterglowDuration = ImpactSettings.AfterglowDuration * (scale ? Lerp(0.6f, 1.5f, power) : 1f);
            _nextAllowed = _framesEnd + ImpactSettings.Cooldown;
            _opacity = ImpactSettings.FlashIntensity;
            _useSilhouettes = ImpactSettings.Silhouettes && !_silhouettesBroken;
            _useGrade = ImpactSettings.HighContrast && !_gradeBroken;
            _currentFrame = -1;
            _framesDone = false;
            _playing = true;

            _camera = FindCamera(out var cameraTransform);

            if (!_shellBroken)
            {
                float near = 0.05f;
                try
                {
                    if (_camera != null)
                        near = ReadNearClip(_camera);
                }
                catch
                {
                    // keep default
                }

                bool ok = false;
                SafeRun(() => ok = _shell.Ensure(cameraTransform, near), ref _shellBroken, "screen");

                if (!ok && ImpactSettings.DebugLogging)
                    ImpactLog.Debug("Screen fill unavailable for this sequence (no camera or shader).");
            }

            if (_useSilhouettes)
            {
                _roots.Clear();
                foreach (var brain in evt.Targets)
                {
                    if (brain != null && !brain.WasCollected && brain)
                        _roots.Add(brain);
                }

                if (ImpactSettings.PlayerSilhouette && PlayerTracker.HasRig)
                {
                    try
                    {
                        var avatar = PlayerTracker.Rig.avatar;
                        if (avatar != null)
                            _roots.Add(avatar);
                    }
                    catch
                    {
                        // No avatar silhouette this time.
                    }
                }

                SafeRun(() => _silhouettes.Begin(_roots), ref _silhouettesBroken, "silhouettes");
            }

            ImpactAudio.Play(evt.SoundKind, power);

            if (ImpactSettings.DebugLogging)
                ImpactLog.Debug($"Impact frames: {evt} - {_frameCount} frames, {(_framesEnd - now) * 1000f:0} ms, afterglow {_afterglowDuration:0.00}s");

            Advance(now);
        }

        private void Advance(float now)
        {
            if (!_framesDone)
            {
                if (now < _framesEnd)
                {
                    int frame = 0;
                    while (frame < _frameCount - 1 && now >= _frameEnds[frame])
                        frame++;

                    if (frame != _currentFrame)
                    {
                        _currentFrame = frame;
                        ShowFrame(frame);
                    }

                    return;
                }

                // Frames finished: put the world back, then fade the grade.
                _framesDone = true;
                SafeRun(() => _shell.Hide(), ref _shellBroken, "screen");
                SafeRun(() => _silhouettes.Restore(), ref _silhouettesBroken, "silhouettes");
            }

            if (_useGrade && _afterglowDuration > 0f)
            {
                float progress = (now - _framesEnd) / _afterglowDuration;
                if (progress < 1f)
                {
                    float weight = 1f - progress;
                    weight *= weight; // ease out
                    ApplyGrade(weight);
                    return;
                }
            }

            SafeRun(() => _grade.Hide(), ref _gradeBroken, "black-and-white grade");
            _playing = false;
        }

        private void ShowFrame(int index)
        {
            bool dark = index % 2 == 0;
            var screen = dark ? Black : White;
            var figure = dark ? White : Black;

            if (!_shellBroken)
                SafeRun(() => _shell.Show(screen, _opacity), ref _shellBroken, "screen");

            if (_useSilhouettes && !_silhouettesBroken)
                SafeRun(() => _silhouettes.SetColor(figure), ref _silhouettesBroken, "silhouettes");

            if (_useGrade)
                ApplyGrade(1f);
        }

        private void ApplyGrade(float weight)
        {
            if (_gradeBroken)
                return;

            SafeRun(() => _grade.Apply(weight, ImpactSettings.ContrastAmount, _camera), ref _gradeBroken, "black-and-white grade");
        }

        // ------------------------------------------------------------------ helpers

        private static float ReadNearClip(Camera camera) => camera.nearClipPlane;

        private static Camera FindCamera(out Transform transform)
        {
            transform = null;
            Camera camera = null;

            try
            {
                camera = Camera.main;
            }
            catch
            {
                // fall through
            }

            if (camera == null && PlayerTracker.HasRig)
            {
                try
                {
                    camera = PlayerTracker.Rig.GetComponentInChildren<Camera>(false);
                }
                catch
                {
                    // fall through
                }
            }

            if (camera != null)
            {
                transform = camera.transform;
                return camera;
            }

            try
            {
                transform = Player.Head;
            }
            catch
            {
                transform = null;
            }

            return null;
        }

        /// <summary>
        /// Runs an effect step. Missing game APIs (MissingMethodException etc.) permanently disable just that
        /// part of the effect; anything else is logged and retried next time.
        /// </summary>
        private static void SafeRun(Action action, ref bool broken, string what)
        {
            if (broken)
                return;

            try
            {
                action();
            }
            catch (Exception e) when (e is MissingMethodException || e is MissingFieldException || e is TypeLoadException || e is EntryPointNotFoundException)
            {
                broken = true;
                ImpactLog.Error($"The {what} effect is not supported by this game version and has been turned off: {e.Message}");
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"The {what} effect failed: {e.Message}");
                ImpactLog.Debug(e.ToString());
            }
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Clamp01(float v) => float.IsNaN(v) ? 0f : (v < 0f ? 0f : (v > 1f ? 1f : v));
    }
}
