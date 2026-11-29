using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch(typeof(Explosion), "Start")]
    internal static class ExplosionValues {
        private static bool _dispatching;
        private static float Value(Explosion explosion, ExplosionProperty property, float value) =>
            ModifierRuntime.Transform<IExplosionModifier, (Explosion Explosion, ExplosionProperty Property)>(
                value, (explosion, property), (effect, ctx, current, level) =>
                    effect.ModifyExplosionValue(ctx.Explosion, ctx.Property, current, level),
                positive: property == ExplosionProperty.ActiveSeconds);

        private static void Postfix(Explosion __instance, ref float ____playerDeathRadius, ref float ____stopAt) {
            if (_dispatching || __instance.ignorePerks || !ModifierRuntime.HasActive<IExplosionModifier>()) return;
            _dispatching = true;
            try {
                __instance.knockBackRadius = Value(__instance, ExplosionProperty.ImpactRadius, __instance.knockBackRadius);
                __instance.deathRadius = Value(__instance, ExplosionProperty.LethalRadius, __instance.deathRadius);
                ____playerDeathRadius = Value(__instance, ExplosionProperty.PlayerLethalRadius, ____playerDeathRadius);
                __instance.knockBackStrength = Value(__instance, ExplosionProperty.ImpactForce, __instance.knockBackStrength);
                float duration = Value(__instance, ExplosionProperty.ActiveSeconds, __instance.effectTime);
                if (duration != __instance.effectTime && !float.IsInfinity(Time.time + duration)) {
                    __instance.effectTime = duration;
                    ____stopAt = Time.time + duration;
                }
            } finally { _dispatching = false; }
        }
    }

    [HarmonyPatch]
    internal static class AirGravity {
        private static IEnumerable<MethodBase> TargetMethods() {
            yield return AccessTools.DeclaredMethod(typeof(Stabilizer), "FixedUpdate");
            yield return AccessTools.DeclaredMethod(typeof(Stabilizer), "SetMidAirGravity");
        }

        private static float Scale(float value, Stabilizer body) {
            if (!ModifierRuntime.HasActive<IGravityModifier>()) return value;
            var spider = body.GetComponentInParent<SpiderController>();
            if (!spider || spider.bodyStabilizer != body) return value;
            return ModifierRuntime.Transform<IGravityModifier, SpiderController>(value, spider,
                (effect, player, current, level) => effect.ModifyAirGravityScale(player, current, level));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            var gravity = AccessTools.Field(typeof(Stabilizer), "gravitiyScaleMidAir");
            int reads = 0;
            foreach (var instruction in instructions) {
                yield return instruction;
                if (!instruction.LoadsField(gravity)) continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(AirGravity), nameof(Scale)));
                reads++;
            }
            if (reads != 1) throw new InvalidOperationException("Expected one airborne gravity assignment.");
        }
    }

    internal static class DamageDurations {
        private static float Seconds(HealthSystem target, DamageTiming timing, float value) =>
            ModifierRuntime.Transform<IDamageTimingModifier, (HealthSystem Target, DamageTiming Timing)>(
                value, (target, timing), (effect, ctx, current, level) =>
                    effect.ModifyDuration(ctx.Target, ctx.Timing, current, level));

        [HarmonyPatch(typeof(SpiderHealthSystem), "StunSpider")]
        internal static class Stun {
            private static void Prefix(SpiderHealthSystem __instance, ref float __0) =>
                __0 = Seconds(__instance, DamageTiming.PlayerStun, __0);
        }

        [HarmonyPatch]
        internal static class ShieldImmunity {
            private static IEnumerable<MethodBase> TargetMethods() {
                yield return AccessTools.DeclaredMethod(typeof(EnemyHealthSystem), "DestroyShield");
                yield return AccessTools.DeclaredMethod(typeof(SpiderHealthSystem), "BreakShield");
            }

            private static float OnShieldBroken(float seconds, HealthSystem target) =>
                Seconds(target, DamageTiming.ShieldImmunity, seconds);

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                int matches = 0;
                foreach (var instruction in instructions) {
                    yield return instruction;
                    if (instruction.opcode != OpCodes.Ldc_R4 || !Equals(instruction.operand, 0.25f)) continue;
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ShieldImmunity), nameof(OnShieldBroken)));
                    matches++;
                }
                if (matches != 1) throw new InvalidOperationException("Unexpected shield immunity duration.");
            }
        }
    }
}
