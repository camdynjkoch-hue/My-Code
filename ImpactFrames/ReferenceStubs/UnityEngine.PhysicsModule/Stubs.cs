using System;
using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: AssemblyVersion("0.0.0.0")]
[assembly: ReferenceAssembly]

namespace UnityEngine
{
    public class Collider : Component
    {
        public Collider(IntPtr pointer) : base(pointer) { }

        public bool enabled { get => throw null; set => throw null; }
        public bool isTrigger { get => throw null; set => throw null; }
        public Rigidbody attachedRigidbody => throw null;
    }

    public class Rigidbody : Component
    {
        public Rigidbody(IntPtr pointer) : base(pointer) { }

        public Vector3 velocity { get => throw null; set => throw null; }
        public Vector3 position { get => throw null; set => throw null; }
    }
}
