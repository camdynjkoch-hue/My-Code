using System;

using UnityEngine;

namespace ImpactFrames.Effects
{
    /// <summary>
    /// Builds the flat-color, unlit materials used by the impact frames. Prefers URP's own Unlit shader
    /// (supports single-pass instanced VR, per-material cull/blend/z-write), and falls back to shaders that
    /// are always present in Unity builds.
    /// </summary>
    public static class MaterialFactory
    {
        private static readonly string[] ShaderNames =
        {
            "Universal Render Pipeline/Unlit",
            "Sprites/Default",
            "UI/Default",
            "Hidden/Internal-Colored",
            "Unlit/Color",
        };

        private static Shader _shader;
        private static bool _searched;

        public static string ShaderName { get; private set; } = "none";

        public static Shader FindShader()
        {
            if (_shader != null && !_shader.WasCollected)
                return _shader;

            if (_searched && _shader == null)
                return null;

            _searched = true;

            foreach (string name in ShaderNames)
            {
                try
                {
                    var shader = Shader.Find(name);
                    if (shader != null)
                    {
                        _shader = shader;
                        ShaderName = name;
                        ImpactLog.Msg($"Impact frame shader: {name}");
                        return shader;
                    }
                }
                catch (Exception e)
                {
                    ImpactLog.Debug($"Shader.Find(\"{name}\") failed: {e.Message}");
                }
            }

            ImpactLog.Error("No usable unlit shader found; impact frames cannot be drawn.");
            return null;
        }

        /// <summary>Allows a new shader search (e.g. after the first level finished loading).</summary>
        public static void ResetSearch()
        {
            if (_shader == null)
                _searched = false;
        }

        /// <summary>Creates a flat-color material.</summary>
        /// <param name="renderQueue">Render queue; impact frames render after everything else (4000+).</param>
        /// <param name="doubleSided">Render back faces too (the screen shell is seen from the inside).</param>
        /// <param name="zWrite">Write depth.</param>
        public static Material Create(string name, int renderQueue, bool doubleSided, bool zWrite)
        {
            var shader = FindShader();
            if (shader == null)
                return null;

            var material = new Material(shader);
            material.name = name;
            material.hideFlags = HideFlags.DontUnloadUnusedAsset;

            SetFloat(material, "_Cull", doubleSided ? 0f : 2f);
            SetFloat(material, "_ZWrite", zWrite ? 1f : 0f);
            SetFloat(material, "_ZTest", 4f); // LessEqual
            SetFloat(material, "_AlphaClip", 0f);

            SetOpacity(material, 1f);
            material.renderQueue = renderQueue;

            return material;
        }

        /// <summary>Sets the flat color (alpha included).</summary>
        public static void SetColor(Material material, Color color)
        {
            if (material == null)
                return;

            // URP Unlit reads _BaseColor; the built-in fallbacks read _Color. Setting an unused property is harmless.
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
        }

        /// <summary>Switches between solid (opacity 1) and alpha-blended rendering.</summary>
        public static void SetOpacity(Material material, float opacity)
        {
            if (material == null)
                return;

            bool transparent = opacity < 0.999f;

            // URP Unlit reads _Surface in its fragment shader to decide whether alpha is output.
            SetFloat(material, "_Surface", transparent ? 1f : 0f);
            SetFloat(material, "_Blend", 0f);
            SetFloat(material, "_SrcBlend", transparent ? 5f : 1f);  // SrcAlpha : One
            SetFloat(material, "_DstBlend", transparent ? 10f : 0f); // OneMinusSrcAlpha : Zero

            if (!_keywordsUnavailable)
            {
                try
                {
                    SetTransparentKeyword(material, transparent);
                }
                catch (Exception)
                {
                    // Keywords are optional; the float properties above already select the blend mode.
                    _keywordsUnavailable = true;
                }
            }
        }

        private static bool _keywordsUnavailable;

        private static void SetTransparentKeyword(Material material, bool transparent)
        {
            if (transparent)
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            else
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        /// <summary>Setting a property the shader doesn't declare is harmless in Unity, so no existence check is needed.</summary>
        private static void SetFloat(Material material, string property, float value)
        {
            material.SetFloat(property, value);
        }
    }
}
