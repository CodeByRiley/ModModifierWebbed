using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch]
    internal static class ProjectileLaunch {
        private sealed class RailOrigin {
            internal Weapon Weapon;
            internal WeaponManager Shooter;
            internal ModifierRuntime Session;
        }

        private static readonly ConditionalWeakTable<RailShot, RailOrigin> RailOrigins = new();
        private static IEnumerable<MethodBase> TargetMethods() {
            yield return AccessTools.DeclaredMethod(typeof(ProjectileLauncher), "Shoot");
            yield return AccessTools.DeclaredMethod(typeof(BurstProjectileLauncher), "LaunchProjectile");
            yield return AccessTools.DeclaredMethod(typeof(Railvolver), "ShootProjectile");
            yield return AccessTools.DeclaredMethod(typeof(KhepriStaff), "LaunchProjectile");
            yield return AccessTools.DeclaredMethod(typeof(DiscLauncher), "LaunchDisc");
        }

        internal static float Value(Weapon weapon, WeaponManager shooter, GameObject projectile,
            ProjectileProperty property, float value) {
            var context = new ProjectileContext(weapon, shooter, projectile, property);
            return ModifierRuntime.Transform<IProjectileModifier, ProjectileContext>(value, context,
                (effect, ctx, current, level) => {
                    if (!ctx.PlayerFired && (!(ctx.Shooter is EnemyWeaponManager) || !(effect is IEnemyProjectileModifier)))
                        return current;
                    float next = effect.ModifyProjectileValue(ctx, current, level);
                    if (next == current) return current;
                    if (float.IsNaN(next) || float.IsInfinity(next) || next < 0) return current;
                    switch (ctx.Property) {
                        case ProjectileProperty.BounceCount: return Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(next, 2)), 0, 2);
                        case ProjectileProperty.BurstCount: return Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(next, 32)), 1, 32);
                        case ProjectileProperty.SpreadAngle: return Mathf.Min(next, 360f);
                        case ProjectileProperty.SizeMultiplier: return Mathf.Clamp(next, 0.05f, 8f);
                        default: return next;
                    }
                });
        }

        private static WeaponManager Shooter(Weapon weapon) => weapon.equipped ? weapon.owner : null;

        private static void Configure(GameObject projectile, Weapon weapon) {
            var shooter = Shooter(weapon);
            if (!ModifierRuntime.HasActive<IProjectileModifier>() || !shooter) return;
            float scale = Value(weapon, shooter, projectile, ProjectileProperty.SizeMultiplier, 1f);
            if (scale != 1f) projectile.transform.localScale *= scale;
            var basic = projectile.GetComponent<BasicProjectile>();
            if (basic && basic.destroyAfter > 0)
                basic.destroyAfter = Value(weapon, shooter, projectile, ProjectileProperty.Lifetime, basic.destroyAfter);
            var ball = basic as EnergyBall;
            if (ball) ball.damageForce = Value(weapon, shooter, projectile, ProjectileProperty.HitForce, ball.damageForce);
            var rail = projectile.GetComponent<RailShot>();
            if (rail) {
                rail.power = Value(weapon, shooter, projectile, ProjectileProperty.HitForce, rail.power);
                RailOrigins.Add(rail, new RailOrigin { Weapon = weapon, Shooter = shooter, Session = ModifierRuntime.Current });
            }
        }

        internal static void Reflections(RailShot rail, ref bool first, ref bool second) {
            if (!RailOrigins.TryGetValue(rail, out var origin)) return;
            RailOrigins.Remove(rail);
            if (rail.RailFromEnemy || !ReferenceEquals(origin.Session, ModifierRuntime.Current)) return;
            float count = Value(origin.Weapon, origin.Shooter, rail.gameObject, ProjectileProperty.BounceCount,
                (first ? 1 : 0) + (second ? 1 : 0));
            first = count >= 1;
            second = count >= 2;
        }

        private static void LaunchImpulse(Rigidbody2D body, Vector2 force, ForceMode2D mode, Weapon weapon) {
            if (ModifierRuntime.HasActive<IProjectileModifier>()) {
                float magnitude = force.magnitude;
                float next = Value(weapon, Shooter(weapon), body.gameObject, ProjectileProperty.LaunchImpulse, magnitude);
                if (next != magnitude && magnitude > 0f) force = (force / magnitude) * next;
            }
            body.AddForce(force, mode);
        }

        private static void LaunchVelocity(Rigidbody2D body, Vector2 velocity, Weapon weapon) {
            if (ModifierRuntime.HasActive<IProjectileModifier>()) {
                float speed = velocity.magnitude;
                float next = Value(weapon, Shooter(weapon), body.gameObject, ProjectileProperty.LaunchSpeed, speed);
                if (next != speed && speed > 0f) velocity = (velocity / speed) * next;
            }
            body.velocity = velocity;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) {
            var addForce = AccessTools.Method(typeof(Rigidbody2D), nameof(Rigidbody2D.AddForce), new[] { typeof(Vector2), typeof(ForceMode2D) });
            var velocity = AccessTools.PropertySetter(typeof(Rigidbody2D), nameof(Rigidbody2D.velocity));
            int clones = 0, launches = 0;
            foreach (var instruction in instructions) {
                if (instruction.Calls(addForce) || instruction.Calls(velocity)) {
                    var func = instruction.Calls(addForce) ? nameof(LaunchImpulse) : nameof(LaunchVelocity);
                    var load = new CodeInstruction(OpCodes.Ldarg_0);
                    load.labels.AddRange(instruction.labels);
                    yield return load;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ProjectileLaunch), func));
                    launches++;
                } else {
                    yield return instruction;
                    if (!(instruction.operand is MethodInfo m) || m.DeclaringType != typeof(UnityEngine.Object) ||
                        m.Name != "Instantiate" || m.ReturnType != typeof(GameObject)) continue;
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ProjectileLaunch), nameof(Configure)));
                    clones++;
                }
            }
            if (clones == 0 || launches != 1) throw new InvalidOperationException($"Unexpected projectile launch in {original}.");
        }
    }

    [HarmonyPatch(typeof(ClusterMine), "CalculateAngle")]
    internal static class ClusterSpread {
        private static void Prefix(ClusterMine __instance, float ___delayBetweenObjects, ref float ___spreadAngle, out float __state) {
            __state = ___spreadAngle;
            // InstantExplode uses the reciprocal of this angle. Only the timed sequence uses degrees directly.
            if (___delayBetweenObjects > 0 && __instance.owner)
                ___spreadAngle = ProjectileLaunch.Value(__instance, __instance.owner, null, ProjectileProperty.SpreadAngle, ___spreadAngle);
        }
        private static void Finalizer(ref float ___spreadAngle, float __state) => ___spreadAngle = __state;
    }

    [HarmonyPatch(typeof(RailShot), "MirrorLasers")]
    internal static class RailReflections {
        private static void Postfix(RailShot __instance, ref bool ___reflectShot1, ref bool ___reflectShot2) =>
            ProjectileLaunch.Reflections(__instance, ref ___reflectShot1, ref ___reflectShot2);
    }

    [HarmonyPatch(typeof(BurstProjectileLauncher), "LaunchProjectile")]
    internal static class BurstCount {
        private static void Prefix(BurstProjectileLauncher __instance, out int __state) {
            __state = __instance.burstAmount;
            if (__instance.ammo > 0 && __instance.equipped)
                __instance.burstAmount = (int)ProjectileLaunch.Value(__instance, __instance.owner, null, ProjectileProperty.BurstCount, __state);
        }
        private static void Finalizer(BurstProjectileLauncher __instance, int __state) => __instance.burstAmount = __state;
    }
}
