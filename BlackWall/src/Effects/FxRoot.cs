using BlackWall.Util;

using UnityEngine;

using Object = UnityEngine.Object;

namespace BlackWall.Effects
{
    /// <summary>
    /// Parent object for every BlackWall effect object. It lives in the current scene, so a level unload destroys it
    /// (and everything under it); <see cref="Generation"/> changes whenever that happens so effects know to rebuild.
    /// </summary>
    internal static class FxRoot
    {
        private static GameObject _root;

        public static int Generation { get; private set; }

        public static Transform Transform
        {
            get
            {
                Ensure();
                return _root.transform;
            }
        }

        public static void Ensure()
        {
            if ((object)_root != null && !_root.WasCollected && _root != null)
                return;

            _root = new GameObject("[BlackWall FX]");
            Generation++;
        }

        public static void Destroy()
        {
            if ((object)_root != null && !_root.WasCollected && _root != null)
                Object.Destroy(_root);

            _root = null;
            Generation++;
        }

        public static GameObject CreateChild(string name)
        {
            var go = new GameObject(name);
            go.transform.parent = Transform;
            return go;
        }

        public static Light CreateLight(string name, float range)
        {
            GameObject go = CreateChild(name);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Col.Make(1f, 0.08f, 0.05f);
            light.range = range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }
    }
}
