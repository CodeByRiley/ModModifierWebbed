using System.Runtime.CompilerServices;
using UnityEngine;

namespace ModModWebbed.API {
    public enum ModifierRarity { Common, Uncommon, Rare }

    internal sealed class PerkRules {
        internal static readonly ConditionalWeakTable<Modifier, PerkRules> Registered = new();
        internal float Weight = 1;
        internal int MinWave, MaxWave = int.MaxValue;
        internal bool Unique;
        internal readonly Dictionary<string, int> Requires = new(StringComparer.Ordinal);
        internal readonly HashSet<string> Excludes = new(StringComparer.Ordinal);
        internal Func<SurvivalMode, bool> Condition;

        internal bool Allows(Modifier mod, SurvivalMode mode, Dictionary<string,int> levels) {
            if (Weight == 0 || mode.CurrentWave < MinWave || mode.CurrentWave > MaxWave ||
                (Unique && mod.levelInSurvival > 0)) return false;
            foreach (var pair in Requires)
                if (!levels.TryGetValue(pair.Key, out var level) || level < pair.Value) return false;
            foreach (var key in Excludes)
                if (levels.ContainsKey(key)) return false;
            try { return Condition == null || Condition(mode); }
            catch (Exception error) { Debug.LogException(error); return false; }
        }
    }

    public partial class ModifierBuilder {
        private PerkRules _rules;
        private PerkRules Rules {
            get { _ = Data; return _rules ??= new PerkRules(); }
        }
#region With Helpers
        public ModifierBuilder WithWeight(float weight) {
            if (!(weight >= 0) || float.IsInfinity(weight)) throw new ArgumentOutOfRangeException(nameof(weight));
            Rules.Weight = weight;
            return this;
        }

        public ModifierBuilder WithRarity(ModifierRarity rarity) => WithWeight(rarity switch {
            ModifierRarity.Common => 1f, ModifierRarity.Uncommon => 0.5f, ModifierRarity.Rare => 0.25f,
            _ => throw new ArgumentOutOfRangeException(nameof(rarity))
        });

        public ModifierBuilder WithMinimumWave(int wave) {
            if (wave < 0) throw new ArgumentOutOfRangeException(nameof(wave));
            Rules.MinWave = wave;
            return this;
        }

        public ModifierBuilder WithMaximumWave(int wave) {
            if (wave < 0) throw new ArgumentOutOfRangeException(nameof(wave));
            Rules.MaxWave = wave;
            return this;
        }

        public ModifierBuilder WithUnique(bool unique = true) {
            Rules.Unique = unique;
            return this;
        }

        public ModifierBuilder WithPrerequisite(string key, int level = 1) {
            ValidateKey(key);
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            Rules.Requires[key] = level;
            return this;
        }

        public ModifierBuilder WithIncompatibleModifier(string key) {
            ValidateKey(key);
            if (Data.key == key) throw new ArgumentException("A modifier cannot exclude itself.", nameof(key));
            Rules.Excludes.Add(key);
            return this;
        }

        public ModifierBuilder WithAvailability(Func<SurvivalMode,bool> condition) {
            Rules.Condition = condition ?? throw new ArgumentNullException(nameof(condition));
            return this;
        }
#endregion

        private Modifier CreateModifier() {
            if (_rules != null && _rules.MinWave > _rules.MaxWave)
                throw new InvalidOperationException("Minimum wave exceeds maximum wave.");
            var mod = new Modifier(Data);
            if (_rules != null) PerkRules.Registered.Add(mod, _rules);
            return mod;
        }
    }
}
