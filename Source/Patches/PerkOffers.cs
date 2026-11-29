using System.Runtime.CompilerServices;
using HarmonyLib;
using ModModWebbed.API;

namespace ModModWebbed.Source.Patches {
    internal static class PerkOffers {
        private sealed class Offer {
            internal ModifierRuntime Owner;
            internal readonly List<Modifier> Candidates = new();
            internal bool Weighted;
        }

        private static readonly ConditionalWeakTable<object, Offer> Offers = new();
        private static readonly Func<SurvivalMode, int, List<Modifier>> NativeDraw =
            AccessTools.MethodDelegate<Func<SurvivalMode, int, List<Modifier>>>(
                AccessTools.DeclaredMethod(typeof(SurvivalMode), "GetRandomModifiers"));

        // CompleteWave yields before opening the offer. Keep its eligibility decision
        // with that coroutine so the availability branch and its eventual draw agree.
        internal static List<Modifier> Prepare(List<Modifier> candidates, object coroutine) {
            var scope = ModifierRuntime.Current;
            if (!scope || !scope.InActiveWave()) return candidates;
            var all = ModifierBindings.Instances(ModifierManager.instance);
            if (!all.Exists(mod => PerkRules.Registered.TryGetValue(mod, out _))) return candidates;
            var levels = new Dictionary<string,int>(StringComparer.Ordinal);
            var excluded = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mod in all) {
                if (mod.levelInSurvival <= 0) continue;
                levels[mod.data.key] = mod.levelInSurvival;
                if (PerkRules.Registered.TryGetValue(mod, out var active))
                    excluded.UnionWith(active.Excludes);
            }
            var offer = new Offer { Owner = scope };
            foreach (var mod in candidates) {
                if (excluded.Contains(mod.data.key)) continue;
                if (PerkRules.Registered.TryGetValue(mod, out var rules)) {
                    if (!rules.Allows(mod, SurvivalMode.instance, levels)) continue;
                    offer.Weighted |= rules.Weight != 1f;
                }
                offer.Candidates.Add(mod);
            }
            Offers.Remove(coroutine);
            if (offer.Candidates.Count > 0) Offers.Add(coroutine, offer);
            return offer.Candidates;
        }

        private static double Weight(Modifier mod) =>
            PerkRules.Registered.TryGetValue(mod, out var rules) ? rules.Weight : 1d;

        private static Modifier Pick(List<Modifier> candidates, double total) {
            double remaining = UnityEngine.Random.value * total;
            foreach (var mod in candidates) {
                remaining -= Weight(mod);
                if (remaining < 0) return mod;
            }
            return candidates[candidates.Count - 1];
        }

        internal static List<Modifier> Draw(SurvivalMode mode, int count, object coroutine) {
            if (!Offers.TryGetValue(coroutine, out var offer)) return NativeDraw(mode, count);
            Offers.Remove(coroutine);
            if (!ReferenceEquals(offer.Owner, ModifierRuntime.Current)) return NativeDraw(mode, count);
            if (!offer.Weighted) return SelectionHelper.PickRandomModifiers(count, offer.Candidates);
            double total = offer.Candidates.Sum(Weight);
            var result = new List<Modifier>(count);
            for (int i = 0; i < count; ++i) {
                var next = Pick(offer.Candidates, total);
                // SpiderHeck retries a duplicate once and always fills every card.
                if (result.Contains(next)) next = Pick(offer.Candidates, total);
                result.Add(next);
            }
            return result;
        }
    }
}
