// Signature-only stand-ins for BoneLib 3.x (https://github.com/yowchap/BoneLib). Never shipped, never executed.
// The real BoneLib.dll is installed separately as a dependency mod.
using System;

using UnityEngine;

namespace BoneLib
{
    public struct LevelInfo
    {
        public string title;
        public string barcode;
    }

    public static class Hooking
    {
        public static event Action<LevelInfo> OnLevelLoaded;
        public static event Action OnLevelUnloaded;
    }

    // BlackWall reads BoneLib.Player through reflection (see PlayerRefs), so its SLZ-typed members are not declared here.
    public static class Player
    {
    }
}

namespace BoneLib.BoneMenu
{
    public class Element
    {
        public Element(string name, Color color) => throw null;
    }

    public class FunctionElement : Element
    {
        public FunctionElement(string name, Color color, Action callback) : base(name, color) => throw null;
    }

    public sealed class BoolElement : Element
    {
        public BoolElement(string name, Color color, bool startValue, Action<bool> callback = null) : base(name, color) => throw null;

        public bool Value { get => throw null; set => throw null; }
    }

    public sealed class FloatElement : Element
    {
        public FloatElement(string name, Color color, float startValue, float increment, float minValue, float maxValue, Action<float> callback = null) : base(name, color) => throw null;

        public float Value { get => throw null; set => throw null; }
    }

    public sealed class IntElement : Element
    {
        public IntElement(string name, Color color, int startValue, int increment, int minValue, int maxValue, Action<int> callback) : base(name, color) => throw null;

        public int Value { get => throw null; set => throw null; }
    }

    public class Page
    {
        public static Page Root { get => throw null; }

        public Page CreatePage(string name, Color color, int maxElements = 0, bool createLink = true) => throw null;
        public FunctionElement CreateFunction(string name, Color color, Action callback) => throw null;
        public IntElement CreateInt(string name, Color color, int startingValue, int increment, int minValue, int maxValue, Action<int> callback) => throw null;
        public FloatElement CreateFloat(string name, Color color, float startingValue, float increment, float minValue, float maxValue, Action<float> callback) => throw null;
        public BoolElement CreateBool(string name, Color color, bool startingValue, Action<bool> callback) => throw null;
    }
}
