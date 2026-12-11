using System.Collections.Generic;

using Il2CppSLZ.Marrow.AI;

namespace ImpactFrames.Detection
{
    public enum ImpactKind
    {
        /// <summary>Bare-handed punch above the punch speed threshold.</summary>
        Punch,

        /// <summary>A single shot whose pellets hit NPCs in numbers above the shotgun threshold.</summary>
        Shotgun,

        /// <summary>Held weapon swung above the melee threshold.</summary>
        Melee,

        /// <summary>A single hit with very high damage (bullet, thrown object, anything you caused).</summary>
        HeavyHit,

        /// <summary>Your hit killed the NPC.</summary>
        KillingBlow,

        /// <summary>Triggered from BoneMenu.</summary>
        Test,
    }

    /// <summary>One detected impact that should play an impact frame sequence.</summary>
    public sealed class ImpactEvent
    {
        public ImpactKind Kind;

        /// <summary>Which sound set to use. Same as <see cref="Kind"/> except for killing blows, which use the sound of the hit that killed.</summary>
        public ImpactKind SoundKind;

        /// <summary>0 = just over the threshold, 1 = as hard as it gets. Drives how intense the sequence is.</summary>
        public float Power;

        /// <summary>NPCs to draw as silhouettes.</summary>
        public readonly List<AIBrain> Targets = new List<AIBrain>(4);

        /// <summary>Short human-readable reason, for the debug log.</summary>
        public string Detail;

        public override string ToString() => $"{Kind} (power {Power:0.00}){(string.IsNullOrEmpty(Detail) ? string.Empty : ": " + Detail)}";
    }
}
