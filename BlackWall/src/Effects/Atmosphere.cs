using System;

using BlackWall.Core;
using BlackWall.Util;

using Il2CppInterop.Runtime;

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

using Object = UnityEngine.Object;

namespace BlackWall.Effects
{
    /// <summary>
    /// Dark, ominous screen treatment while BlackWall is armed, via a global URP post-processing volume:
    /// dark red vignette, desaturation + slight red filter + lowered exposure, a little chromatic aberration.
    /// Firing and impacts add short distortion pulses (chromatic aberration + lens distortion + heavier vignette).
    /// The volume fades in/out with the mode and is destroyed when fully faded. The camera's post-processing flag and
    /// volume mask are restored afterwards.
    /// </summary>
    internal sealed class Atmosphere
    {
        private GameObject _volumeObject;
        private Volume _volume;
        private VolumeProfile _profile;
        private Vignette _vignette;
        private ColorAdjustments _color;
        private ChromaticAberration _chromatic;
        private LensDistortion _lens;

        private UniversalAdditionalCameraData _cameraData;
        private bool _savedPostProcessing;
        private int _savedMask;
        private bool _cameraPatched;

        private float _weight;
        private float _targetWeight;
        private float _pulse;

        public void SetActive(bool active) => _targetWeight = active ? 1f : 0f;

        public void Pulse(float amount) => _pulse = MathF.Min(1.5f, MathF.Max(_pulse, amount));

        public void Update(float dt, Rng rng)
        {
            float speed = _targetWeight > _weight ? 2.5f : 1.8f;
            _weight = MoveTowards(_weight, _targetWeight, speed * dt);
            _pulse = MathF.Max(0f, _pulse - dt * 2.6f);

            if (!BlackWallSettings.PostProcessing)
            {
                _targetWeight = 0f;
                _pulse = 0f;
            }

            if (_weight <= 0f && _pulse <= 0f)
            {
                if (_volumeObject != null)
                    Teardown();
                return;
            }

            if (!IsBuilt())
                Build();

            if (_volume == null)
                return;

            float p = _pulse;
            float jitter = p > 0.05f ? rng.Range(0.8f, 1.2f) : 1f;

            _volume.weight = MathF.Min(1f, MathF.Max(_weight, p));

            _vignette.intensity.value = Math.Clamp(0.36f + 0.2f * p, 0f, 1f);
            _chromatic.intensity.value = Math.Clamp(0.12f + 0.85f * p * jitter, 0f, 1f);
            _lens.intensity.value = Math.Clamp(-0.32f * p * jitter, -1f, 1f);
            _color.postExposure.value = -0.35f + 0.6f * p * p;
        }

        private bool IsBuilt() => (object)_volumeObject != null && !_volumeObject.WasCollected && _volumeObject != null;

        private void Build()
        {
            Teardown();

            int layer = PrepareCamera();

            _profile = ScriptableObject.CreateInstance(Il2CppType.Of<VolumeProfile>()).Cast<VolumeProfile>();
            _profile.name = "BlackWall Profile";
            _profile.hideFlags = HideFlags.DontUnloadUnusedAsset;

            _vignette = Add<Vignette>();
            _vignette.color.overrideState = true;
            _vignette.color.value = Col.Make(0.22f, 0f, 0.01f, 1f);
            _vignette.intensity.overrideState = true;
            _vignette.intensity.value = 0.36f;
            _vignette.smoothness.overrideState = true;
            _vignette.smoothness.value = 0.55f;

            _color = Add<ColorAdjustments>();
            _color.saturation.overrideState = true;
            _color.saturation.value = -45f;
            _color.contrast.overrideState = true;
            _color.contrast.value = 18f;
            _color.postExposure.overrideState = true;
            _color.postExposure.value = -0.35f;
            _color.colorFilter.overrideState = true;
            _color.colorFilter.value = Col.Make(1f, 0.8f, 0.8f, 1f);

            _chromatic = Add<ChromaticAberration>();
            _chromatic.intensity.overrideState = true;
            _chromatic.intensity.value = 0.12f;

            _lens = Add<LensDistortion>();
            _lens.intensity.overrideState = true;
            _lens.intensity.value = 0f;

            _profile.isDirty = true;

            // The layer must be set before the Volume component registers itself.
            _volumeObject = new GameObject("[BlackWall Atmosphere]");
            _volumeObject.layer = layer;

            _volume = _volumeObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 9000f;
            _volume.weight = 0f;
            _volume.sharedProfile = _profile;
        }

        private T Add<T>() where T : VolumeComponent
        {
            T component = ScriptableObject.CreateInstance(Il2CppType.Of<T>()).Cast<T>();
            component.name = "BlackWall " + typeof(T).Name;
            component.hideFlags = HideFlags.DontUnloadUnusedAsset;
            component.active = true;
            _profile.components.Add(component);
            return component;
        }

        /// <summary>Turns post-processing on for the main camera and makes sure it can see the volume's layer.</summary>
        private int PrepareCamera()
        {
            _cameraPatched = false;
            _cameraData = null;

            Camera camera = Camera.main;
            if (camera == null)
                return 0;

            UniversalAdditionalCameraData data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (data == null)
                return 0;

            int mask = data.volumeLayerMask;
            int layer = LowestLayer(mask);
            if (layer < 0)
            {
                layer = 0;
                mask |= 1;
            }

            _cameraData = data;
            _savedPostProcessing = data.renderPostProcessing;
            _savedMask = data.volumeLayerMask;
            _cameraPatched = true;

            data.renderPostProcessing = true;
            data.volumeLayerMask = mask;

            return layer;
        }

        public void Teardown()
        {
            DestroySafe(_volumeObject);
            DestroySafe(_vignette);
            DestroySafe(_color);
            DestroySafe(_chromatic);
            DestroySafe(_lens);
            DestroySafe(_profile);

            _volumeObject = null;
            _volume = null;
            _vignette = null;
            _color = null;
            _chromatic = null;
            _lens = null;
            _profile = null;

            if (_cameraPatched && (object)_cameraData != null && !_cameraData.WasCollected && _cameraData != null)
            {
                _cameraData.renderPostProcessing = _savedPostProcessing;
                _cameraData.volumeLayerMask = _savedMask;
            }

            _cameraPatched = false;
            _cameraData = null;
        }

        /// <summary>Immediate reset (level unload / mod disabled).</summary>
        public void ResetNow()
        {
            _weight = 0f;
            _targetWeight = 0f;
            _pulse = 0f;
            Teardown();
        }

        private static void DestroySafe(Object obj)
        {
            if ((object)obj != null && !obj.WasCollected && obj != null)
                Object.Destroy(obj);
        }

        private static int LowestLayer(int mask)
        {
            for (int i = 0; i < 32; i++)
            {
                if ((mask & (1 << i)) != 0)
                    return i;
            }

            return -1;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (MathF.Abs(target - current) <= maxDelta)
                return target;

            return current + MathF.Sign(target - current) * maxDelta;
        }
    }
}
