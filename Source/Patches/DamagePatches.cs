using System.Reflection;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch]
    internal static class DamagePatches {
        private static IEnumerable<MethodBase> TargetMethods() {
            yield return AccessTools.DeclaredMethod(typeof(EnemyHealthSystem), "Damage");
            yield return AccessTools.DeclaredMethod(typeof(SpiderHealthSystem), "Damage");
        }

        private static bool Prefix(HealthSystem __instance, ref Vector3 __0, ref Vector3 __1, ref bool __2) =>
            ModifierRuntime.AllowDamage(__instance, ref __0, ref __1, ref __2);
    }
}
