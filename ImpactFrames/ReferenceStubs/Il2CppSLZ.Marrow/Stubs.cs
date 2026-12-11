using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using UnityEngine;

[assembly: AssemblyVersion("0.0.0.0")]
[assembly: ReferenceAssembly]

// Every member below appears with this exact signature in the member references of the released
// LabFusion.dll and/or BoneLib.dll (both compiled against the real generated Il2CppSLZ.Marrow.dll).

namespace Il2CppSLZ.Marrow
{
    public class ImpactProperties : MonoBehaviour
    {
        public ImpactProperties(IntPtr pointer) : base(pointer) { }

        // Patched by name; LabFusion patches the same method (ImpactPropertiesPatches).
        public void ReceiveAttack(Combat.Attack attack) => throw null;
    }

    public class Hand : MonoBehaviour
    {
        public Hand(IntPtr pointer) : base(pointer) { }

        public RigManager manager => throw null;
        public Rigidbody rb => throw null;

        public bool HasAttachedObject() => throw null;
    }

    public class Grip : MonoBehaviour
    {
        public Grip(IntPtr pointer) : base(pointer) { }

        public Hand GetHand() => throw null;
    }

    public class Gun : MonoBehaviour
    {
        public Gun(IntPtr pointer) : base(pointer) { }

        public Grip triggerGrip => throw null;
    }

    public class Rig : MonoBehaviour
    {
        public Rig(IntPtr pointer) : base(pointer) { }
    }

    public class PhysicsRig : Rig
    {
        public PhysicsRig(IntPtr pointer) : base(pointer) { }

        public Hand leftHand => throw null;
        public Hand rightHand => throw null;
    }

    public class RigManager : MonoBehaviour
    {
        public RigManager(IntPtr pointer) : base(pointer) { }

        public PhysicsRig physicsRig => throw null;
        public VRMK.Avatar avatar => throw null;
    }
}

namespace Il2CppSLZ.Marrow.Data
{
    // Values confirmed from constants compiled into LabFusion.dll (Piercing == 1, Blunt == 2).
    public enum AttackType
    {
        Piercing = 1,
        Blunt = 2,
    }
}

namespace Il2CppSLZ.Marrow.Combat
{
    public class Attack : Il2CppSystem.Object
    {
        public Attack(IntPtr pointer) : base(pointer) { }

        public float damage { get => throw null; set => throw null; }
        public Data.AttackType attackType { get => throw null; set => throw null; }
        public Vector3 origin { get => throw null; set => throw null; }
        public Vector3 direction { get => throw null; set => throw null; }
        public Vector3 normal { get => throw null; set => throw null; }
        public Collider collider { get => throw null; set => throw null; }
        public AI.TriggerRefProxy proxy { get => throw null; set => throw null; }
    }
}

namespace Il2CppSLZ.Marrow.AI
{
    public class TriggerRefProxy : MonoBehaviour
    {
        public TriggerRefProxy(IntPtr pointer) : base(pointer) { }

        public GameObject root => throw null;
    }

    public class AIBrain : MonoBehaviour
    {
        public AIBrain(IntPtr pointer) : base(pointer) { }

        public PuppetMasta.BehaviourBaseNav behaviour => throw null;
    }
}

namespace Il2CppSLZ.Marrow.PuppetMasta
{
    public class BehaviourBase : MonoBehaviour
    {
        public BehaviourBase(IntPtr pointer) : base(pointer) { }

        public PuppetMaster puppetMaster => throw null;
    }

    // Only members declared on BehaviourBaseNav itself are referenced through it.
    public class BehaviourBaseNav : MonoBehaviour
    {
        public BehaviourBaseNav(IntPtr pointer) : base(pointer) { }

        public SubBehaviourHealth health => throw null;
    }

    public class SubBehaviourBase : Il2CppSystem.Object
    {
        public SubBehaviourBase(IntPtr pointer) : base(pointer) { }

        public BehaviourBase behaviour => throw null;
    }

    public class SubBehaviourHealth : SubBehaviourBase
    {
        public SubBehaviourHealth(IntPtr pointer) : base(pointer) { }

        // Patched by name; LabFusion patches the same method (SubBehaviourHealthPatches).
        public float TakeDamage(int m, Combat.Attack attack) => throw null;
    }

    public class PuppetMaster : MonoBehaviour
    {
        public PuppetMaster(IntPtr pointer) : base(pointer) { }

        public bool isDead => throw null;
    }
}

namespace Il2CppSLZ.VRMK
{
    public class Avatar : MonoBehaviour
    {
        public Avatar(IntPtr pointer) : base(pointer) { }
    }
}
