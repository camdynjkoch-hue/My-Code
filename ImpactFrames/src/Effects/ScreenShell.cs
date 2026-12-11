using System;

using UnityEngine;
using UnityEngine.Rendering;

using Object = UnityEngine.Object;

namespace ImpactFrames.Effects
{
    /// <summary>
    /// A small double-sided sphere locked to the player's camera that fills the whole view (both eyes in VR)
    /// with a flat color. It renders after all world geometry with depth testing on and depth writing off, so
    /// it covers the world while silhouettes (rendered right after it) can still be drawn on top at their own
    /// depth. This is far cheaper than a full-screen post effect and works identically in both eyes.
    /// </summary>
    public sealed class ScreenShell
    {
        public const int RenderQueue = 4000;

        /// <summary>Shell radius in meters: outside the near clip plane for both eyes, inside everything else.</summary>
        private const float MinRadius = 0.16f;

        private GameObject _object;
        private Renderer _renderer;
        private Material _material;
        private Transform _attachedTo;

        public bool IsValid => _object != null && !_object.WasCollected && _object;

        public bool Ensure(Transform cameraTransform, float nearClip)
        {
            if (cameraTransform == null)
                return false;

            if (_material == null || _material.WasCollected)
            {
                _material = MaterialFactory.Create("ImpactFrames Screen", RenderQueue, doubleSided: true, zWrite: false);
                if (_material == null)
                    return false;
            }

            if (!IsValid)
            {
                _object = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _object.name = "ImpactFrames Screen";

                // The primitive comes with a collider; it must never touch physics.
                var collider = _object.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.enabled = false;
                    Object.Destroy(collider);
                }

                _renderer = _object.GetComponent<MeshRenderer>();
                _renderer.sharedMaterial = _material;

                try
                {
                    DisableShadows(_renderer);
                }
                catch
                {
                    // Cosmetic only (the shell is only ever visible while it covers the whole view).
                }

                _object.SetActive(false);
                _attachedTo = null;
            }

            if (_attachedTo == null || _attachedTo.WasCollected || _attachedTo.Pointer != cameraTransform.Pointer)
            {
                var t = _object.transform;
                t.SetParent(cameraTransform);
                t.localPosition = new Vector3(0f, 0f, 0f);
                _attachedTo = cameraTransform;
            }

            float radius = Math.Max(MinRadius, nearClip * 3f + 0.06f);
            float diameter = radius * 2f; // Unity's sphere primitive has a diameter of 1
            _object.transform.localScale = new Vector3(diameter, diameter, diameter);

            return true;
        }

        // Separate method: if these setters are missing on some game version, only this call fails.
        private static void DisableShadows(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Show(Color color, float opacity)
        {
            if (!IsValid)
                return;

            color.a = opacity;
            MaterialFactory.SetOpacity(_material, opacity);
            MaterialFactory.SetColor(_material, color);
            _material.renderQueue = RenderQueue;

            if (!_object.activeSelf)
                _object.SetActive(true);
        }

        public void Hide()
        {
            if (IsValid && _object.activeSelf)
                _object.SetActive(false);
        }

        public void Destroy()
        {
            if (IsValid)
                Object.Destroy(_object);

            _object = null;
            _renderer = null;
            _attachedTo = null;
        }
    }
}
