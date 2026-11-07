// Signature-only stand-ins for the Il2CppInterop-generated UnityEngine.CoreModule.dll. Never shipped, never executed.
// Only the members BlackWall uses are declared, with the signatures Il2CppInterop generates.
using System;

namespace UnityEngine
{
    // Blittable structs are generated as real value types with public fields.
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
    }

    public struct Color
    {
        public float r;
        public float g;
        public float b;
        public float a;
    }

    public struct LayerMask
    {
        public static implicit operator int(LayerMask mask) => throw null;
        public static implicit operator LayerMask(int intVal) => throw null;
    }

    [Flags]
    public enum HideFlags
    {
        None = 0,
        HideInHierarchy = 1,
        HideInInspector = 2,
        DontSaveInEditor = 4,
        NotEditable = 8,
        DontSaveInBuild = 16,
        DontUnloadUnusedAsset = 32,
        DontSave = 52,
        HideAndDontSave = 61,
    }

    public enum LightType { Spot = 0, Directional = 1, Point = 2, Area = 3 }

    public enum LightShadows { None = 0, Hard = 1, Soft = 2 }

    public enum LineAlignment { View = 0, TransformZ = 1 }

    public class Object : Il2CppSystem.Object
    {
        public Object(IntPtr pointer) : base(pointer) { }
        public Object() : base(IntPtr.Zero) => throw null;

        public string name { get => throw null; set => throw null; }
        public HideFlags hideFlags { get => throw null; set => throw null; }

        public static void Destroy(Object obj) => throw null;

        public static implicit operator bool(Object exists) => throw null;
        public static bool operator ==(Object x, Object y) => throw null;
        public static bool operator !=(Object x, Object y) => throw null;
    }

    public class Component : Object
    {
        public Component(IntPtr pointer) : base(pointer) { }

        public Transform transform => throw null;
        public GameObject gameObject => throw null;

        public T GetComponent<T>() => throw null;
    }

    public class Behaviour : Component
    {
        public Behaviour(IntPtr pointer) : base(pointer) { }

        public bool enabled { get => throw null; set => throw null; }
    }

    public class MonoBehaviour : Behaviour
    {
        public MonoBehaviour(IntPtr pointer) : base(pointer) { }
    }

    public class Transform : Component
    {
        public Transform(IntPtr pointer) : base(pointer) { }

        public Vector3 position { get => throw null; set => throw null; }
        public Vector3 forward => throw null;
        public Vector3 right => throw null;
        public Vector3 up => throw null;
        public Transform parent { get => throw null; set => throw null; }

        public bool IsChildOf(Transform parent) => throw null;
    }

    public sealed class GameObject : Object
    {
        public GameObject(IntPtr pointer) : base(pointer) { }
        public GameObject(string name) : base(IntPtr.Zero) => throw null;

        public Transform transform => throw null;
        public int layer { get => throw null; set => throw null; }
        public bool activeSelf => throw null;
        public bool activeInHierarchy => throw null;

        public void SetActive(bool value) => throw null;
        public T AddComponent<T>() where T : Component => throw null;
    }

    public sealed class Shader : Object
    {
        public Shader(IntPtr pointer) : base(pointer) { }

        public static Shader Find(string name) => throw null;
    }

    public class Material : Object
    {
        public Material(IntPtr pointer) : base(pointer) { }
        public Material(Shader shader) : base(IntPtr.Zero) => throw null;

        public Shader shader { get => throw null; set => throw null; }
        public int renderQueue { get => throw null; set => throw null; }

        public bool HasProperty(string name) => throw null;
        public void SetColor(string name, Color value) => throw null;
        public void SetFloat(string name, float value) => throw null;
        public void EnableKeyword(string keyword) => throw null;
        public void DisableKeyword(string keyword) => throw null;
    }

    public class Renderer : Component
    {
        public Renderer(IntPtr pointer) : base(pointer) { }

        public bool enabled { get => throw null; set => throw null; }
        public Material sharedMaterial { get => throw null; set => throw null; }
        public Rendering.ShadowCastingMode shadowCastingMode { get => throw null; set => throw null; }
        public bool receiveShadows { get => throw null; set => throw null; }
    }

    public sealed class LineRenderer : Renderer
    {
        public LineRenderer(IntPtr pointer) : base(pointer) { }

        public int positionCount { get => throw null; set => throw null; }
        public float startWidth { get => throw null; set => throw null; }
        public float endWidth { get => throw null; set => throw null; }
        public float widthMultiplier { get => throw null; set => throw null; }
        public Color startColor { get => throw null; set => throw null; }
        public Color endColor { get => throw null; set => throw null; }
        public bool useWorldSpace { get => throw null; set => throw null; }
        public bool loop { get => throw null; set => throw null; }
        public int numCapVertices { get => throw null; set => throw null; }
        public int numCornerVertices { get => throw null; set => throw null; }
        public LineAlignment alignment { get => throw null; set => throw null; }

        public void SetPosition(int index, Vector3 position) => throw null;
    }

    public sealed class Light : Behaviour
    {
        public Light(IntPtr pointer) : base(pointer) { }

        public LightType type { get => throw null; set => throw null; }
        public Color color { get => throw null; set => throw null; }
        public float intensity { get => throw null; set => throw null; }
        public float range { get => throw null; set => throw null; }
        public LightShadows shadows { get => throw null; set => throw null; }
    }

    public sealed class Camera : Behaviour
    {
        public Camera(IntPtr pointer) : base(pointer) { }

        public static Camera main => throw null;
    }

    public class Time : Il2CppSystem.Object
    {
        public Time(IntPtr pointer) : base(pointer) { }

        public static float unscaledTime => throw null;
        public static float unscaledDeltaTime => throw null;
    }

    public class ScriptableObject : Object
    {
        public ScriptableObject(IntPtr pointer) : base(pointer) { }

        public static ScriptableObject CreateInstance(Il2CppSystem.Type type) => throw null;
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off = 0, On = 1, TwoSided = 2, ShadowsOnly = 3 }
}
