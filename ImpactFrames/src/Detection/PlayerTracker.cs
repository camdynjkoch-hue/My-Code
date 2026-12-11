using System;

using BoneLib;

using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.AI;

using UnityEngine;

namespace ImpactFrames.Detection
{
    /// <summary>
    /// Keeps references to the local player's rig and samples each hand's physical speed every physics step,
    /// so a punch can be judged by how fast the fist was moving just before contact (the collision itself
    /// already slows the hand down by the time the attack is reported).
    /// </summary>
    public static class PlayerTracker
    {
        /// <summary>How far back the peak hand speed is taken from (real seconds).</summary>
        public const float SpeedWindow = 0.12f;

        public sealed class HandState
        {
            private const int Capacity = 16;

            private readonly float[] _speeds = new float[Capacity];
            private readonly float[] _times = new float[Capacity];
            private int _head;
            private int _count;

            public Hand Hand;

            /// <summary>Set after this hand triggers a punch; cleared once the hand slows down, so one swing triggers once.</summary>
            public bool Spent;

            public void Clear()
            {
                _head = 0;
                _count = 0;
                Spent = false;
            }

            public void Add(float time, float speed)
            {
                _times[_head] = time;
                _speeds[_head] = speed;
                _head = (_head + 1) % Capacity;
                if (_count < Capacity)
                    _count++;
            }

            public float Latest
            {
                get
                {
                    if (_count == 0)
                        return 0f;

                    return _speeds[(_head - 1 + Capacity) % Capacity];
                }
            }

            public float Peak(float now, float window)
            {
                float peak = 0f;

                for (int i = 0; i < _count; i++)
                {
                    int index = (_head - 1 - i + Capacity) % Capacity;

                    if (now - _times[index] > window)
                        break;

                    if (_speeds[index] > peak)
                        peak = _speeds[index];
                }

                return peak;
            }
        }

        public static readonly HandState Left = new HandState();
        public static readonly HandState Right = new HandState();

        public static RigManager Rig { get; private set; }

        public static TriggerRefProxy Proxy { get; private set; }

        public static bool HasRig => Rig != null && !Rig.WasCollected && Rig;

        public static void Reset()
        {
            Rig = null;
            Proxy = null;
            Left.Hand = null;
            Right.Hand = null;
            Left.Clear();
            Right.Clear();
        }

        /// <summary>Re-acquires the rig if it changed (level load, respawn). Cheap when nothing changed.</summary>
        public static bool Refresh()
        {
            RigManager current;

            try
            {
                current = Player.RigManager;
            }
            catch
            {
                current = null;
            }

            if (current == null || current.WasCollected || !current)
            {
                if (Rig != null)
                    Reset();

                return false;
            }

            if (Rig != null && !Rig.WasCollected && current.Pointer == Rig.Pointer && Proxy != null && Left.Hand != null)
                return true;

            Reset();
            Rig = current;

            try
            {
                Proxy = current.GetComponentInChildren<TriggerRefProxy>(true);
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"Could not find the player's TriggerRefProxy: {e.Message}");
            }

            try
            {
                var physicsRig = current.physicsRig;
                Left.Hand = physicsRig.leftHand;
                Right.Hand = physicsRig.rightHand;
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"Could not find the player's hands: {e.Message}");
            }

            return true;
        }

        /// <summary>Called every physics step.</summary>
        public static void Sample()
        {
            if (!HasRig)
                return;

            float now = Time.unscaledTime;
            SampleHand(Left, now);
            SampleHand(Right, now);
        }

        private static void SampleHand(HandState state, float now)
        {
            var hand = state.Hand;
            if (hand == null || hand.WasCollected)
                return;

            var rb = hand.rb;
            if (rb == null)
                return;

            Vector3 v = rb.velocity;
            float speed = MathF.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
            if (float.IsNaN(speed) || float.IsInfinity(speed))
                speed = 0f;

            state.Add(now, speed);

            // Re-arm once the fist has clearly slowed down after a punch.
            if (state.Spent && speed < Settings.ImpactSettings.PunchThreshold * 0.45f)
                state.Spent = false;
        }

        public static bool IsLocalProxy(TriggerRefProxy proxy)
        {
            if (proxy == null || Proxy == null)
                return false;

            return proxy.Pointer == Proxy.Pointer;
        }

        public static bool IsLocalHand(Hand hand)
        {
            if (hand == null)
                return false;

            return (Left.Hand != null && hand.Pointer == Left.Hand.Pointer)
                || (Right.Hand != null && hand.Pointer == Right.Hand.Pointer);
        }

        public static Vector3 HandPosition(HandState state)
        {
            return state.Hand.transform.position;
        }

        public static bool IsHoldingSomething(HandState state)
        {
            try
            {
                return state.Hand.HasAttachedObject();
            }
            catch
            {
                return false;
            }
        }
    }
}
