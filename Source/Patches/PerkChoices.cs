using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch]
    internal static class PerkChoices {
        private static MethodBase TargetMethod() =>
            AccessTools.EnumeratorMoveNext(AccessTools.DeclaredMethod(typeof(SurvivalMode), "CompleteWave"));

        // Only the paired draws leading into ShowPerkChoices share this count.
        // CompleteWave also draws a single map on the path with no perk offer.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
            var pickMods = AccessTools.DeclaredMethod(typeof(SurvivalMode), "GetRandomModifiers");
            var pickMaps = AccessTools.DeclaredMethod(typeof(SurvivalMode), "GetRandomLevels");
            var show = AccessTools.DeclaredMethod(typeof(SurvivalModeHud), "ShowPerkChoices");
            var effective = generator.DeclareLocal(typeof(int));
            var code = new List<CodeInstruction>(instructions);
            int candidates = code.FindIndex(i => i.Calls(AccessTools.Method(typeof(ModifierManager), "GetNonMaxedSurvivalMods")));
            int mods = code.FindIndex(i => i.Calls(pickMods));
            int offer = code.FindIndex(i => i.Calls(show));
            if (candidates < 0 || candidates >= mods || mods < 0 || offer <= mods || !code[offer - 1].Calls(pickMaps))
                throw new InvalidOperationException("Cannot locate the paired wave perk and map draws.");
            for (int i = 0; i < code.Count; ++i) {
                if (i == mods) {
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ModifierRuntime), nameof(ModifierRuntime.PerkCount)));
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Stloc, effective);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PerkOffers), nameof(PerkOffers.Draw)));
                    continue;
                } else if (i == offer - 1) {
                    yield return new CodeInstruction(OpCodes.Pop);
                    yield return new CodeInstruction(OpCodes.Ldloc, effective);
                }
                yield return code[i];
                if (i == candidates) {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PerkOffers), nameof(PerkOffers.Prepare)));
                }
            }
        }
    }
}
