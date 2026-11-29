using UnityEngine;
using ModModWebbed.API.Utilities;

namespace ModModWebbed.API {
    // One component owns the additions to one live native manager. Unity drives cleanup and reconciliation.
    internal sealed class ModifierRuntime : MonoBehaviour {
        internal static bool Available;
        internal static int NetworkTransitions;
        internal static ModifierRuntime Current;
        private ModifierManager _manager;
        private bool _closed;
        private bool _dispatching;
        private bool _sessionEnded;

        internal void SessionStarted(SurvivalMode mode) {
            _sessionEnded = false;
            NotifyActive<ISurvivalSessionLifecycle, SurvivalMode>(mode,
                (effect, session, level) => effect.OnSessionStarted(session, level));
        }

        internal void SessionEnding(SurvivalMode mode) {
            if (_sessionEnded || !InActiveWave()) return;
            _sessionEnded = true;
            NotifyActive<ISurvivalSessionLifecycle, SurvivalMode>(mode,
                (effect, session, level) => effect.OnSessionEnded(session, level));
        }
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Queue<Change> _pending = new Queue<Change>();

        private sealed class Entry {
            internal Modifier Mod;
            internal Action<Modifier, GameMode, int, int> Notify;
            internal IModifierBehaviour Behaviour;
            internal int Wave;
            internal int Versus;
            internal int ActiveLevel;
        }

        private struct Change {
            internal Entry Entry;
            internal GameMode Mode;
            internal int OldLevel;
            internal int NewLevel;
            internal bool Lifecycle;
        }

        internal static ModifierRuntime ForRegistration(ModifierData data) {
            var manager = ModifierManager.instance;
            if (!Available || manager == null || ModifierBindings.Instances(manager) == null)
                throw new InvalidOperationException("Register after Silk initialization and ModifierManager.Awake.");
            if (NetworkTransitions != 0 || !ModifierBindings.IsLocalSession ||
                ModifierBindings.PreviousState(manager) != null)
                throw new InvalidOperationException(
                    "Custom modifiers require an offline or local-only host with no pending network restore.");
            if (data.versus || data.mapEditor || data.customTiers)
                throw new NotSupportedException(
                    "Custom registration supports wave modifiers only. Profiles, maps and tiers use built-in serialization IDs.");
            if (!data.survival)
                throw new InvalidOperationException("Enable survival before registering a wave modifier.");
            if (manager.GetModId(data.key) >= 0 ||
                ModifierBindings.Definitions(manager).Exists(def => def.key == data.key))
                throw new InvalidOperationException($"Modifier '{data.key}' already exists.");

            if (Current != null && Current._manager != manager)
                Current.Close();
            if (Current == null) {
                Current = manager.gameObject.AddComponent<ModifierRuntime>();
                Current._manager = manager;
            }

            return Current;
        }

        internal void Add(Modifier mod, Action<Modifier, GameMode, int, int> notify, IModifierBehaviour behaviour) {
            var definitions = ModifierBindings.Definitions(_manager);
            var instances = ModifierBindings.Instances(_manager);
            var entry = new Entry { Mod = mod, Notify = notify, Behaviour = behaviour };
            definitions.Add(mod.data);
            try {
                instances.Add(mod);
                _entries.Add(entry);
            }
            catch {
                instances.Remove(mod);
                definitions.Remove(mod.data);
                throw;
            }
        }

        internal static void Observe(ModifierManager manager) {
            if (!ReferenceEquals(Current, null) && ReferenceEquals(Current._manager, manager))
                Current.Capture();
        }

        internal bool InActiveWave() {
            return !_closed && ReferenceEquals(_manager, ModifierManager.instance)
                            && SurvivalMode.instance != null && SurvivalMode.instance.GameModeActive()
                            && (VersusMode.instance == null || !VersusMode.instance.GameModeActive());
        }

        private bool _readingNativeLevel;

        internal static int NativeLevel(ModifierManager manager, string key, int result) {
            var scope = Current;
            if (ReferenceEquals(scope, null) || !ReferenceEquals(scope._manager, manager)
                                             || scope._readingNativeLevel || !scope.InActiveWave())
                return result;

            scope._readingNativeLevel = true;
            try {
                int count = scope._entries.Count;
                for (int i = 0; i < count && !scope._closed; ++i) {
                    var entry = scope._entries[i];
                    int level = entry.Mod.levelInSurvival;
                    if (level <= 0 || !(entry.Behaviour is INativeLevelModifier effect))
                        continue;
                    try {
                        result = Math.Max(0, effect.ModifyNativeLevel(key, result, level));
                    }
                    catch (Exception error) {
                        Debug.LogException(error);
                    }
                }

                return result;
            }
            finally {
                scope._readingNativeLevel = false;
            }
        }

        internal static bool HasActive<T>() where T : IModifierBehaviour {
            var scope = Current;
            if (ReferenceEquals(scope, null) || !scope.InActiveWave()) return false;
            foreach (var entry in scope._entries)
                if (entry.Mod.levelInSurvival > 0 && entry.Behaviour is T) return true;
            return false;
        }

        internal static float MovementValue(float value, SpiderController spider,
                                            Func<IMovementModifier, SpiderController, float, int, float> apply,
                                            bool positive = false) {
            return Transform(value, spider, apply, positive);
        }

        internal static float Transform<TBehaviour, TContext>(float value, TContext context,
                                                              Func<TBehaviour, TContext, float, int, float> apply,
                                                              bool positive = false)
            where TBehaviour : IModifierBehaviour {
            var scope = Current;
            if (ReferenceEquals(scope, null) || !scope.InActiveWave())
                return value;
            int count = scope._entries.Count;
            for (int i = 0; i < count && !scope._closed; ++i) {
                var entry = scope._entries[i];
                int level = entry.Mod.levelInSurvival;
                if (level <= 0 || !(entry.Behaviour is TBehaviour behaviour))
                    continue;
                try {
                    float next = apply(behaviour, context, value, level);
                    if (next >= 0 && (!positive || next > 0) && !float.IsInfinity(next))
                        value = next;
                }
                catch (Exception error) {
                    Debug.LogException(error);
                }
            }

            return value;
        }

        internal static int PerkCount(int count) {
            var scope = Current;
            if (ReferenceEquals(scope, null) || !scope.InActiveWave())
                return count;
            int entries = scope._entries.Count;
            for (int i = 0; i < entries && !scope._closed; ++i) {
                var entry = scope._entries[i];
                if (entry.Mod.levelInSurvival <= 0 || !(entry.Behaviour is IPerkChoiceModifier effect))
                    continue;
                try {
                    // The HUD scales each card by 1.45 - 0.15 * count.
                    count = Math.Max(1, Math.Min(9, effect.ModifyChoiceCount(count, entry.Mod.levelInSurvival)));
                }
                catch (Exception error) {
                    Debug.LogException(error);
                }
            }

            return count;
        }

        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        internal static bool AllowDamage(HealthSystem target, Component source, bool shielded, bool immune, ref Vector3 force, ref Vector3 point, ref bool stun) {
            var scope = Current;
            if (ReferenceEquals(scope, null) || !scope.InActiveWave())
                return true;
            int count = scope._entries.Count;
            for (int i = 0; i < count && !scope._closed; ++i) {
                var entry = scope._entries[i];
                int level = entry.Mod.levelInSurvival;
                if (level <= 0)
                    continue;
                try {
                    if (entry.Behaviour is IDamageModifier contextual) {
                        var context = new DamageContext { Force = force, Point = point, Stun = stun,
                            Source = source, Shielded = shielded, Immune = immune };
                        contextual.ModifyDamage(target, context, level);
                        if (context.Cancelled)
                            return false;
                        if (Finite(context.Force)) force = context.Force;
                        if (Finite(context.Point)) point = context.Point;
                        stun = context.Stun;
                    }
                }
                catch (Exception error) {
                    Debug.LogException(error);
                }
            }

            return true;
        }

        private void LateUpdate() {
            Capture();
            Dispatch();
        }

        internal static void NotifyActive<T, TArg>(TArg argument, Action<T, TArg, int> callback)
            where T : IModifierBehaviour {
            var scope = Current;
            if (ReferenceEquals(scope, null) || !scope.InActiveWave()) return;
            scope.Capture();
            scope.Dispatch();
            int count = scope._entries.Count;
            for (int i = 0; i < count && !scope._closed; ++i) {
                var entry = scope._entries[i];
                int level = entry.Mod.levelInSurvival;
                if (level <= 0 || !(entry.Behaviour is T behaviour)) continue;
                try { callback(behaviour, argument, level); }
                catch (Exception error) { Debug.LogException(error); }
            }
        }

        private void Capture() {
            if (_closed)
                return;
            bool active = InActiveWave();
            foreach (var entry in _entries) {
                if (entry.Behaviour is IModifierLifecycle)
                    Record(entry, GameMode.Wave, ref entry.ActiveLevel, active ? entry.Mod.levelInSurvival : 0, true);
                if (entry.Notify == null)
                    continue;
                Record(entry, GameMode.Wave, ref entry.Wave, entry.Mod.levelInSurvival);
                Record(entry, GameMode.Versus, ref entry.Versus, entry.Mod.levelInVersus);
            }
        }

        private void Record(Entry entry, GameMode mode, ref int previous, int level, bool lifecycle = false) {
            if (previous == level)
                return;
            _pending.Enqueue(new Change { Entry = entry, Mode = mode, OldLevel = previous, NewLevel = level, Lifecycle = lifecycle });
            previous = level;
        }

        private void Dispatch() {
            if (_dispatching)
                return;
            _dispatching = true;
            try {
                int remaining = _pending.Count;
                while (_pending.Count > 0 && (_closed || remaining-- > 0)) {
                    var change = _pending.Dequeue();
                    try {
                        if (change.Lifecycle) {
                            var behaviour = (IModifierLifecycle)change.Entry.Behaviour;
                            if (change.OldLevel == 0) {
                                try { behaviour.OnEnabled(change.NewLevel); }
                                catch (Exception error) { Debug.LogException(error); }
                            }
                            try { behaviour.OnLevelChanged(change.OldLevel, change.NewLevel); }
                            finally { if (change.NewLevel == 0) behaviour.OnDisabled(); }
                        } else {
                            change.Entry.Notify(change.Entry.Mod, change.Mode, change.OldLevel, change.NewLevel);
                        }
                    }
                    catch (Exception error) {
                        Debug.LogException(error);
                    }
                }
            }
            finally {
                _dispatching = false;
            }
        }

        private void OnDestroy() => Detach();

        internal void Close() {
            Detach();
            if (this != null)
                Destroy(this);
        }

        private void Detach() {
            if (_closed)
                return;
            SessionEnding(SurvivalMode.instance);
            if (_closed) return; // A session observer can trigger its own network transition.
            _closed = true;
            foreach (var entry in _entries) {
                var mod = entry.Mod;
                if (entry.Behaviour is IModifierLifecycle)
                    Record(entry, GameMode.Wave, ref entry.ActiveLevel, 0, true);
                ModifierBindings.Instances(_manager).Remove(mod);
                ModifierBindings.Definitions(_manager).Remove(mod.data);
                if (entry.Notify != null) {
                    Record(entry, GameMode.Wave, ref entry.Wave, mod.levelInSurvival);
                    Record(entry, GameMode.Versus, ref entry.Versus, mod.levelInVersus);
                    Record(entry, GameMode.Wave, ref entry.Wave, 0);
                    Record(entry, GameMode.Versus, ref entry.Versus, 0);
                }

                mod.levelInSurvival = mod.levelInVersus = 0;
                // UI cards may still hold this definition until Unity releases unused assets.
            }

            _entries.Clear();
            if (ReferenceEquals(Current, this)) {
                Current = null;
            }

            Dispatch();
        }
    }
}