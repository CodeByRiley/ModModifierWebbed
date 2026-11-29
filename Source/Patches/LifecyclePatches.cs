using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    internal static class LifecyclePatches {
        [HarmonyPatch(typeof(SurvivalMode), "StartGame")]
        internal static class SessionStart {
            private static void Postfix(SurvivalMode __instance, bool __result) {
                if (__result && ModifierRuntime.Current) ModifierRuntime.Current.SessionStarted(__instance);
            }
        }

        [HarmonyPatch(typeof(SurvivalMode), "StopGameMode")]
        internal static class SessionEnd {
            private static void Prefix(SurvivalMode __instance) {
                if (ModifierRuntime.Current) ModifierRuntime.Current.SessionEnding(__instance);
            }
        }

        [HarmonyPatch(typeof(LobbyController), "RespawnDeadPlayers")]
        internal static class Respawn {
            private static void AtTransform(PlayerController player, Transform point) {
                var old = player.spiderHealthSystem;
                player.SpawnCharacter(point);
                Notify(player, old);
            }

            private static void AtPosition(PlayerController player, Vector3 position, Quaternion rotation) {
                var old = player.spiderHealthSystem;
                player.SpawnCharacter(position, rotation);
                Notify(player, old);
            }

            private static void Notify(PlayerController player, SpiderHealthSystem previous) {
                var body = player.spiderHealthSystem;
                if (body && !ReferenceEquals(body, previous))
                    ModifierRuntime.NotifyActive<IPlayerRespawnLifecycle, SpiderHealthSystem>(body,
                        (effect, spider, level) => effect.OnPlayerRespawned(spider, level));
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                var atPoint = AccessTools.Method(typeof(PlayerController), "SpawnCharacter", new[] { typeof(Transform) });
                var atPosition = AccessTools.Method(typeof(PlayerController), "SpawnCharacter", new[] { typeof(Vector3), typeof(Quaternion) });
                int calls = 0;
                foreach (var op in instructions) {
                    if (op.Calls(atPoint) || op.Calls(atPosition)) {
                        var wrapper = op.Calls(atPoint) ? nameof(AtTransform) : nameof(AtPosition);
                        op.opcode = OpCodes.Call;
                        op.operand = AccessTools.Method(typeof(Respawn), wrapper);
                        calls++;
                    }
                    yield return op;
                }
                if (calls != 3) throw new InvalidOperationException("Unexpected native respawn paths.");
            }
        }

        [HarmonyPatch(typeof(SpiderHealthSystem), "Start")]
        internal static class Spawned {
            private static void Postfix(SpiderHealthSystem __instance) =>
                ModifierRuntime.NotifyActive<IPlayerLifecycle, SpiderHealthSystem>(__instance,
                    (effect, player, level) => effect.OnPlayerSpawned(player, level));
        }

        [HarmonyPatch(typeof(SpiderHealthSystem), "ExplodeInDirection")]
        internal static class Died {
            private static void Prefix(SpiderHealthSystem __instance, out bool __state) =>
                __state = !__instance.dead && !__instance.astralDead;
            private static void Postfix(SpiderHealthSystem __instance, bool __state) {
                if (__state && (__instance.dead || __instance.astralDead))
                    ModifierRuntime.NotifyActive<IPlayerLifecycle, SpiderHealthSystem>(__instance,
                        (effect, player, level) => effect.OnPlayerDied(player, level));
            }
        }

        [HarmonyPatch]
        internal static class Wave {
            private static MethodBase Completion() =>
                AccessTools.EnumeratorMoveNext(AccessTools.DeclaredMethod(typeof(SurvivalMode), "CompleteWave"));

            private static IEnumerable<MethodBase> TargetMethods() {
                yield return AccessTools.DeclaredMethod(typeof(SurvivalMode), "StartWave");
                yield return Completion();
            }

            private static void Started() => ModifierRuntime.NotifyActive<IWaveLifecycle, int>(
                SurvivalMode.instance.CurrentWave, (effect, wave, level) => effect.OnWaveStarted(wave, level));
            private static void Completed() => ModifierRuntime.NotifyActive<IWaveLifecycle, int>(
                SurvivalMode.instance.CurrentWave, (effect, wave, level) => effect.OnWaveCompleted(wave, level));

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) {
                var state = AccessTools.Field(typeof(SurvivalMode), "_waveInProgress");
                var notify = original.DeclaringType == typeof(SurvivalMode) ? nameof(Started) : nameof(Completed);
                int writes = 0;
                foreach (var instruction in instructions) {
                    yield return instruction;
                    if (!instruction.StoresField(state)) continue;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Wave), notify));
                    writes++;
                }
                if (writes != 1) throw new InvalidOperationException($"Unexpected wave transition in {original}.");
            }
        }
    }
}
