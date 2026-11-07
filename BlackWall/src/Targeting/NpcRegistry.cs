using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using BlackWall.Core;
using BlackWall.Util;

using Il2CppInterop.Runtime.InteropTypes;

using UnityEngine;

using Object = UnityEngine.Object;

namespace BlackWall.Targeting
{
    /// <summary>
    /// Keeps a list of the NPCs (SLZ AIBrains) in the level and their ragdoll rigidbodies.
    /// Rescans about once a second while BlackWall is armed; nothing runs while it's off.
    /// </summary>
    internal static class NpcRegistry
    {
        private const float RefreshInterval = 1f;
        private const float AliveCheckInterval = 0.2f;
        private const int MaxSamples = 6;
        private const int MaxBodiesForParentFallback = 60;

        private static readonly List<NpcEntry> _entries = new List<NpcEntry>();
        private static readonly Dictionary<IntPtr, NpcEntry> _byBrain = new Dictionary<IntPtr, NpcEntry>();
        private static readonly Dictionary<IntPtr, NpcEntry> _byBody = new Dictionary<IntPtr, NpcEntry>();
        private static readonly HashSet<IntPtr> _seen = new HashSet<IntPtr>();

        private static Type _brainType;
        private static Type _puppetType;
        private static bool _searchedPuppetType;
        private static Il2CppSystem.Type _brainIl2CppType;
        private static bool _searchedType;

        private static Func<IEnumerable<object>> _findAll;
        private static MethodInfo _getBodiesMethod;
        private static bool _getBodiesHasArg;

        private static float _nextRefresh;

        public static IReadOnlyList<NpcEntry> Entries => _entries;

        public static bool Available => ResolveBrainType() != null;

        public static void Clear()
        {
            _entries.Clear();
            _byBrain.Clear();
            _byBody.Clear();
            _nextRefresh = 0f;
        }

        public static void Tick(float now, bool force = false)
        {
            if (!force && now < _nextRefresh)
                return;

            _nextRefresh = now + RefreshInterval;
            Refresh();
        }

        private static Type ResolveBrainType()
        {
            if (_searchedType)
                return _brainType;

            _searchedType = true;
            _brainType = Reflect.FindType("Il2CppSLZ.Marrow.AI.AIBrain", "AIBrain");

            if (_brainType == null)
            {
                Log.Error("BlackWall: SLZ AIBrain type not found; NPC targeting is unavailable.");
                return null;
            }

            _brainIl2CppType = Reflect.Il2CppTypeOf(_brainType);
            Log.Msg($"BlackWall: NPC type is {_brainType.FullName}.");
            return _brainType;
        }

        private static void Refresh()
        {
            if (ResolveBrainType() == null)
                return;

            _seen.Clear();

            foreach (object raw in FindAllBrains())
            {
                if (raw is not Il2CppObjectBase native)
                    continue;

                IntPtr ptr = native.Pointer;
                if (ptr == IntPtr.Zero || !_seen.Add(ptr))
                    continue;

                if (_byBrain.TryGetValue(ptr, out NpcEntry existing))
                {
                    if (existing.Bodies.Length == 0)
                        CollectBodies(existing);
                    continue;
                }

                object brain = Reflect.Wrap(_brainType, native);
                if (brain is not Component component)
                    continue;

                var entry = new NpcEntry
                {
                    Brain = brain,
                    BrainComponent = component,
                    Pointer = ptr,
                };

                entry.PuppetMaster = ResolvePuppetMaster(entry);

                CollectBodies(entry);

                _entries.Add(entry);
                _byBrain[ptr] = entry;
            }

            // Drop NPCs that were destroyed or despawned since the last scan.
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                NpcEntry e = _entries[i];
                if (_seen.Contains(e.Pointer) && !e.IsDestroyed)
                    continue;

                if (e.PendingHit)
                    continue; // keep it until its beam lands

                Remove(i);
            }
        }

        private static void Remove(int index)
        {
            NpcEntry e = _entries[index];
            _entries.RemoveAt(index);
            _byBrain.Remove(e.Pointer);

            foreach (var rb in e.Bodies)
            {
                if (rb != null && _byBody.TryGetValue(rb.Pointer, out var owner) && owner == e)
                    _byBody.Remove(rb.Pointer);
            }
        }

        /// <summary>
        /// All active AIBrains. Unity's FindObjectsOfType family is called by reflection because its exact array return
        /// type differs between Unity versions / interop generations; any IEnumerable result works.
        /// </summary>
        private static IEnumerable<object> FindAllBrains()
        {
            if (_findAll == null)
                _findAll = BuildFindAll();

            if (_findAll == null)
                return Array.Empty<object>();

            try
            {
                return _findAll().ToList();
            }
            catch (Exception e)
            {
                Log.ErrorOnce("find-npcs", e);
                return Array.Empty<object>();
            }
        }

        private static Func<IEnumerable<object>> BuildFindAll()
        {
            MethodInfo[] methods = typeof(Object).GetMethods(BindingFlags.Public | BindingFlags.Static);

            // FindObjectsOfType(Il2CppSystem.Type)
            MethodInfo byType = methods.FirstOrDefault(m => m.Name == "FindObjectsOfType" && !m.IsGenericMethodDefinition
                && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Il2CppSystem.Type));
            if (byType != null && _brainIl2CppType != null)
            {
                Log.Msg("BlackWall: finding NPCs with Object.FindObjectsOfType(Type).");
                return () => Reflect.Enumerate(byType.Invoke(null, new object[] { _brainIl2CppType }));
            }

            // FindObjectsOfType<T>()
            MethodInfo generic = methods.FirstOrDefault(m => m.Name == "FindObjectsOfType" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
            if (generic != null)
            {
                MethodInfo closed = generic.MakeGenericMethod(_brainType);
                Log.Msg("BlackWall: finding NPCs with Object.FindObjectsOfType<T>().");
                return () => Reflect.Enumerate(closed.Invoke(null, null));
            }

            // FindObjectsByType(Il2CppSystem.Type, FindObjectsSortMode) on newer Unity
            MethodInfo byType2 = methods.FirstOrDefault(m => m.Name == "FindObjectsByType" && !m.IsGenericMethodDefinition
                && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == typeof(Il2CppSystem.Type));
            if (byType2 != null && _brainIl2CppType != null)
            {
                object noSort = Enum.ToObject(byType2.GetParameters()[1].ParameterType, 0);
                Log.Msg("BlackWall: finding NPCs with Object.FindObjectsByType(Type, None).");
                return () => Reflect.Enumerate(byType2.Invoke(null, new object[] { _brainIl2CppType, noSort }));
            }

            Log.Error("BlackWall: no usable FindObjectsOfType overload; NPC targeting is unavailable.");
            return null;
        }

        /// <summary>The NPC's PuppetMaster: the brain's field if exposed, otherwise searched for in the NPC hierarchy.</summary>
        private static object ResolvePuppetMaster(NpcEntry e)
        {
            foreach (string name in new[] { "puppetMaster", "_puppetMaster", "puppet" })
            {
                object pm = Reflect.Get(e.Brain, name);
                if (pm != null)
                    return pm;
            }

            if (!_searchedPuppetType)
            {
                _searchedPuppetType = true;
                _puppetType = Reflect.FindType("Il2CppSLZ.Marrow.PuppetMasta.PuppetMaster", "PuppetMaster");
            }

            if (_puppetType == null)
                return null;

            Transform t = e.BrainComponent.transform;
            object found = FindInChildren(t, _puppetType) ?? (t.parent != null ? FindInChildren(t.parent, _puppetType) : null);

            if (found == null)
                Log.WarnOnce("no-puppet", "BlackWall: an NPC has no PuppetMaster; its health component will be used to defeat it.");

            return found;
        }

        private static object FindInChildren(Transform root, Type componentType)
        {
            try
            {
                MethodInfo generic = typeof(Component).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == "GetComponentInChildren" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
                return generic?.MakeGenericMethod(componentType).Invoke(root, null);
            }
            catch
            {
                return null;
            }
        }

        private static void CollectBodies(NpcEntry e)
        {
            Transform brainT = e.BrainComponent.transform;
            Transform puppetParent = (e.PuppetMaster as Component)?.transform?.parent;

            // The ragdoll is usually under the NPC root next to (or under) the brain. Try the tightest root first.
            Rigidbody[] bodies = GetBodies(brainT);
            GameObject eraseRoot = brainT.gameObject;

            if (bodies.Length == 0 && puppetParent != null)
            {
                bodies = GetBodies(puppetParent);
                eraseRoot = puppetParent.gameObject;
            }

            if (bodies.Length == 0 && brainT.parent != null)
            {
                Rigidbody[] parentBodies = GetBodies(brainT.parent);
                if (parentBodies.Length <= MaxBodiesForParentFallback)
                {
                    bodies = parentBodies;
                    eraseRoot = brainT.parent.gameObject;
                }
            }

            // Never steal bodies already owned by another NPC.
            var owned = new List<Rigidbody>(bodies.Length);
            foreach (var rb in bodies)
            {
                if (rb == null)
                    continue;

                if (_byBody.TryGetValue(rb.Pointer, out var owner) && owner != e && !owner.IsDestroyed)
                    continue;

                owned.Add(rb);
                _byBody[rb.Pointer] = e;
            }

            e.Bodies = owned.ToArray();
            e.EraseRoot = eraseRoot;

            int sampleCount = Math.Min(MaxSamples, e.Bodies.Length);
            e.Samples = new Rigidbody[sampleCount];
            for (int i = 0; i < sampleCount; i++)
                e.Samples[i] = e.Bodies[i * e.Bodies.Length / sampleCount];
        }

        private static Rigidbody[] GetBodies(Transform root)
        {
            if (root == null)
                return Array.Empty<Rigidbody>();

            if (_getBodiesMethod == null)
            {
                MethodInfo[] candidates = typeof(Component).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.Name == "GetComponentsInChildren" && m.IsGenericMethodDefinition).ToArray();

                MethodInfo m0 = candidates.FirstOrDefault(m => m.GetParameters().Length == 0);
                MethodInfo m1 = candidates.FirstOrDefault(m => m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(bool));

                if (m1 != null)
                {
                    _getBodiesMethod = m1.MakeGenericMethod(typeof(Rigidbody));
                    _getBodiesHasArg = true;
                }
                else if (m0 != null)
                {
                    _getBodiesMethod = m0.MakeGenericMethod(typeof(Rigidbody));
                }
                else
                {
                    Log.ErrorOnce("bodies", new MissingMethodException("Component", "GetComponentsInChildren<T>"));
                    return Array.Empty<Rigidbody>();
                }
            }

            try
            {
                object result = _getBodiesHasArg
                    ? _getBodiesMethod.Invoke(root, new object[] { false })
                    : _getBodiesMethod.Invoke(root, null);

                return Reflect.Enumerate(result).OfType<Rigidbody>().ToArray();
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("bodies-invoke", ex);
                return Array.Empty<Rigidbody>();
            }
        }

        public static NpcEntry FromRigidbody(Rigidbody rb)
        {
            if (rb == null)
                return null;

            return _byBody.TryGetValue(rb.Pointer, out var e) ? e : null;
        }

        /// <summary>World-space aim point of an NPC (average of a few ragdoll bodies, so it follows the body when it falls).</summary>
        public static Vector3 Center(NpcEntry e)
        {
            int count = 0;
            float x = 0f, y = 0f, z = 0f;

            foreach (var rb in e.Samples)
            {
                if (rb == null || rb.WasCollected)
                    continue;

                Vector3 p = rb.position;
                x += p.x;
                y += p.y;
                z += p.z;
                count++;
            }

            if (count > 0)
                return V.Make(x / count, y / count, z / count);

            if (!e.IsDestroyed)
                return V.Add(e.BrainComponent.transform.position, V.Up, 1f);

            return V.Zero;
        }

        public static bool IsAlive(NpcEntry e, float now)
        {
            if (now < e.NextAliveCheck)
                return e.CachedAlive;

            e.NextAliveCheck = now + AliveCheckInterval;
            e.CachedAlive = NpcKiller.ReadAlive(e, now);
            return e.CachedAlive;
        }

        /// <summary>Forces the next <see cref="IsAlive"/> call to re-read the NPC's state.</summary>
        public static void Invalidate(NpcEntry e) => e.NextAliveCheck = 0f;

        public static bool Contains(NpcEntry e) => e != null && _byBrain.TryGetValue(e.Pointer, out var found) && found == e;

        /// <summary>Is this transform part of a known NPC? (Used by line-of-sight checks.)</summary>
        public static bool Owns(NpcEntry e, Rigidbody rb) => rb != null && _byBody.TryGetValue(rb.Pointer, out var owner) && owner == e;

        internal static bool PlayerOwns(Transform t) => PlayerRefs.IsPlayer(t);
    }
}
