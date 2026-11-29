using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Interfaces;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch]
    internal static class DamageSources {
        [ThreadStatic] private static Component _source;
        [ThreadStatic] private static IDamageable _recipient;

        internal static Component TakeSource(HealthSystem target) {
            if (!ReferenceEquals(_recipient, target)) return null;
            _recipient = null;
            return _source;
        }

        private static IEnumerable<MethodBase> TargetMethods() {
            yield return AccessTools.DeclaredMethod(typeof(Explosion), "KnockBack");
            yield return AccessTools.DeclaredMethod(typeof(RailShot), "ProcessHit");
            yield return AccessTools.DeclaredMethod(typeof(EnergyBall), "OnCollisionEnter2D");
            yield return AccessTools.DeclaredMethod(typeof(LaserCannon), "DamageHit");
            yield return AccessTools.DeclaredMethod(typeof(SpiderHealthSystem), "AfterlifeExplosion");
        }

        private static void Deliver(IDamageable target, Vector3 force, Vector3 point, bool stun, Component source) {
            var previous = _source;
            var recipient = _recipient;
            try {
                _source = source;
                _recipient = target;
                target.Damage(force, point, stun);
            } finally {
                _recipient = recipient;
                _source = previous;
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) {
            var damage = AccessTools.Method(typeof(IDamageable), "Damage");
            int calls = 0;
            foreach (var instruction in instructions) {
                if (instruction.Calls(damage)) {
                    var load = new CodeInstruction(OpCodes.Ldarg_0);
                    load.labels.AddRange(instruction.labels);
                    instruction.labels.Clear();
                    yield return load;
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(DamageSources), nameof(Deliver));
                    calls++;
                }
                yield return instruction;
            }
            if (calls == 0) throw new InvalidOperationException($"No damage delivery in {original}.");
        }
    }
}
