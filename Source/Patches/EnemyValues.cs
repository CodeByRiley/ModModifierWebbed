using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch]
    internal static class EnemyValues {
        private static IEnumerable<MethodBase> TargetMethods() {
            foreach (var pair in new (Type Type, string[] Methods)[] {
                (typeof(WaspBrain), new[] { "Move", "Attack", "GetInEngagementRange", "AimAtGoal", "Start" }),
                (typeof(RollerBrain), new[] { "Move" }),
                (typeof(KhepriBrain), new[] { "Move", "LaunchChargeAttack", "Attack", "GetInEngagementRange" }),
                (typeof(WhispBrain), new[] { "TryMove", "LaunchChargeAttack", "Attack", "GetInEngagementRange", "OnShieldDestroyed" }),
                (typeof(TurretBrain), new[] { "LaunchChargeAttack", "Attack", "GetInEngagementRange" }),
                (typeof(EnemyHealthSystem), new[] { "Impact", "LimitVelocity" })
            })
                foreach (string name in pair.Methods)
                    yield return AccessTools.DeclaredMethod(pair.Type, name) ?? throw new MissingMethodException(pair.Type.Name, name);
        }

        private static float Apply(float value, Component enemy, EnemyProperty property) {
            if (enemy is FriendWaspBrain) return value;
            return ModifierRuntime.Transform<IEnemyModifier, (Component Enemy, EnemyProperty Property)>(value,
                (enemy, property), (effect, ctx, current, level) => effect.ModifyEnemyValue(ctx.Enemy, ctx.Property, current, level));
        }

        private static int Speed(int speed, EnemyHealthSystem enemy) =>
            Mathf.RoundToInt(Mathf.Min(Apply(speed, enemy, EnemyProperty.SpeedLimit), 100000f));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) {
            var code = instructions.ToList();
            int matches = 0;
            for (int i = 0; i < code.Count; i++) {
                var op = code[i];
                yield return op;
                if (original.Name == "LimitVelocity" && op.LoadsConstant(150)) {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EnemyValues), nameof(Speed)));
                    matches++;
                    continue;
                }
                EnemyProperty property;
                if (op.opcode == OpCodes.Conv_R4 && i > 0 && (code[i-1].operand as FieldInfo)?.Name == "_knockBackMod")
                    property = EnemyProperty.ImpactMultiplier;
                else if (op.opcode == OpCodes.Ldfld && op.operand is FieldInfo field && field.FieldType == typeof(float)) {
                    switch (field.Name) {
                        case "movementForce" when original.Name == "Move" || original.Name == "TryMove":
                        case "rollPower" when original.Name == "Move": property = EnemyProperty.MovementForce; break;
                        case "attackCooldown":
                        case "shotCooldown": property = EnemyProperty.AttackCooldown; break;
                        case "maxEngagementRange": property = EnemyProperty.EngagementRange; break;
                        default: continue;
                    }
                } else continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldc_I4, (int)property);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EnemyValues), nameof(Apply)));
                matches++;
            }
            if (matches == 0) throw new InvalidOperationException($"Unexpected enemy implementation in {original}.");
        }
    }
}
