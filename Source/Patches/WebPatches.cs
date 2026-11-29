using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    internal static class WebPatches {
        private static float Value(WebMaker web, WebProperty property, float value) =>
            ModifierRuntime.Transform<IWebModifier, (WebMaker Web, WebProperty Property)>(value, (web, property),
                (effect, ctx, current, level) => {
                    float next = effect.ModifyWebValue(ctx.Web, ctx.Property, current, level);
                    // The native fallback casts begin at offsets up to 200 units.
                    if (ctx.Property == WebProperty.LaunchDistance && next != current && next >= 0)
                        return Mathf.Max(next, 200f);
                    return next;
                });

        [HarmonyPatch]
        internal static class Range {
            private static IEnumerable<MethodBase> TargetMethods() {
                yield return AccessTools.DeclaredMethod(typeof(WebMaker), "ShootWeb");
                yield return AccessTools.DeclaredMethod(typeof(WebMaker), "ShowWebDestinationIndicator");
            }
            private static void Prefix(WebMaker __instance, out float __state) {
                __state = __instance.webRange;
                __instance.webRange = Value(__instance, WebProperty.LaunchDistance, __state);
            }
            private static void Finalizer(WebMaker __instance, float __state) => __instance.webRange = __state;
        }

        [HarmonyPatch(typeof(WebMaker), "FixedUpdate")]
        internal static class Pull {
            private static void Prefix(WebMaker __instance, out float __state) {
                __state = __instance.pullForce;
                __instance.pullForce = Value(__instance, WebProperty.PullForce, __state);
            }
            private static void Finalizer(WebMaker __instance, float __state) => __instance.pullForce = __state;
        }

        [HarmonyPatch(typeof(SpiderController), "DoubleJump")]
        internal static class Cooldown {
            private static float Deadline(float deadline, SpiderController spider) {
                float now = Time.time;
                float original = deadline - now;
                float seconds = Value(spider.webMaker, WebProperty.AttachmentCooldown, original);
                float next = now + seconds;
                return seconds == original || float.IsInfinity(next) ? deadline : next;
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                var cooldown = AccessTools.Field(typeof(SpiderController), "_doubleJumpCooldown");
                int writes = 0;
                foreach (var instruction in instructions) {
                    if (instruction.StoresField(cooldown)) {
                        var load = new CodeInstruction(OpCodes.Ldarg_0);
                        load.labels.AddRange(instruction.labels);
                        instruction.labels.Clear();
                        yield return load;
                        yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Cooldown), nameof(Deadline)));
                        writes++;
                    }
                    yield return instruction;
                }
                if (writes != 1) throw new InvalidOperationException("Unexpected web cooldown implementation.");
            }
        }
    }
}
