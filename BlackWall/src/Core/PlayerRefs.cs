using System;
using System.Reflection;

using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Core
{
    /// <summary>
    /// The local player's rig, read from BoneLib.Player every frame.
    /// BoneLib.Player's properties are typed with SLZ classes (RigManager, Hand, BaseController); reading them through
    /// reflection and holding them as plain Unity components keeps this DLL independent of where SLZ puts those classes.
    /// </summary>
    internal static class PlayerRefs
    {
        private static Type _playerType;
        private static PropertyInfo _rigManager;
        private static PropertyInfo _rightHand;
        private static PropertyInfo _rightController;
        private static PropertyInfo _head;
        private static MethodInfo _getObjectInHand;
        private static readonly object[] _handArg = new object[1];
        private static bool _initialized;

        public static Component RigManager { get; private set; }

        /// <summary>The physics hand (SLZ Hand). Used for the hand's world position.</summary>
        public static Component RightHand { get; private set; }

        /// <summary>The tracked controller (SLZ BaseController). Used for aiming and trigger input.</summary>
        public static Component RightController { get; private set; }

        public static Transform Head { get; private set; }

        public static bool IsValid { get; private set; }

        public static void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;

            _playerType = typeof(BoneLib.Hooking).Assembly.GetType("BoneLib.Player");
            if (_playerType == null)
            {
                Log.Error("BlackWall: BoneLib.Player was not found. Is BoneLib 3.x installed?");
                return;
            }

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
            _rigManager = _playerType.GetProperty("RigManager", flags);
            _rightHand = _playerType.GetProperty("RightHand", flags);
            _rightController = _playerType.GetProperty("RightController", flags);
            _head = _playerType.GetProperty("Head", flags);
            _getObjectInHand = _playerType.GetMethod("GetObjectInHand", flags);

            if (_rigManager == null || _rightHand == null || _rightController == null || _head == null)
                Log.Error("BlackWall: this BoneLib version is missing Player.RigManager/RightHand/RightController/Head.");
        }

        /// <summary>Refreshes the references. Cheap: four managed static property reads.</summary>
        public static bool Refresh()
        {
            Initialize();

            RigManager = Read(_rigManager) as Component;
            RightHand = Read(_rightHand) as Component;
            RightController = Read(_rightController) as Component;
            Head = Read(_head) as Transform;

            // Unity-null checks: the wrappers survive a level unload but their native objects don't.
            IsValid = RigManager != null && RightHand != null && RightController != null && Head != null
                && !RigManager.WasCollected && !RightHand.WasCollected && !RightController.WasCollected && !Head.WasCollected;

            return IsValid;
        }

        private static object Read(PropertyInfo property)
        {
            if (property == null)
                return null;

            try
            {
                return property.GetValue(null);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>True if the right hand is holding something (a gun, a prop...). The trigger belongs to that object then.</summary>
        public static bool RightHandIsHolding()
        {
            if (_getObjectInHand == null || RightHand == null)
                return false;

            try
            {
                _handArg[0] = RightHand;
                var held = _getObjectInHand.Invoke(null, _handArg) as GameObject;
                return held != null;
            }
            catch
            {
                return false;
            }
            finally
            {
                _handArg[0] = null;
            }
        }

        /// <summary>True if <paramref name="t"/> is part of the local player's rig.</summary>
        public static bool IsPlayer(Transform t)
        {
            if (t == null || RigManager == null)
                return false;

            try
            {
                return t.IsChildOf(RigManager.transform);
            }
            catch
            {
                return false;
            }
        }
    }
}
