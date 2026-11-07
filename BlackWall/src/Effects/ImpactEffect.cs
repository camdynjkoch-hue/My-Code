using System;

using BlackWall.Targeting;
using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// The BlackWall hit: two expanding shock rings, radial lightning bursting out of the target, arcs crawling across
    /// the target's ragdoll between its own body parts, black "wall" slabs flashing in behind it, a column of corrupted
    /// glitch bars, a spark burst and a hard red light flash.
    /// </summary>
    internal sealed class ImpactEffect
    {
        private const int RingPoints = 32;
        private const int BoltPoints = 9;

        private const float RingTime = 0.5f;
        private const float BurstTime = 0.45f;
        private const float BodyArcTime = 1.6f;
        private const float WallTime = 0.3f;
        private const float GlitchTime = 0.8f;
        private const float LightTime = 0.6f;

        private FxLine _ringA;
        private FxLine _ringB;
        private FxLine[] _bursts = Array.Empty<FxLine>();
        private FxLine[] _bodyArcs = Array.Empty<FxLine>();
        private FxLine[] _walls = Array.Empty<FxLine>();
        private Light _light;
        private int _generation = -1;
        private int _quality = -1;

        private bool _active;
        private float _time;
        private float _nextRefresh;
        private float _glitchDebt;
        private Vector3 _center;
        private Vector3 _direction;
        private NpcEntry _target;
        private readonly Vector3[] _wallOffsets = new Vector3[4];

        public bool Busy => _active;

        public void Build(int quality)
        {
            if (_generation == FxRoot.Generation && _quality == quality)
                return;

            _generation = FxRoot.Generation;
            _quality = quality;

            _ringA = new FxLine("Impact Ring", FxMat.Core, RingPoints);
            _ringB = new FxLine("Impact Ring", FxMat.Glow, RingPoints);
            _ringA.SetLoop(true);
            _ringB.SetLoop(true);

            _bursts = Create(quality == 0 ? 4 : quality == 1 ? 6 : 9, "Impact Burst", FxMat.Core);
            _bodyArcs = Create(quality == 0 ? 2 : quality == 1 ? 4 : 6, "Impact Body Arc", FxMat.Core);
            _walls = Create(quality == 0 ? 2 : 3, "Impact Wall", FxMat.Void);

            _light = FxRoot.CreateLight("Impact Light", 6f);
        }

        private static FxLine[] Create(int count, string name, FxMat mat)
        {
            var lines = new FxLine[count];
            for (int i = 0; i < count; i++)
                lines[i] = new FxLine(name, mat, BoltPoints);
            return lines;
        }

        public void Play(Vector3 center, Vector3 direction, NpcEntry target, Vector3 viewRight, SparkSystem sparks, GlitchSystem glitch, Rng rng)
        {
            _active = true;
            _time = 0f;
            _nextRefresh = 0f;
            _glitchDebt = 0f;
            _center = center;
            _direction = V.Normalize(direction);
            _target = target;

            V.Basis(_direction, out Vector3 u, out _);
            for (int i = 0; i < _wallOffsets.Length; i++)
                _wallOffsets[i] = V.Add(V.Mul(_direction, rng.Range(0.25f, 0.6f)), V.Mul(viewRight, rng.Range(-0.6f, 0.6f)));

            int sparkCount = _quality == 0 ? 18 : _quality == 1 ? 32 : 48;
            sparks.Emit(center, V.Mul(_direction, -1f), 180f, 1.5f, 5.5f, 0.2f, 0.6f, 0.006f, sparkCount, rng);
            sparks.Emit(center, _direction, 35f, 3f, 8f, 0.15f, 0.4f, 0.007f, sparkCount / 2, rng);

            // Initial burst of glitch bars.
            for (int i = 0; i < 6; i++)
                SpawnGlitch(viewRight, glitch, rng, 1.6f);
        }

        /// <summary>Glitch-and-sparks only variant used when an NPC is erased by the fallback.</summary>
        public void PlayErase(Vector3 center, Vector3 viewRight, SparkSystem sparks, GlitchSystem glitch, Rng rng)
        {
            Play(center, V.Up, null, viewRight, sparks, glitch, rng);
        }

        public void Update(float dt, Vector3 viewRight, Rng rng, GlitchSystem glitch)
        {
            if (!_active)
                return;

            _time += dt;

            // Follow the falling body for the crawling arcs.
            if (_target != null && !_target.IsDestroyed && _target.Samples.Length > 0)
                _center = NpcRegistry.Center(_target);

            bool refresh = _time >= _nextRefresh;
            if (refresh)
                _nextRefresh = _time + rng.Range(0.03f, 0.05f);

            UpdateRings(rng);
            UpdateBursts(refresh, rng);
            UpdateBodyArcs(refresh, rng);
            UpdateWalls(viewRight, rng);

            // Corrupted glitch column.
            if (_time < GlitchTime)
            {
                _glitchDebt += (_quality == 0 ? 15f : 30f) * (1f - _time / GlitchTime) * dt;
                while (_glitchDebt >= 1f)
                {
                    _glitchDebt -= 1f;
                    SpawnGlitch(viewRight, glitch, rng, 1f);
                }
            }

            // Light flash.
            float lt = _time / LightTime;
            if (lt < 1f)
            {
                _light.transform.position = _center;
                _light.intensity = 10f * (1f - lt) * (1f - lt) * rng.Range(0.7f, 1f);
                _light.range = 6f;
                if (!_light.enabled)
                    _light.enabled = true;
            }
            else if (_light.enabled)
            {
                _light.enabled = false;
            }

            if (_time >= BodyArcTime && _time >= GlitchTime && lt >= 1f)
                Stop();
        }

        private void UpdateRings(Rng rng)
        {
            float t = _time / RingTime;
            if (t >= 1f)
            {
                _ringA.SetVisible(false);
                _ringB.SetVisible(false);
                return;
            }

            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            float fade = 1f - t;

            Lightning.Ring(_ringA.Points, RingPoints, _center, _direction, 0.1f + 1.5f * ease, 0.08f, _time * 3f, rng);
            _ringA.Commit(RingPoints);
            _ringA.SetWidth(0.05f * fade);
            _ringA.SetAlpha(fade);
            _ringA.SetVisible(true);

            Lightning.Ring(_ringB.Points, RingPoints, _center, V.Up, 0.1f + 2.2f * ease, 0.04f, -_time * 2f, rng);
            _ringB.Commit(RingPoints);
            _ringB.SetWidth(0.12f * fade);
            _ringB.SetAlpha(0.8f * fade);
            _ringB.SetVisible(true);
        }

        private void UpdateBursts(bool refresh, Rng rng)
        {
            float t = _time / BurstTime;
            for (int i = 0; i < _bursts.Length; i++)
            {
                FxLine line = _bursts[i];
                if (t >= 1f)
                {
                    line.SetVisible(false);
                    continue;
                }

                if (refresh)
                {
                    Vector3 dir = rng.Chance(0.4f) ? rng.InCone(_direction, 70f) : rng.OnUnitSphere();
                    float length = rng.Range(0.4f, 1.4f) * (0.5f + t);
                    Lightning.Bolt(line.Points, BoltPoints, _center, V.Add(_center, dir, length), 0.3f, rng);
                    line.Commit(BoltPoints);
                    line.SetVisible(rng.Chance(0.85f));
                }

                float fade = 1f - t;
                line.SetWidth(0.02f * fade, 0.002f);
                line.SetAlpha(fade);
            }
        }

        private void UpdateBodyArcs(bool refresh, Rng rng)
        {
            float t = _time / BodyArcTime;
            Rigidbody[] bodies = _target != null && !_target.IsDestroyed ? _target.Bodies : Array.Empty<Rigidbody>();

            for (int i = 0; i < _bodyArcs.Length; i++)
            {
                FxLine line = _bodyArcs[i];
                if (t >= 1f || bodies.Length < 2)
                {
                    line.SetVisible(false);
                    continue;
                }

                if (refresh)
                {
                    Rigidbody a = bodies[rng.Range(0, bodies.Length)];
                    Rigidbody b = bodies[rng.Range(0, bodies.Length)];
                    if (a == null || b == null || a.WasCollected || b.WasCollected)
                    {
                        line.SetVisible(false);
                        continue;
                    }

                    Lightning.Bolt(line.Points, BoltPoints, a.position, b.position, 0.3f, rng);
                    line.Commit(BoltPoints);
                    // Arcs thin out over time, flickering more and more.
                    line.SetVisible(rng.Chance(0.95f - 0.6f * t));
                }

                line.SetWidth(0.012f * (1f - t * 0.7f), 0.004f);
                line.SetAlpha(1f - t * 0.5f);
            }
        }

        private void UpdateWalls(Vector3 viewRight, Rng rng)
        {
            float t = _time / WallTime;
            for (int i = 0; i < _walls.Length; i++)
            {
                FxLine wall = _walls[i];
                if (t >= 1f || rng.Chance(0.3f))
                {
                    wall.SetVisible(false);
                    continue;
                }

                // A tall black slab standing behind the target — the Wall closing in.
                Vector3 basePoint = V.Add(_center, _wallOffsets[i % _wallOffsets.Length]);
                float height = rng.Range(1.6f, 2.4f);
                Vector3 bottom = V.Add(basePoint, V.Up, -height * 0.5f);
                Vector3 top = V.Add(basePoint, V.Up, height * 0.5f);
                Vector3 skip = V.Mul(viewRight, rng.NextSigned() * 0.05f);

                wall.Points[0] = V.Add(bottom, skip);
                wall.Points[1] = V.Add(top, skip);
                wall.Commit(2);
                wall.SetWidth(rng.Range(0.12f, 0.35f) * (1f - t * 0.5f));
                wall.SetAlpha(0.85f * (1f - t));
                wall.SetVisible(true);
            }
        }

        private void SpawnGlitch(Vector3 viewRight, GlitchSystem glitch, Rng rng, float scale)
        {
            Vector3 p = V.Add(_center, V.Make(rng.NextSigned() * 0.35f, rng.Range(-0.9f, 0.9f), rng.NextSigned() * 0.35f));
            GlitchSystem.Kind kind = rng.Chance(0.5f) ? GlitchSystem.Kind.Dark : rng.Chance(0.65f) ? GlitchSystem.Kind.Red : GlitchSystem.Kind.Hot;
            glitch.Spawn(kind, p, viewRight, rng.Range(0.12f, 0.5f) * scale, rng.Range(0.01f, 0.05f) * scale, rng.Range(0.04f, 0.14f), 0.05f * scale);
        }

        public void Stop()
        {
            _active = false;
            _target = null;
            HideAll();
        }

        public void HideAll()
        {
            if (_generation != FxRoot.Generation)
                return;

            _ringA?.SetVisible(false);
            _ringB?.SetVisible(false);
            foreach (var l in _bursts) l.SetVisible(false);
            foreach (var l in _bodyArcs) l.SetVisible(false);
            foreach (var l in _walls) l.SetVisible(false);
            if (_light != null && _light.enabled)
                _light.enabled = false;
        }
    }
}
