using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using BlackWall.Core;
using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Targeting
{
    /// <summary>
    /// Defeats an NPC through the game's own systems, in order of preference:
    ///   1. PuppetMaster.Kill()          — the ragdoll goes limp and the AI registers its death (what weapons ultimately do)
    ///   2. the AI's health sub-behaviour  — hit points to zero / its death routine, if the NPC is still standing
    ///   3. "erase" fallback              — the NPC is despawned (optional, on by default), so a hit is never wasted
    /// Each step is checked by re-reading the NPC's death state, so later steps only run when earlier ones didn't work.
    /// </summary>
    internal static class NpcKiller
    {
        private const float SecondStageDelay = 0.6f;
        private const float EraseDelay = 1.4f;
        private const float FollowUpForceDelay = 0.12f;

        // Treat a freshly killed NPC as dead for this long even if its state still reads "alive" (death transitions take time).
        private const float DeathGracePeriod = 2.5f;

        private sealed class Pending
        {
            public NpcEntry Npc;
            public float SecondStageTime;
            public float EraseTime;
            public float ForceTime;
            public Vector3 Direction;
            public bool SecondStageDone;
            public bool ForceDone;
        }

        private static readonly List<Pending> _pending = new List<Pending>();

        /// <summary>Raised when the erase fallback hides an NPC (so the caller can play an effect at its position).</summary>
        public static event Action<Vector3> OnErased;

        public static void Clear() => _pending.Clear();

        public static void Kill(NpcEntry npc, Vector3 direction, float now)
        {
            npc.KilledByBlackWall = true;
            npc.KillTime = now;

            bool killed = Reflect.Invoke0(npc.PuppetMaster, "Kill");
            if (!killed)
                killed = TryHealthKill(npc);

            if (!killed)
                Log.WarnOnce("kill-api", "BlackWall: the game's kill API wasn't usable on this NPC; relying on the fallback.");

            ApplyForce(npc, direction, 1f);

            _pending.Add(new Pending
            {
                Npc = npc,
                Direction = direction,
                SecondStageTime = now + SecondStageDelay,
                EraseTime = now + EraseDelay,
                ForceTime = now + FollowUpForceDelay,
            });

            NpcRegistry.Invalidate(npc);
        }

        public static void Update(float now)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                Pending p = _pending[i];
                NpcEntry npc = p.Npc;

                if (npc.IsDestroyed)
                {
                    _pending.RemoveAt(i);
                    continue;
                }

                if (!p.ForceDone && now >= p.ForceTime)
                {
                    // Second, smaller push once the muscles have started to let go.
                    p.ForceDone = true;
                    ApplyForce(npc, p.Direction, 0.5f);
                }

                if (!p.SecondStageDone && now >= p.SecondStageTime)
                {
                    p.SecondStageDone = true;

                    if (ReadState(npc) == State.Alive)
                    {
                        Log.WarnOnce("kill-stage2", "BlackWall: NPC survived PuppetMaster.Kill(); using its health component.");
                        TryHealthKill(npc);
                    }
                }

                if (now >= p.EraseTime)
                {
                    _pending.RemoveAt(i);

                    State state = ReadState(npc);
                    if (state == State.Alive || (state == State.Unknown && !p.SecondStageDone))
                    {
                        if (BlackWallSettings.EraseIfKillFails)
                            Erase(npc);
                        else
                            Log.WarnOnce("kill-failed", "BlackWall: an NPC survived and 'Erase If Kill Fails' is off.");
                    }
                }
            }
        }

        private enum State { Unknown, Alive, Dead }

        /// <summary>The NPC's death state as reported by the game, without any BlackWall assumptions.</summary>
        private static State ReadState(NpcEntry npc)
        {
            if (npc.IsDestroyed)
                return State.Dead;

            bool readable = false;

            if (Reflect.TryGetBool(npc.Brain, "isDead", out bool brainDead))
            {
                readable = true;
                if (brainDead)
                    return State.Dead;
            }

            object pm = npc.PuppetMaster;
            if (pm != null)
            {
                if (Reflect.TryGetBool(pm, "isDead", out bool pmDead))
                {
                    readable = true;
                    if (pmDead)
                        return State.Dead;
                }

                if (Reflect.TryGetBool(pm, "isAlive", out bool pmAlive))
                {
                    readable = true;
                    if (!pmAlive)
                        return State.Dead;
                }

                if (Reflect.TryGetBool(pm, "isKilling", out bool killing) && killing)
                    return State.Dead;

                if (Reflect.TryGetBool(pm, "state", out bool stateDead, "Dead"))
                {
                    readable = true;
                    if (stateDead)
                        return State.Dead;
                }
            }

            return readable ? State.Alive : State.Unknown;
        }

        /// <summary>Is this NPC a valid (living) target?</summary>
        public static bool ReadAlive(NpcEntry npc, float now)
        {
            if (npc.IsDestroyed)
                return false;

            try
            {
                if (!npc.BrainComponent.gameObject.activeInHierarchy)
                    return false;
            }
            catch
            {
                return false;
            }

            State state = ReadState(npc);

            if (npc.KilledByBlackWall)
            {
                if (now - npc.KillTime < DeathGracePeriod)
                    return false;

                if (state == State.Unknown)
                    return false;

                if (state == State.Alive)
                {
                    // Resurrected or respawned from the pool: a valid target again.
                    npc.KilledByBlackWall = false;
                    return true;
                }
            }

            return state != State.Dead;
        }

        /// <summary>Health sub-behaviour route: zero the hit points, then call whichever death routine exists.</summary>
        private static bool TryHealthKill(NpcEntry npc)
        {
            object behaviour = Reflect.Get(npc.Brain, "behaviour");
            object health = Reflect.Get(behaviour, "health");
            if (health == null)
                return false;

            bool any = false;

            foreach (string hp in new[] { "cur_hp", "curHp", "currentHealth", "health" })
            {
                if (Reflect.Set(health, hp, 0))
                {
                    any = true;
                    break;
                }
            }

            foreach (string method in new[] { "Dying", "Death", "Kill", "Die" })
            {
                if (Reflect.Invoke0(health, method))
                    return true;
            }

            return TryTakeDamage(health) || any;
        }

        /// <summary>Calls a TakeDamage-style method with an overwhelming amount; other arguments get neutral defaults.</summary>
        private static bool TryTakeDamage(object health)
        {
            MethodInfo method;
            try
            {
                method = health.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
                    .Where(m => m.Name.StartsWith("TakeDamage", StringComparison.Ordinal) && !m.IsGenericMethodDefinition)
                    .OrderBy(m => m.GetParameters().Length)
                    .FirstOrDefault();
            }
            catch
            {
                return false;
            }

            if (method == null)
                return false;

            ParameterInfo[] parameters = method.GetParameters();
            var args = new object[parameters.Length];
            bool damagePlaced = false;

            for (int i = 0; i < parameters.Length; i++)
            {
                Type t = parameters[i].ParameterType;

                if (t == typeof(float))
                {
                    args[i] = damagePlaced ? 0f : 100000f;
                    damagePlaced = true;
                }
                else if (t == typeof(int))
                {
                    args[i] = damagePlaced ? 0 : 100000;
                    damagePlaced = true;
                }
                else if (t.IsValueType)
                {
                    args[i] = Activator.CreateInstance(t);
                }
                else
                {
                    args[i] = null;
                }
            }

            if (!damagePlaced)
                return false;

            try
            {
                method.Invoke(health, args);
                return true;
            }
            catch (Exception e)
            {
                Log.WarnOnce("take-damage", $"BlackWall: {health.GetType().Name}.{method.Name} threw: {e.InnerException?.Message ?? e.Message}");
                return false;
            }
        }

        private static void Erase(NpcEntry npc)
        {
            Vector3 position = NpcRegistry.Center(npc);

            try
            {
                if (npc.EraseRoot != null)
                    npc.EraseRoot.SetActive(false);

                if (!npc.IsDestroyed)
                    npc.BrainComponent.gameObject.SetActive(false);

                Log.Msg("BlackWall: NPC erased (fallback).");
                OnErased?.Invoke(position);
            }
            catch (Exception e)
            {
                Log.ErrorOnce("erase", e);
            }
        }

        private static void ApplyForce(NpcEntry npc, Vector3 direction, float scale)
        {
            float force = BlackWallSettings.ImpactForce * scale;
            if (force <= 0f)
                return;

            Vector3 push = V.Add(V.Mul(V.Normalize(direction), force), V.Up, force * 0.3f);
            Rng rng = Rng.Shared;

            foreach (var rb in npc.Bodies)
            {
                if (rb == null || rb.WasCollected)
                    continue;

                try
                {
                    if (rb.isKinematic)
                        continue;

                    float jitter = rng.Range(0.8f, 1.2f);
                    rb.AddForce(V.Mul(push, jitter), ForceMode.VelocityChange);
                }
                catch
                {
                    // Body destroyed between frames.
                }
            }
        }
    }
}
