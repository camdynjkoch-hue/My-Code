using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using BlackWall.Util;

using UnityEngine;

using Object = UnityEngine.Object;

namespace BlackWall.Effects
{
    internal enum FxMat
    {
        /// <summary>Additive, white-hot red. Bolt cores.</summary>
        Core,
        /// <summary>Additive, deep red. Wide glow around bolts, rings.</summary>
        Glow,
        /// <summary>Additive, orange-red. Sparks.</summary>
        Ember,
        /// <summary>Alpha-blended near-black. Glitch bars, the "wall", ghost bolts.</summary>
        Void,
        /// <summary>Alpha-blended dark blood red. Glitch bars, ghost bolts.</summary>
        Blood,
    }

    /// <summary>
    /// Runtime-created unlit materials. No asset bundle is needed: a shader that ships with the game is found by name
    /// (URP particle/unlit shaders first) and configured for additive or alpha blending. If none of the known names
    /// exist, any loaded shader that looks unlit/additive is used.
    /// </summary>
    internal static class FxMaterials
    {
        private static readonly string[] PreferredShaders =
        {
            "Universal Render Pipeline/Particles/Unlit",
            "Universal Render Pipeline/Unlit",
            "Legacy Shaders/Particles/Additive",
            "Sprites/Default",
            "UI/Default",
            "Hidden/Internal-Colored",
        };

        private static readonly Dictionary<FxMat, Material> _materials = new Dictionary<FxMat, Material>();

        private static Shader _shader;
        private static string _shaderName;
        private static bool _searched;

        public static Material Get(FxMat kind)
        {
            if (_materials.TryGetValue(kind, out Material m) && (object)m != null && !m.WasCollected && m != null)
                return m;

            m = Create(kind);
            _materials[kind] = m;
            return m;
        }

        private static Material Create(FxMat kind)
        {
            Shader shader = FindShader();
            if (shader == null)
                throw new InvalidOperationException("BlackWall: no usable shader found for effects.");

            var m = new Material(shader);
            m.name = "BlackWall " + kind;
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;

            bool additive = kind == FxMat.Core || kind == FxMat.Glow || kind == FxMat.Ember;

            Color color = kind switch
            {
                FxMat.Core => Col.Make(1f, 0.32f, 0.26f, 1f),
                FxMat.Glow => Col.Make(0.85f, 0.03f, 0.02f, 0.55f),
                FxMat.Ember => Col.Make(1f, 0.22f, 0.08f, 1f),
                FxMat.Void => Col.Make(0.01f, 0f, 0f, 0.92f),
                _ => Col.Make(0.32f, 0f, 0.01f, 0.85f),
            };

            // Legacy particle shaders tint at 2x.
            Color tint = _shaderName.StartsWith("Legacy Shaders", StringComparison.Ordinal) ? Col.Scale(color, 0.5f) : color;

            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetColor("_TintColor", tint);
            m.SetColor("_EmissionColor", color);

            // URP Particles/Unlit, URP Unlit and Internal-Colored all read these.
            m.SetFloat("_Surface", 1f);                          // transparent
            m.SetFloat("_Blend", additive ? 2f : 0f);            // additive : alpha
            m.SetFloat("_SrcBlend", 5f);                         // SrcAlpha
            m.SetFloat("_DstBlend", additive ? 1f : 10f);        // One : OneMinusSrcAlpha
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_ColorMode", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (!additive)
                m.EnableKeyword("_ALPHABLEND_ON");

            m.renderQueue = additive ? 3100 : 3050;

            return m;
        }

        private static Shader FindShader()
        {
            if (_searched && (object)_shader != null && _shader != null)
                return _shader;

            _searched = true;
            _shader = null;

            foreach (string name in PreferredShaders)
            {
                Shader s = Shader.Find(name);
                if (s != null)
                {
                    _shader = s;
                    _shaderName = name;
                    break;
                }
            }

            if (_shader == null)
                _shader = FindLoadedShader(out _shaderName);

            if (_shader != null)
            {
                _shader.hideFlags = HideFlags.DontUnloadUnusedAsset;
                Log.Msg($"BlackWall: effects use shader '{_shaderName}'.");
            }

            return _shader;
        }

        /// <summary>Last resort: scan every loaded shader for one that looks unlit/additive.</summary>
        private static Shader FindLoadedShader(out string name)
        {
            name = null;

            try
            {
                Type resources = typeof(Object).Assembly.GetType("UnityEngine.Resources");
                MethodInfo findAll = resources?.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "FindObjectsOfTypeAll" && !m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
                if (findAll == null)
                    return null;

                var shaders = Reflect.Enumerate(findAll.Invoke(null, new object[] { Reflect.Il2CppTypeOf(typeof(Shader)) }))
                    .OfType<Object>()
                    .Select(o => o.TryCast<Shader>())
                    .Where(s => s != null)
                    .ToList();

                string[] hints = { "Particles/Unlit", "Additive", "Unlit" };
                foreach (string hint in hints)
                {
                    Shader match = shaders.FirstOrDefault(s => s.name != null && s.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (match != null)
                    {
                        name = match.name;
                        return match;
                    }
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce("shader-scan", e);
            }

            return null;
        }
    }
}
