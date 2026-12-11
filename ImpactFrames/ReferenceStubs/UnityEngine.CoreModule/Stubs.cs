using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using Il2CppInterop.Runtime.InteropTypes.Arrays;

[assembly: AssemblyVersion("0.0.0.0")]
[assembly: ReferenceAssembly]

namespace UnityEngine
{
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

    public enum PrimitiveType
    {
        Sphere = 0,
        Capsule = 1,
        Cylinder = 2,
        Cube = 3,
        Plane = 4,
        Quad = 5,
    }

    public class Object : Il2CppSystem.Object
    {
        public Object(IntPtr pointer) : base(pointer) { }

        public string name { get => throw null; set => throw null; }
        public HideFlags hideFlags { get => throw null; set => throw null; }

        public static void Destroy(Object obj) => throw null;
        public static void DontDestroyOnLoad(Object target) => throw null;

        public static bool operator ==(Object x, Object y) => throw null;
        public static bool operator !=(Object x, Object y) => throw null;
        public static implicit operator bool(Object exists) => throw null;
    }

    public class Component : Object
    {
        public Component(IntPtr pointer) : base(pointer) { }

        public Transform transform => throw null;
        public GameObject gameObject => throw null;

        public T GetComponent<T>() => throw null;
        public T GetComponentInParent<T>() => throw null;
        public T GetComponentInChildren<T>(bool includeInactive) => throw null;
        public Il2CppArrayBase<T> GetComponentsInChildren<T>(bool includeInactive) => throw null;
    }

    public class Behaviour : Component
    {
        public Behaviour(IntPtr pointer) : base(pointer) { }

        public bool enabled { get => throw null; set => throw null; }
        public bool isActiveAndEnabled => throw null;
    }

    public class MonoBehaviour : Behaviour
    {
        public MonoBehaviour(IntPtr pointer) : base(pointer) { }
    }

    public class ScriptableObject : Object
    {
        public ScriptableObject(IntPtr pointer) : base(pointer) { }

        public static ScriptableObject CreateInstance(Il2CppSystem.Type type) => throw null;
    }

    public sealed class GameObject : Object
    {
        public GameObject(IntPtr pointer) : base(pointer) { }
        public GameObject(string name) : base(default(IntPtr)) => throw null;

        public Transform transform => throw null;
        public int layer { get => throw null; set => throw null; }
        public bool activeSelf => throw null;
        public bool activeInHierarchy => throw null;

        public void SetActive(bool value) => throw null;

        public T AddComponent<T>() => throw null;
        public T GetComponent<T>() => throw null;
        public Il2CppArrayBase<T> GetComponentsInChildren<T>(bool includeInactive) => throw null;

        public static GameObject CreatePrimitive(PrimitiveType type) => throw null;
    }

    public class Transform : Component
    {
        public Transform(IntPtr pointer) : base(pointer) { }

        public Vector3 position { get => throw null; set => throw null; }
        public Vector3 localPosition { get => throw null; set => throw null; }
        public Vector3 localScale { get => throw null; set => throw null; }
        public Transform parent { get => throw null; set => throw null; }

        public void SetParent(Transform p) => throw null;
    }

    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z) => throw null;
    }

    public struct Color
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public Color(float r, float g, float b, float a) => throw null;
        public Color(float r, float g, float b) => throw null;
    }

    public struct LayerMask
    {
        private int m_Mask;

        public static implicit operator int(LayerMask mask) => throw null;
        public static implicit operator LayerMask(int intVal) => throw null;
    }

    public sealed class Time : Il2CppSystem.Object
    {
        public Time(IntPtr pointer) : base(pointer) { }

        public static float time => throw null;
        public static float deltaTime => throw null;
        public static float unscaledTime => throw null;
        public static float unscaledDeltaTime => throw null;
        public static float timeScale { get => throw null; set => throw null; }
        public static int frameCount => throw null;
    }

    public sealed class Camera : Behaviour
    {
        public Camera(IntPtr pointer) : base(pointer) { }

        public static Camera main => throw null;
        public float nearClipPlane { get => throw null; set => throw null; }
    }

    public sealed class Shader : Object
    {
        public Shader(IntPtr pointer) : base(pointer) { }

        public static Shader Find(string name) => throw null;
    }

    public class Material : Object
    {
        public Material(IntPtr pointer) : base(pointer) { }
        public Material(Shader shader) : base(default(IntPtr)) => throw null;

        public Shader shader { get => throw null; set => throw null; }
        public Color color { get => throw null; set => throw null; }
        public int renderQueue { get => throw null; set => throw null; }

        public bool HasProperty(string name) => throw null;
        public void SetFloat(string name, float value) => throw null;
        public void SetColor(string name, Color value) => throw null;
        public void EnableKeyword(string keyword) => throw null;
        public void DisableKeyword(string keyword) => throw null;
    }

    public class Renderer : Component
    {
        public Renderer(IntPtr pointer) : base(pointer) { }

        public bool enabled { get => throw null; set => throw null; }
        public Material sharedMaterial { get => throw null; set => throw null; }
        public Il2CppReferenceArray<Material> sharedMaterials { get => throw null; set => throw null; }
        public Rendering.ShadowCastingMode shadowCastingMode { get => throw null; set => throw null; }
        public bool receiveShadows { get => throw null; set => throw null; }
    }

    public class MeshRenderer : Renderer
    {
        public MeshRenderer(IntPtr pointer) : base(pointer) { }
    }

    public class SkinnedMeshRenderer : Renderer
    {
        public SkinnedMeshRenderer(IntPtr pointer) : base(pointer) { }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode
    {
        Off = 0,
        On = 1,
        TwoSided = 2,
        ShadowsOnly = 3,
    }
}
