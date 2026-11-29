using HarmonyLib;
using ModModWebbed.API;

namespace ModModWebbed.Source.Patches {
    internal static class MovementPatches {
        [HarmonyPatch(typeof(SpiderController), "HandleGroundMovement")]
        internal static class GroundMovement {
            private static void Prefix(SpiderController __instance, out float __state) {
                __state = __instance.movementForce;

                __instance.movementForce = ModifierRuntime.MovementValue(
                    __state,
                    __instance,
                    (mod, spider, value, level) =>
                        mod.ModifyMovementForce(spider, value, level)
                );
            }

            private static Exception Finalizer(
                SpiderController __instance, float __state, Exception __exception
            ) {
                __instance.movementForce = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(Stabilizer), "LimitGroundVelocity")]
        internal static class GroundVelocity {
            private static void Prefix(Stabilizer __instance, out float __state) {
                __state = __instance.groundMaxVelocity;

                var spider = __instance.GetComponentInParent<SpiderController>();

                if (spider == null || spider.bodyStabilizer != __instance)
                    return;

                __instance.groundMaxVelocity = ModifierRuntime.MovementValue(
                    __state,
                    spider,
                    (mod, controller, value, level) =>
                        mod.ModifyMaxGroundVelocity(controller, value, level),
                    positive: true
                );
            }

            private static Exception Finalizer(
                Stabilizer __instance, float __state, Exception __exception
            ) {
                __instance.groundMaxVelocity = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(SpiderController), "Jump")]
        internal static class JumpForce {
            private static void Prefix(SpiderController __instance, out float __state) {
                __state = __instance.jumpForce;

                __instance.jumpForce = ModifierRuntime.MovementValue(
                    __state,
                    __instance,
                    (mod, spider, value, level) =>
                        mod.ModifyJumpForce(spider, value, level)
                );
            }

            private static Exception Finalizer(
                SpiderController __instance, float __state, Exception __exception
            ) {
                __instance.jumpForce = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(SpiderController), "AirControl")]
        internal static class AirControl {
            private static void Prefix(
                SpiderController __instance, out float __state
            ) {
                __state = __instance.airControlForce;

                __instance.airControlForce = ModifierRuntime.MovementValue(
                    __state,
                    __instance,
                    (mod, spider, value, level) =>
                        mod.ModifyAirControlForce(spider, value, level)
                );
            }

            private static Exception Finalizer(
                SpiderController __instance,
                float __state,
                Exception __exception
            ) {
                __instance.airControlForce = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(Stabilizer), "LimitAirVelocity")]
        internal static class AirVelocity {
            private static void Prefix(
                Stabilizer __instance, out float __state
            ) {
                __state = __instance.airMaxVelocity;

                var spider = __instance.GetComponentInParent<SpiderController>();

                if (spider == null || spider.bodyStabilizer != __instance)
                    return;

                __instance.airMaxVelocity = ModifierRuntime.MovementValue(
                    __state,
                    spider,
                    (mod, controller, value, level) =>
                        mod.ModifyMaxAirVelocity(controller, value, level),
                    positive: true
                );
            }

            private static Exception Finalizer(
                Stabilizer __instance,
                float __state,
                Exception __exception
            ) {
                __instance.airMaxVelocity = __state;
                return __exception;
            }
        }
    }
}