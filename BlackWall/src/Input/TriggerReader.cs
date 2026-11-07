using System;
using System.Reflection;

using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Input
{
    /// <summary>
    /// Reads the trigger of an SLZ BaseController. The member that exposes it is resolved once per controller type,
    /// trying the names BONELAB has used, so a renamed member falls through to the next option instead of breaking input.
    /// Edges (pressed this frame / released this frame) are derived here from the held state, so they are always
    /// consistent with each other regardless of which source is used.
    /// </summary>
    internal sealed class TriggerReader
    {
        // Analog threshold with hysteresis, used only when no digital button is available.
        private const float PressThreshold = 0.7f;
        private const float ReleaseThreshold = 0.45f;

        private static readonly string[] ButtonMethods = { "GetPrimaryInteractionButton" };
        private static readonly string[] ButtonMembers = { "_primaryInteractionButton", "primaryInteractionButton" };
        private static readonly string[] AxisMethods = { "GetPrimaryAxis" };
        private static readonly string[] AxisMembers = { "_primaryAxis", "primaryAxis", "_triggerAxis" };

        private Type _resolvedFor;
        private Func<object, float> _read;
        private bool _isAnalog;
        private string _sourceName;

        public bool Held { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }

        public bool HasSource => _read != null;

        public void Update(Component controller)
        {
            bool wasHeld = Held;
            Held = controller != null && ReadHeld(controller);
            Pressed = Held && !wasHeld;
            Released = !Held && wasHeld;
        }

        public void Reset()
        {
            Held = false;
            Pressed = false;
            Released = false;
        }

        private bool ReadHeld(Component controller)
        {
            Type type = controller.GetType();
            if (type != _resolvedFor)
                Resolve(type);

            if (_read == null)
                return false;

            float value;
            try
            {
                value = _read(controller);
            }
            catch
            {
                return false;
            }

            if (!_isAnalog)
                return value > 0.5f;

            return Held ? value > ReleaseThreshold : value > PressThreshold;
        }

        private void Resolve(Type type)
        {
            _resolvedFor = type;
            _read = null;

            foreach (string name in ButtonMethods)
            {
                MethodInfo m = Reflect.FindMethod(type, name, 0);
                if (m != null && m.ReturnType == typeof(bool))
                {
                    _read = o => (bool)m.Invoke(o, null) ? 1f : 0f;
                    _isAnalog = false;
                    _sourceName = $"{type.Name}.{name}()";
                    break;
                }
            }

            if (_read == null)
            {
                foreach (string name in ButtonMembers)
                {
                    string member = name;
                    if (TypeHasMember(type, member, typeof(bool)))
                    {
                        _read = o => Reflect.Get(o, member) is bool b && b ? 1f : 0f;
                        _isAnalog = false;
                        _sourceName = $"{type.Name}.{member}";
                        break;
                    }
                }
            }

            if (_read == null)
            {
                foreach (string name in AxisMethods)
                {
                    MethodInfo m = Reflect.FindMethod(type, name, 0);
                    if (m != null && m.ReturnType == typeof(float))
                    {
                        _read = o => (float)m.Invoke(o, null);
                        _isAnalog = true;
                        _sourceName = $"{type.Name}.{name}()";
                        break;
                    }
                }
            }

            if (_read == null)
            {
                foreach (string name in AxisMembers)
                {
                    string member = name;
                    if (TypeHasMember(type, member, typeof(float)))
                    {
                        _read = o => Reflect.Get(o, member) is float f ? f : 0f;
                        _isAnalog = true;
                        _sourceName = $"{type.Name}.{member}";
                        break;
                    }
                }
            }

            if (_read != null)
                Log.Msg($"BlackWall: trigger input read from {_sourceName}{(_isAnalog ? " (analog)" : string.Empty)}.");
            else
                Log.Error($"BlackWall: could not find a trigger input on {type.FullName}. The gestures won't work; use BoneMenu > BlackWall to toggle the mode.");
        }

        private static bool TypeHasMember(Type type, string name, Type valueType)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
            try
            {
                PropertyInfo p = type.GetProperty(name, flags);
                if (p != null)
                    return p.PropertyType == valueType && p.CanRead;

                FieldInfo f = type.GetField(name, flags);
                return f != null && f.FieldType == valueType;
            }
            catch (AmbiguousMatchException)
            {
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
