using System;

using BlackWall.Core;
using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Targeting
{
    internal struct TargetInfo
    {
        public NpcEntry Npc;

        /// <summary>Offset from the NPC's center to the exact point that was aimed at.</summary>
        public Vector3 LocalOffset;

        public float Distance;

        /// <summary>True when the exact aim ray hit the NPC (false = aim assist picked it).</summary>
        public bool Precise;

        public bool IsValid => Npc != null;
    }

    /// <summary>
    /// Hand-aim targeting. First a precise raycast along the aim (skipping the player's own colliders); if that doesn't
    /// land on an NPC, a cone-based aim assist picks the living NPC closest to the aim direction, optionally requiring
    /// line of sight. Only living, registered NPCs can ever be targets, so the attack can't fire at nothing.
    /// </summary>
    internal static class NpcTargeting
    {
        private const int DefaultRaycastLayers = -5; // ~(1 << IgnoreRaycast)
        private const int MaxPassThroughs = 6;

        // Below this distance the assist cone is widened so you don't have to aim at the exact pixel up close.
        private const float MinAssistRadius = 0.35f;

        public static TargetInfo Find(Vector3 origin, Vector3 direction, float now)
        {
            float maxRange = BlackWallSettings.MaxRange;
            Vector3 dir = V.Normalize(direction);

            // 1. Precise ray.
            if (CastSkippingPlayer(origin, dir, maxRange, null, out RaycastHit hit, out float hitDistance))
            {
                NpcEntry npc = NpcRegistry.FromRigidbody(hit.rigidbody) ?? NpcRegistry.FromRigidbody(SafeAttached(hit));

                if (npc != null && !npc.PendingHit && NpcRegistry.IsAlive(npc, now))
                {
                    Vector3 center = NpcRegistry.Center(npc);
                    return new TargetInfo
                    {
                        Npc = npc,
                        LocalOffset = V.Sub(hit.point, center),
                        Distance = hitDistance,
                        Precise = true,
                    };
                }
            }

            // 2. Aim assist.
            float assist = BlackWallSettings.AimAssistAngle;
            bool needSight = BlackWallSettings.RequireLineOfSight;

            NpcEntry best = null;
            float bestScore = float.MaxValue;
            float bestDistance = 0f;

            var entries = NpcRegistry.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                NpcEntry npc = entries[i];
                if (npc.PendingHit || npc.Samples.Length == 0)
                    continue;

                Vector3 center = NpcRegistry.Center(npc);
                Vector3 to = V.Sub(center, origin);
                float distance = V.Length(to);
                if (distance > maxRange || distance < 0.05f)
                    continue;

                float limit = MathF.Max(assist, MathF.Atan2(MinAssistRadius, distance) * (180f / MathF.PI));
                if (limit <= 0f)
                    continue;

                float angle = V.AngleDeg(dir, to);
                if (angle > limit)
                    continue;

                float score = angle / limit + 0.25f * distance / maxRange;
                if (score >= bestScore)
                    continue;

                if (!NpcRegistry.IsAlive(npc, now))
                    continue;

                if (needSight && !HasLineOfSight(origin, center, npc))
                    continue;

                best = npc;
                bestScore = score;
                bestDistance = distance;
            }

            return best == null
                ? default
                : new TargetInfo { Npc = best, LocalOffset = V.Zero, Distance = bestDistance, Precise = false };
        }

        private static Rigidbody SafeAttached(RaycastHit hit)
        {
            try
            {
                Collider c = hit.collider;
                return c != null ? c.attachedRigidbody : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Raycast that passes through the player's own body (and, if given, the target NPC's bodies).</summary>
        private static bool CastSkippingPlayer(Vector3 origin, Vector3 dir, float range, NpcEntry passThrough, out RaycastHit hit, out float totalDistance)
        {
            Vector3 start = origin;
            float travelled = 0f;

            for (int i = 0; i < MaxPassThroughs; i++)
            {
                float remaining = range - travelled;
                if (remaining <= 0.01f)
                    break;

                if (!Physics.Raycast(start, dir, out hit, remaining, DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    break;

                float d = hit.distance;
                Collider collider = hit.collider;
                bool skip = collider != null && PlayerRefs.IsPlayer(collider.transform);

                if (!skip && passThrough != null)
                    skip = NpcRegistry.Owns(passThrough, hit.rigidbody);

                if (!skip)
                {
                    totalDistance = travelled + d;
                    return true;
                }

                // Step just past this collider and keep going.
                float step = d + 0.02f;
                travelled += step;
                start = V.Add(start, dir, step);
            }

            hit = default;
            totalDistance = range;
            return false;
        }

        private static bool HasLineOfSight(Vector3 origin, Vector3 target, NpcEntry npc)
        {
            Vector3 to = V.Sub(target, origin);
            float distance = V.Length(to);
            Vector3 dir = V.Mul(to, 1f / MathF.Max(distance, 1e-4f));

            if (!CastSkippingPlayer(origin, dir, distance, npc, out _, out float blockedAt))
                return true;

            // Small props right in front of the NPC don't count.
            return blockedAt >= distance - 0.4f;
        }
    }
}
