using System;
using System.Collections.Generic;
using System.Reflection;

using Il2CppSLZ.Marrow.AI;
using Il2CppSLZ.Marrow.PuppetMasta;

using UnityEngine;

namespace ImpactFrames.Detection
{
    /// <summary>
    /// Answers "is this collider part of an NPC, which one, and how healthy is it?" with caching, so the
    /// combat hooks stay cheap even though they run for every bullet and collision in the level.
    /// </summary>
    public static class NpcResolver
    {
        private const int MaxCacheEntries = 4096;

        private static readonly Dictionary<IntPtr, AIBrain> _colliderToBrain = new Dictionary<IntPtr, AIBrain>(256);
        /// <summary>Brain → real time of death (from BoneLib's AIBrain.OnDeath hook).</summary>
        private static readonly Dictionary<IntPtr, float> _deadBrains = new Dictionary<IntPtr, float>();

        /// <summary>
        /// Hits on an NPC that died less than this long ago still count. A shotgun blast often kills with its
        /// first pellets, and the rest of the same blast must still be counted.
        /// </summary>
        public const float DeathGrace = 0.25f;

        // Max-health lookup through reflection. The interop property names of SubBehaviourHealth's health fields
        // are not part of any public API, so a few likely names are probed once; if none exist, relative damage
        // is simply unavailable and the raw damage threshold is used instead.
        private static readonly string[] MaxHealthNames =
        {
            "maxHitPoints", "max_hp", "maxHp", "maxHealth", "max_Health", "_maxHealth", "MaxHealth", "totalHealth", "startHealth", "baseHealth",
        };

        private static bool _probedHealth;
        private static PropertyInfo _maxHealthProperty;

        public static void Clear()
        {
            _colliderToBrain.Clear();
            _deadBrains.Clear();
        }

        public static AIBrain FromCollider(Collider collider)
        {
            if (collider == null)
                return null;

            IntPtr key = collider.Pointer;

            if (_colliderToBrain.TryGetValue(key, out var cached))
            {
                // A cached "not an NPC" answer, or a still-alive brain.
                if (cached is null || (!cached.WasCollected && cached))
                    return cached;

                _colliderToBrain.Remove(key);
            }

            AIBrain brain = null;

            try
            {
                brain = collider.GetComponentInParent<AIBrain>();
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"GetComponentInParent<AIBrain> failed: {e.Message}");
            }

            if (_colliderToBrain.Count >= MaxCacheEntries)
                _colliderToBrain.Clear();

            _colliderToBrain[key] = brain;
            return brain;
        }

        public static AIBrain FromHealth(SubBehaviourHealth health)
        {
            if (health == null)
                return null;

            try
            {
                var behaviour = health.behaviour;
                if (behaviour == null)
                    return null;

                return behaviour.GetComponentInParent<AIBrain>();
            }
            catch
            {
                return null;
            }
        }

        public static void MarkDead(AIBrain brain)
        {
            if (brain != null)
                _deadBrains[brain.Pointer] = Time.unscaledTime;
        }

        public static void MarkAlive(AIBrain brain)
        {
            if (brain != null)
                _deadBrains.Remove(brain.Pointer);
        }

        /// <summary>True if the NPC is dead and died longer ago than <see cref="DeathGrace"/>.</summary>
        public static bool IsLongDead(AIBrain brain)
        {
            if (brain == null)
                return false;

            bool? puppetDead = ReadPuppetDead(brain);

            if (_deadBrains.TryGetValue(brain.Pointer, out float diedAt))
            {
                // Pooled NPCs can be respawned without a resurrection event; trust the live puppet state.
                if (puppetDead == false)
                {
                    _deadBrains.Remove(brain.Pointer);
                    return false;
                }

                return Time.unscaledTime - diedAt > DeathGrace;
            }

            return puppetDead == true;
        }

        public static bool IsDead(AIBrain brain)
        {
            if (brain == null)
                return false;

            bool? puppetDead = ReadPuppetDead(brain);
            if (puppetDead.HasValue)
                return puppetDead.Value;

            return _deadBrains.ContainsKey(brain.Pointer);
        }

        private static bool? ReadPuppetDead(AIBrain brain)
        {
            try
            {
                var puppet = brain.behaviour?.health?.behaviour?.puppetMaster;
                if (puppet == null)
                    return null;

                return puppet.isDead;
            }
            catch
            {
                return null;
            }
        }

        public static SubBehaviourHealth GetHealth(AIBrain brain)
        {
            try
            {
                return brain?.behaviour?.health;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Returns the NPC's max health, or 0 if it cannot be determined.</summary>
        public static float GetMaxHealth(SubBehaviourHealth health)
        {
            if (health == null)
                return 0f;

            if (!_probedHealth)
                ProbeHealthProperty(health);

            if (_maxHealthProperty == null)
                return 0f;

            try
            {
                object value = _maxHealthProperty.GetValue(health);
                float max = Convert.ToSingle(value);
                return max > 0f && !float.IsInfinity(max) ? max : 0f;
            }
            catch
            {
                return 0f;
            }
        }

        private static void ProbeHealthProperty(SubBehaviourHealth health)
        {
            _probedHealth = true;

            Type type = health.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (string name in MaxHealthNames)
            {
                var property = type.GetProperty(name, flags);
                if (property == null || !property.CanRead)
                    continue;

                var t = property.PropertyType;
                if (t != typeof(float) && t != typeof(int) && t != typeof(double))
                    continue;

                _maxHealthProperty = property;
                ImpactLog.Msg($"NPC max health is read from SubBehaviourHealth.{name}; damage thresholds are relative to it.");
                return;
            }

            ImpactLog.Msg("NPC max health is not readable on this game version; powerful single hits use the raw damage threshold (and kills).");

            if (Settings.ImpactSettings.DebugLogging)
            {
                var names = new List<string>();
                foreach (var p in type.GetProperties(flags))
                {
                    if (p.PropertyType == typeof(float) || p.PropertyType == typeof(int))
                        names.Add(p.Name);
                }

                ImpactLog.Debug($"SubBehaviourHealth numeric properties: {string.Join(", ", names)}");
            }
        }
    }
}
