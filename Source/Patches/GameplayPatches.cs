using HarmonyLib;
using ModModWebbed.API;

namespace ModModWebbed {
    [HarmonyPatch(typeof(ModifierManager), nameof(ModifierManager.GetModLevel))]
    internal static class NativeLevelQuery {
        private static void Postfix(ModifierManager __instance, string __0, ref int __result) =>
            __result = ModifierRuntime.NativeLevel(__instance, __0, __result);
    }
}
