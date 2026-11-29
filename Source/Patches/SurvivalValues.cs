using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    internal static class SurvivalValues {
        private static float Spawn(SpawnProperty property, float value) {
            var mode = SurvivalMode.instance;
            if (!mode || !ModifierRuntime.HasActive<ISpawnModifier>()) return value;
            return ModifierRuntime.Transform<ISpawnModifier, (SpawnProperty Prop, int Wave)>(value, (property, mode.CurrentWave),
                (effect, ctx, current, level) => {
                    float next = effect.ModifySpawnValue(ctx.Prop, current, ctx.Wave, level);
                    if (next == current || next < 0 || float.IsInfinity(next) || float.IsNaN(next)) return next;
                    return ctx.Prop == SpawnProperty.ConcurrentEnemyThreshold
                        ? Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(next, 64)), 1, 64) : Mathf.Max(0.1f, next);
                });
        }

        private static float Wave(WaveProperty property, float value) {
            var mode = SurvivalMode.instance;
            if (!mode || !ModifierRuntime.HasActive<IWaveModifier>()) return value;
            return ModifierRuntime.Transform<IWaveModifier, (WaveProperty Prop, int Wave, float Max)>(
                value, (property, mode.CurrentWave, property == WaveProperty.EnemyBudget ? Mathf.Max(value, 4096f) : mode.MaxLives - mode.Lives),
                (effect, ctx, current, level) => {
                    float next = effect.ModifyWaveValue(ctx.Prop, current, ctx.Wave, level);
                    if (float.IsInfinity(next) || float.IsNaN(next) || next < 0 || next == current) return next;
                    return Mathf.Min(ctx.Max, next);
                });
        }

        private static float Budget(float value) => Wave(WaveProperty.EnemyBudget, value);
        private static int Limit(int value) => (int)Spawn(SpawnProperty.ConcurrentEnemyThreshold, value);
        private static float Delay(float seconds) => Spawn(SpawnProperty.EnemyBatchDelay, seconds);

        private static SurvivalEnemy PickEnemy(List<SurvivalEnemy> pool, float budget, int wave) {
            if (!ModifierRuntime.HasActive<ISpawnSelectionModifier>())
                return SelectionHelper.PickRandomAffordableEnemy(pool, budget, wave);
            var eligible = new List<SurvivalEnemy>();
            foreach (var candidate in pool) {
                if (!(candidate.cost > 0 && candidate.cost <= budget && candidate.minWave <= wave &&
                    (candidate.maxWave == 0 || candidate.maxWave >= wave))) continue;
                var allowed = ModifierRuntime.Transform<ISpawnSelectionModifier, (SurvivalEnemy Candidate, int Wave)>(
                    1, (candidate, wave), (effect, ctx, value, level) =>
                        value > 0 && effect.AllowEnemy(ctx.Candidate, ctx.Wave, level) ? 1 : 0);
                if (allowed > 0) eligible.Add(candidate);
            }
            return SelectionHelper.PickRandomAffordableEnemy(eligible, budget, wave);
        }

        private static SpawnableWeapon PickWeapon(List<SpawnableWeapon> pool, bool rare) {
            if (!ModifierRuntime.HasActive<ISpawnSelectionModifier>())
                return SelectionHelper.PickRandomWeapon(pool, rare);
            var eligible = new List<SpawnableWeapon>();
            int wave = SurvivalMode.instance.CurrentWave;
            foreach (var candidate in pool) {
                var allowed = ModifierRuntime.Transform<ISpawnSelectionModifier, (SpawnableWeapon Candidate, bool Rare, int Wave)>(
                    1, (candidate, rare, wave), (effect, ctx, value, level) =>
                        value > 0 && effect.AllowWeapon(ctx.Candidate, ctx.Rare, ctx.Wave, level) ? 1 : 0);
                if (allowed > 0) eligible.Add(candidate);
            }
            return SelectionHelper.PickRandomWeapon(eligible.Count > 0 ? eligible : pool, rare);
        }

        [HarmonyPatch(typeof(SurvivalMode), "GetRandomWeapon")]
        internal static class Weapons {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
                ReplaceCall(instructions, AccessTools.Method(typeof(SelectionHelper), "PickRandomWeapon"), nameof(PickWeapon));
        }

        private static IEnumerable<CodeInstruction> ReplaceCall(IEnumerable<CodeInstruction> instructions, MethodInfo from, string name) {
            int calls = 0;
            foreach (var instruction in instructions) {
                if (instruction.Calls(from)) {
                    instruction.operand = AccessTools.Method(typeof(SurvivalValues), name);
                    calls++;
                }
                yield return instruction;
            }
            if (calls == 0) throw new InvalidOperationException($"Expected a call to {from}.");
        }

        [HarmonyPatch]
        internal static class EnemyBatches {
            private static MethodBase TargetMethod() =>
                AccessTools.EnumeratorMoveNext(AccessTools.DeclaredMethod(typeof(SurvivalMode), "SpawnEnemies"));

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                var code = ReplaceCall(instructions, AccessTools.Method(typeof(SelectionHelper), "PickRandomAffordableEnemy"),
                    nameof(PickEnemy)).ToList();
                int budgets = 0, limits = 0, delays = 0;
                for (int i = 0; i < code.Count; ++i) {
                    var op = code[i];
                    yield return op;
                    string callback;
                    if (op.opcode == OpCodes.Add && i + 1 < code.Count && code[i+1].opcode == OpCodes.Stfld &&
                        code[i+1].operand is FieldInfo field && field.Name.StartsWith("<spawnBudget>")) {
                        callback = nameof(Budget); budgets++;
                    } else if (op.opcode == OpCodes.Add && i >= 2 && code[i-1].LoadsConstant(2) && code[i-2].opcode == OpCodes.Div) {
                        callback = nameof(Limit); limits++;
                    } else if (op.opcode == OpCodes.Add && i+1 < code.Count && code[i+1].opcode == OpCodes.Newobj &&
                        ((ConstructorInfo)code[i+1].operand).DeclaringType == typeof(WaitForSeconds)) {
                        callback = nameof(Delay); delays++;
                    } else continue;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SurvivalValues), callback));
                }
                if (budgets != 1 || limits != 1 || delays != 1)
                    throw new InvalidOperationException("Unexpected native enemy scheduling loop.");
            }
        }

        [HarmonyPatch(typeof(WeaponSpawner), "Update")]
        internal static class WeaponDelay {
            private static float Deadline(float deadline) {
                float now = Time.time;
                float delay = deadline - now;
                float next = Spawn(SpawnProperty.WeaponRespawnDelay, delay);
                return next == delay || float.IsInfinity(now + next) ? deadline : now + next;
            }
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
                int writes = 0;
                var deadline = AccessTools.Field(typeof(WeaponSpawner), "_nextSpawn");
                foreach (var op in instructions) {
                    if (op.StoresField(deadline)) {
                        yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(WeaponDelay), nameof(Deadline)));
                        writes++;
                    }
                    yield return op;
                }
                if (writes != 2) throw new InvalidOperationException("Unexpected weapon respawn deadlines.");
            }
        }

        [HarmonyPatch(typeof(SurvivalMode), "TryGrantExtraLife")]
        internal static class Reward {
            private static readonly Action<SurvivalMode,int> SetLives =
                AccessTools.MethodDelegate<Action<SurvivalMode,int>>(AccessTools.PropertySetter(typeof(SurvivalMode), "Lives"));
            private static bool Prefix(SurvivalMode __instance, ref bool __result) {
                if (__instance.Lives >= __instance.MaxLives) return true;
                int reward = Mathf.RoundToInt(Wave(WaveProperty.ExtraLifeReward, 1));
                if (reward == 1) return true;
                if (reward > 0) {
                    SetLives(__instance, __instance.Lives + reward);
                    Announcer.instance.AnnounceHealth("+" + reward);
                }
                __result = reward > 0;
                return false;
            }
        }
    }
}
