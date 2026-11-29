using HarmonyLib;
using ModModWebbed.API;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch(typeof(ModifierManager), "Awake")]
    internal static class ModifierManagerPatches {
        private static void Postfix(ModifierManager __instance) {
            ModifierRegistry.RegisterAll(__instance);
        }
    }
}