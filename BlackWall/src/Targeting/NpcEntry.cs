using System;

using UnityEngine;

namespace BlackWall.Targeting
{
    /// <summary>One NPC (an SLZ AIBrain) known to the registry.</summary>
    internal sealed class NpcEntry
    {
        /// <summary>The AIBrain Il2CppInterop wrapper (typed at runtime).</summary>
        public object Brain;
        public Component BrainComponent;
        public IntPtr Pointer;

        /// <summary>The brain's PuppetMaster wrapper, if the game exposes one.</summary>
        public object PuppetMaster;

        /// <summary>All ragdoll rigidbodies of this NPC.</summary>
        public Rigidbody[] Bodies = Array.Empty<Rigidbody>();

        /// <summary>A handful of bodies averaged for the aim point (cheap per-frame center).</summary>
        public Rigidbody[] Samples = Array.Empty<Rigidbody>();

        /// <summary>The object hidden by the "erase" fallback.</summary>
        public GameObject EraseRoot;

        public bool KilledByBlackWall;
        public float KillTime;

        /// <summary>A beam is on its way to this NPC; don't target it again.</summary>
        public bool PendingHit;

        public bool CachedAlive = true;
        public float NextAliveCheck;

        public bool IsDestroyed => BrainComponent == null || BrainComponent.WasCollected;
    }
}
