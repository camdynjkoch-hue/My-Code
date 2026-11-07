using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace BlackWall.Util
{
    /// <summary>
    /// Name-based access to game types through their Il2CppInterop wrappers.
    ///
    /// BONELAB's SLZ types (AIBrain, PuppetMaster, BaseController, ...) change between game patches. Binding to them by
    /// name at runtime instead of at compile time means a renamed member degrades one feature with a log line instead of
    /// making the whole DLL fail to load. Il2CppInterop exposes C# fields as properties, so both are checked.
    /// </summary>
    internal static class Reflect
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

        private static readonly Dictionary<(Type, string), MemberInfo> _members = new Dictionary<(Type, string), MemberInfo>();
        private static readonly Dictionary<(Type, string, int), MethodInfo> _methods = new Dictionary<(Type, string, int), MethodInfo>();

        /// <summary>Finds a type by full name (or, failing that, by simple name) in the loaded game assemblies.</summary>
        public static Type FindType(string fullName, string simpleName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

            foreach (var asm in assemblies)
            {
                Type t = SafeGetType(asm, fullName);
                if (t != null)
                    return t;
            }

            if (string.IsNullOrEmpty(simpleName))
                return null;

            foreach (var asm in assemblies)
            {
                string name = asm.GetName().Name ?? string.Empty;
                if (!name.StartsWith("Il2Cpp", StringComparison.Ordinal) && !name.StartsWith("Assembly-CSharp", StringComparison.Ordinal))
                    continue;

                foreach (var t in SafeGetTypes(asm))
                {
                    if (t != null && t.Name == simpleName && typeof(Il2CppObjectBase).IsAssignableFrom(t))
                        return t;
                }
            }

            return null;
        }

        private static Type SafeGetType(Assembly asm, string fullName)
        {
            try
            {
                return asm.GetType(fullName, false);
            }
            catch
            {
                return null;
            }
        }

        private static IEnumerable<Type> SafeGetTypes(Assembly asm)
        {
            try
            {
                return asm.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
            catch
            {
                return Array.Empty<Type>();
            }
        }

        private static MemberInfo FindMember(Type type, string name, bool isStatic)
        {
            var key = (type, (isStatic ? "s:" : "i:") + name);
            if (_members.TryGetValue(key, out var cached))
                return cached;

            BindingFlags flags = isStatic ? Static : Instance;
            MemberInfo member = null;

            try
            {
                member = (MemberInfo)type.GetProperty(name, flags) ?? type.GetField(name, flags);
            }
            catch (AmbiguousMatchException)
            {
                // A "new" property hides a base one: take the most derived.
                member = type.GetProperties(flags).Where(p => p.Name == name).OrderByDescending(p => Depth(p.DeclaringType)).FirstOrDefault();
            }

            _members[key] = member;
            return member;
        }

        private static int Depth(Type t)
        {
            int depth = 0;
            for (; t != null; t = t.BaseType)
                depth++;
            return depth;
        }

        public static bool HasMember(object obj, string name) => obj != null && FindMember(obj.GetType(), name, false) != null;

        /// <summary>Reads an instance property/field. Returns null when it doesn't exist or throws.</summary>
        public static object Get(object obj, string name)
        {
            if (obj == null)
                return null;

            MemberInfo member = FindMember(obj.GetType(), name, false);

            try
            {
                switch (member)
                {
                    case PropertyInfo p when p.CanRead && p.GetIndexParameters().Length == 0:
                        return p.GetValue(obj);
                    case FieldInfo f:
                        return f.GetValue(obj);
                }
            }
            catch
            {
                // Native object went away, or the getter threw on the IL2CPP side.
            }

            return null;
        }

        public static object GetStatic(Type type, string name)
        {
            if (type == null)
                return null;

            MemberInfo member = FindMember(type, name, true);

            try
            {
                switch (member)
                {
                    case PropertyInfo p when p.CanRead:
                        return p.GetValue(null);
                    case FieldInfo f:
                        return f.GetValue(null);
                }
            }
            catch
            {
            }

            return null;
        }

        /// <summary>Sets an instance property/field, converting numeric values to the member's type. Returns success.</summary>
        public static bool Set(object obj, string name, object value)
        {
            if (obj == null)
                return false;

            MemberInfo member = FindMember(obj.GetType(), name, false);

            try
            {
                switch (member)
                {
                    case PropertyInfo p when p.CanWrite:
                        p.SetValue(obj, Convert.ChangeType(value, p.PropertyType));
                        return true;
                    case FieldInfo f:
                        f.SetValue(obj, Convert.ChangeType(value, f.FieldType));
                        return true;
                }
            }
            catch
            {
            }

            return false;
        }

        /// <summary>
        /// Reads a bool-ish member: a bool, or an enum whose name matches <paramref name="trueEnumName"/>.
        /// Returns false when the member can't be read.
        /// </summary>
        public static bool TryGetBool(object obj, string name, out bool value, string trueEnumName = null)
        {
            value = false;
            object raw = Get(obj, name);

            switch (raw)
            {
                case bool b:
                    value = b;
                    return true;
                case Enum e when trueEnumName != null:
                    value = string.Equals(e.ToString(), trueEnumName, StringComparison.OrdinalIgnoreCase);
                    return true;
                default:
                    return false;
            }
        }

        public static MethodInfo FindMethod(Type type, string name, int paramCount)
        {
            if (type == null)
                return null;

            var key = (type, name, paramCount);
            if (_methods.TryGetValue(key, out var cached))
                return cached;

            MethodInfo method = null;
            try
            {
                method = type.GetMethods(Instance | BindingFlags.Static)
                    .Where(m => m.Name == name && !m.IsGenericMethodDefinition && m.GetParameters().Length == paramCount)
                    .OrderByDescending(m => Depth(m.DeclaringType))
                    .FirstOrDefault();
            }
            catch
            {
            }

            _methods[key] = method;
            return method;
        }

        /// <summary>Invokes a parameterless instance method by name. Returns true if it existed and didn't throw.</summary>
        public static bool Invoke0(object obj, string name)
        {
            if (obj == null)
                return false;

            MethodInfo method = FindMethod(obj.GetType(), name, 0);
            if (method == null)
                return false;

            try
            {
                method.Invoke(obj, null);
                return true;
            }
            catch (TargetInvocationException e)
            {
                Log.WarnOnce($"invoke:{obj.GetType().Name}.{name}", $"BlackWall: {obj.GetType().Name}.{name}() threw: {e.InnerException?.Message}");
                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Wraps a native object pointer in the given Il2CppInterop wrapper type (e.g. turns a UnityEngine.Object returned
        /// by FindObjectsOfType into an AIBrain).
        /// </summary>
        public static object Wrap(Type wrapperType, Il2CppObjectBase obj)
        {
            if (obj == null)
                return null;

            if (wrapperType.IsInstanceOfType(obj))
                return obj;

            try
            {
                return Activator.CreateInstance(wrapperType, obj.Pointer);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Enumerates the result of a method that returns some kind of IL2CPP array/list (Il2CppArrayBase, Il2CppReferenceArray, ...).
        /// Used for APIs whose exact array return type differs between Unity/interop versions.
        /// </summary>
        public static IEnumerable<object> Enumerate(object result)
        {
            if (result is IEnumerable enumerable)
            {
                foreach (object item in enumerable)
                {
                    if (item != null)
                        yield return item;
                }
            }
        }

        public static Il2CppSystem.Type Il2CppTypeOf(Type managed)
        {
            try
            {
                return Il2CppType.From(managed, false);
            }
            catch
            {
                return null;
            }
        }
    }
}
