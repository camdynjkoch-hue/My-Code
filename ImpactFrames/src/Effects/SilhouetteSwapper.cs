using System;
using System.Collections.Generic;

using Il2CppInterop.Runtime.InteropTypes.Arrays;

using UnityEngine;

namespace ImpactFrames.Effects
{
    /// <summary>
    /// Turns characters into flat silhouettes for the length of an impact sequence by temporarily pointing
    /// their renderers at a single unlit material that draws just after the screen shell. Original material
    /// arrays are stored and put back when the sequence ends; shared materials are never modified, so the
    /// game's own materials are untouched. Skinning, visibility and shadow-only renderers keep working as is.
    /// </summary>
    public sealed class SilhouetteSwapper
    {
        public const int RenderQueue = ScreenShell.RenderQueue + 1;

        /// <summary>Upper bound on swapped renderers per sequence, to keep the cost flat in crowded scenes.</summary>
        private const int MaxRenderers = 96;

        private struct Swapped
        {
            public Renderer Renderer;
            public Il2CppReferenceArray<Material> Original;
        }

        private readonly List<Swapped> _swapped = new List<Swapped>(32);
        private readonly HashSet<IntPtr> _seen = new HashSet<IntPtr>();
        private Material _material;

        public bool Active => _swapped.Count > 0;

        public void Begin(IEnumerable<Component> roots)
        {
            Restore();

            if (_material == null || _material.WasCollected)
            {
                _material = MaterialFactory.Create("ImpactFrames Silhouette", RenderQueue, doubleSided: false, zWrite: true);
                if (_material == null)
                    return;
            }

            _material.renderQueue = RenderQueue;

            foreach (var root in roots)
            {
                if (root == null || root.WasCollected || !root)
                    continue;

                Il2CppArrayBase<Renderer> renderers;

                try
                {
                    renderers = root.GetComponentsInChildren<Renderer>(false);
                }
                catch (Exception e)
                {
                    ImpactLog.Debug($"Could not collect renderers: {e.Message}");
                    continue;
                }

                if (renderers == null)
                    continue;

                for (int i = 0; i < renderers.Length && _swapped.Count < MaxRenderers; i++)
                {
                    var renderer = renderers[i];
                    if (renderer == null || !renderer.enabled)
                        continue;

                    // Only real meshes; particles, trails, lines and UI keep their look.
                    if (renderer.TryCast<SkinnedMeshRenderer>() == null && renderer.TryCast<MeshRenderer>() == null)
                        continue;

                    if (!_seen.Add(renderer.Pointer))
                        continue;

                    var original = renderer.sharedMaterials;
                    int count = original != null ? original.Length : 0;
                    if (count == 0)
                        continue;

                    var replacement = new Il2CppReferenceArray<Material>(count);
                    for (int m = 0; m < count; m++)
                        replacement[m] = _material;

                    renderer.sharedMaterials = replacement;
                    _swapped.Add(new Swapped { Renderer = renderer, Original = original });
                }
            }
        }

        public void SetColor(Color color)
        {
            color.a = 1f;
            MaterialFactory.SetColor(_material, color);
        }

        public void Restore()
        {
            for (int i = 0; i < _swapped.Count; i++)
            {
                var entry = _swapped[i];

                try
                {
                    if (entry.Renderer != null && !entry.Renderer.WasCollected && entry.Renderer)
                        entry.Renderer.sharedMaterials = entry.Original;
                }
                catch (Exception e)
                {
                    ImpactLog.Debug($"Could not restore materials: {e.Message}");
                }
            }

            _swapped.Clear();
            _seen.Clear();
        }
    }
}
