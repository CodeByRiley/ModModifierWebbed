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

        private static readonly AccessTools.FieldRef<SpiderHealthSystem, float> PlayerImmuneTill =
            AccessTools.FieldRefAccess<SpiderHealthSystem, float>("_immuneTill");
        private static readonly AccessTools.FieldRef<EnemyHealthSystem, float> EnemyImmuneTill =
            AccessTools.FieldRefAccess<EnemyHealthSystem, float>("_immuneTime");

        private static bool Prefix(HealthSystem __instance, ref Vector3 __0, ref Vector3 __1, ref bool __2) {
            var source = DamageSources.TakeSource(__instance);
            if (!ModifierRuntime.HasActive<IDamageModifier>()) return true;
            bool shielded, immune;
            if (__instance is SpiderHealthSystem player) {
                shielded = player.HasShield();
                immune = Time.time < PlayerImmuneTill(player);
            } else {
                var enemy = (EnemyHealthSystem)__instance;
                shielded = enemy.shield && enemy.shield.activeInHierarchy;
                immune = enemy.ignoreDirectDamage || Time.time < EnemyImmuneTill(enemy);
            }
            return ModifierRuntime.AllowDamage(__instance, source, shielded, immune, ref __0, ref __1, ref __2);
        }
    }
}
