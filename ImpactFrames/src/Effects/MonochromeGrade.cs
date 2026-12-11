using System;
using System.Collections.Generic;

using Il2CppInterop.Runtime;

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

using Object = UnityEngine.Object;

namespace ImpactFrames.Effects
{
    /// <summary>
    /// High-contrast black-and-white grade: a global URP volume with Color Adjustments (saturation -100,
    /// contrast boost). Its weight is animated by the director, so it can flash in with the frames and fade
    /// out afterwards. Post-processing is switched on for the player's camera only while the grade is visible,
    /// and the camera's previous settings are put back afterwards.
    ///
    /// Everything here touches URP types; callers wrap calls in try/catch and permanently fall back to
    /// "no grade" if the render pipeline API is not available.
    /// </summary>
    public sealed class MonochromeGrade
    {
        private GameObject _object;
        private Volume _volume;
        private VolumeProfile _profile;
        private ColorAdjustments _adjustments;

        private UniversalAdditionalCameraData _cameraData;
        private bool _previousPostProcessing;
        private int _previousMask;
        private bool _cameraPrepared;

        private float _weight;

        public bool IsValid => _object != null && !_object.WasCollected && _object && _volume != null && !_volume.WasCollected;

        public void Ensure()
        {
            if (IsValid && _adjustments != null && !_adjustments.WasCollected)
                return;

            DestroyObjects();

            _profile = ScriptableObject.CreateInstance(Il2CppType.Of<VolumeProfile>()).Cast<VolumeProfile>();
            _profile.name = "ImpactFrames Grade";
            _profile.hideFlags = HideFlags.DontUnloadUnusedAsset;

            _adjustments = ScriptableObject.CreateInstance(Il2CppType.Of<ColorAdjustments>()).Cast<ColorAdjustments>();
            _adjustments.name = "ImpactFrames Color Adjustments";
            _adjustments.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _adjustments.active = true;
            _adjustments.saturation.overrideState = true;
            _adjustments.saturation.value = -100f;
            _adjustments.contrast.overrideState = true;
            _adjustments.contrast.value = 0f;

            _profile.components.Add(_adjustments);
            _profile.isDirty = true;

            _object = new GameObject("ImpactFrames Grade");
            _object.SetActive(false);
            Object.DontDestroyOnLoad(_object);
            _object.hideFlags = HideFlags.DontUnloadUnusedAsset;

            _volume = _object.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 100000f;
            _volume.weight = 0f;
            _volume.sharedProfile = _profile;
        }

        /// <summary>Shows the grade at the given strength (0 hides it). Contrast is 0..1.</summary>
        public void Apply(float weight, float contrast, Camera camera)
        {
            weight = weight < 0f ? 0f : (weight > 1f ? 1f : weight);

            if (weight <= 0.001f)
            {
                Hide();
                return;
            }

            Ensure();

            if (!_cameraPrepared)
                PrepareCamera(camera);

            _adjustments.contrast.value = 100f * contrast;

            if (!_object.activeSelf)
                _object.SetActive(true);

            if (Math.Abs(_weight - weight) > 0.0005f)
            {
                _volume.weight = weight;
                _weight = weight;
            }
        }

        public void Hide()
        {
            if (IsValid && _object.activeSelf)
            {
                _volume.weight = 0f;
                _object.SetActive(false);
            }

            _weight = 0f;
            RestoreCamera();
        }

        public void Destroy()
        {
            Hide();
            DestroyObjects();
        }

        private void PrepareCamera(Camera camera)
        {
            _cameraPrepared = true;
            _cameraData = null;

            if (camera == null)
                return;

            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (data == null)
                return;

            _cameraData = data;
            _previousPostProcessing = ReadPostProcessing(data);
            _previousMask = ReadVolumeMask(data);

            // The volume has to live on a layer this camera's volume mask includes.
            int layer = LowestLayer(_previousMask);
            if (layer < 0)
            {
                layer = 0;
                TrySetVolumeMask(data, _previousMask | 1);
            }

            if (_object.layer != layer)
            {
                // Volumes register by layer when enabled; toggle so the new layer takes effect.
                bool wasActive = _object.activeSelf;
                _object.SetActive(false);
                _object.layer = layer;
                _object.SetActive(wasActive);
            }

            TrySetPostProcessing(data, true);
        }

        // Each URP camera-data accessor lives in its own method: if the game's interop
        // assembly lacks one of them, only that call fails (at JIT time) and is caught here.
        private static bool ReadPostProcessing(UniversalAdditionalCameraData data)
        {
            try { return GetPostProcessing(data); }
            catch (Exception e) { ImpactLog.Debug($"renderPostProcessing unavailable: {e.Message}"); return true; }
        }

        private static int ReadVolumeMask(UniversalAdditionalCameraData data)
        {
            try { return GetVolumeMask(data); }
            catch (Exception e) { ImpactLog.Debug($"volumeLayerMask unavailable: {e.Message}"); return -1; }
        }

        private static void TrySetPostProcessing(UniversalAdditionalCameraData data, bool value)
        {
            try { SetPostProcessing(data, value); }
            catch (Exception e) { ImpactLog.Debug($"Could not set renderPostProcessing: {e.Message}"); }
        }

        private static void TrySetVolumeMask(UniversalAdditionalCameraData data, int mask)
        {
            try { SetVolumeMask(data, mask); }
            catch (Exception e) { ImpactLog.Debug($"Could not set volumeLayerMask: {e.Message}"); }
        }

        private static bool GetPostProcessing(UniversalAdditionalCameraData data) => data.renderPostProcessing;

        private static void SetPostProcessing(UniversalAdditionalCameraData data, bool value) => data.renderPostProcessing = value;

        private static int GetVolumeMask(UniversalAdditionalCameraData data) => data.volumeLayerMask;

        private static void SetVolumeMask(UniversalAdditionalCameraData data, int mask) => data.volumeLayerMask = mask;

        private void RestoreCamera()
        {
            if (!_cameraPrepared)
                return;

            _cameraPrepared = false;

            var data = _cameraData;
            _cameraData = null;

            if (data == null || data.WasCollected || !data)
                return;

            TrySetPostProcessing(data, _previousPostProcessing);

            if (ReadVolumeMask(data) != _previousMask)
                TrySetVolumeMask(data, _previousMask);
        }

        private void DestroyObjects()
        {
            if (_object != null && !_object.WasCollected && _object)
                Object.Destroy(_object);

            if (_adjustments != null && !_adjustments.WasCollected && _adjustments)
                Object.Destroy(_adjustments);

            if (_profile != null && !_profile.WasCollected && _profile)
                Object.Destroy(_profile);

            _object = null;
            _volume = null;
            _adjustments = null;
            _profile = null;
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
    }
}
