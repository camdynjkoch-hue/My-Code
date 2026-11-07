// Signature-only stand-ins for the Il2CppInterop-generated Il2Cppmscorlib.dll. Never shipped, never executed.
using System;

using Il2CppInterop.Runtime.InteropTypes;

namespace Il2CppSystem
{
    public class Object : Il2CppObjectBase
    {
        public Object(IntPtr pointer) : base(pointer) { }
    }

    public class Type : Object
    {
        public Type(IntPtr pointer) : base(pointer) { }
    }

    public class Array : Object
    {
        public Array(IntPtr pointer) : base(pointer) { }
    }

    public class Exception : Object
    {
        public Exception(IntPtr pointer) : base(pointer) { }
    }

    public class String : Object
    {
        public String(IntPtr pointer) : base(pointer) { }
    }

    public class Delegate : Object
    {
        public Delegate(IntPtr pointer) : base(pointer) { }
    }

    public class MulticastDelegate : Delegate
    {
        public MulticastDelegate(IntPtr pointer) : base(pointer) { }
    }

    public class ValueType : Object
    {
        public ValueType(IntPtr pointer) : base(pointer) { }
    }

    public class Enum : ValueType
    {
        public Enum(IntPtr pointer) : base(pointer) { }
    }

    public class Attribute : Object
    {
        public Attribute(IntPtr pointer) : base(pointer) { }
    }
}

namespace Il2CppSystem.Reflection
{
    public class MemberInfo : Il2CppSystem.Object
    {
        public MemberInfo(IntPtr pointer) : base(pointer) { }
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public class List<T> : Il2CppSystem.Object
    {
        public List(IntPtr pointer) : base(pointer) { }
        public List() : base(IntPtr.Zero) => throw null;

        public int Count => throw null;
        public void Add(T item) => throw null;
    }
}
