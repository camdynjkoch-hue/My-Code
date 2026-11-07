// Signature-only stand-ins for the Il2CppInterop-generated UnityEngine.PhysicsModule.dll. Never shipped, never executed.
using System;

namespace UnityEngine
{
    public enum QueryTriggerInteraction { UseGlobal = 0, Ignore = 1, Collide = 2 }

    public enum ForceMode { Force = 0, Impulse = 1, VelocityChange = 2, Acceleration = 5 }

    public struct RaycastHit
    {
        public Vector3 point => throw null;
        public float distance => throw null;
        public Collider collider => throw null;
        public Rigidbody rigidbody => throw null;
    }

    public class Collider : Component
    {
        public Collider(IntPtr pointer) : base(pointer) { }

        public Rigidbody attachedRigidbody => throw null;
    }

    public class Rigidbody : Component
    {
        public Rigidbody(IntPtr pointer) : base(pointer) { }

        public Vector3 position { get => throw null; set => throw null; }
        public bool isKinematic { get => throw null; set => throw null; }

        public void AddForce(Vector3 force, ForceMode mode) => throw null;
    }

    public class Physics : Il2CppSystem.Object
    {
        public Physics(IntPtr pointer) : base(pointer) { }

        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float maxDistance, int layerMask, QueryTriggerInteraction queryTriggerInteraction) => throw null;
    }
}
