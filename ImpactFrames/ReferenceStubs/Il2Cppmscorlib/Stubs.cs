using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using Il2CppInterop.Runtime.InteropTypes;

[assembly: AssemblyVersion("4.0.0.0")]
[assembly: ReferenceAssembly]

namespace Il2CppSystem
{
    public class Object : Il2CppObjectBase
    {
        public Object(IntPtr pointer) : base(pointer) { }
    }

    public class ValueType : Object
    {
        public ValueType(IntPtr pointer) : base(pointer) { }
    }

    public class Type : Object
    {
        public Type(IntPtr pointer) : base(pointer) { }
    }

    public class Delegate : Object
    {
        public Delegate(IntPtr pointer) : base(pointer) { }
    }

    public class MulticastDelegate : Delegate
    {
        public MulticastDelegate(IntPtr pointer) : base(pointer) { }
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public class List<T> : Object
    {
        public List(IntPtr pointer) : base(pointer) { }
        public int Count => throw null;
        public void Add(T item) => throw null;
    }
}
