using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ModModWebbed.API;

namespace ModModWebbed.Source.Patches {
    [HarmonyPatch]
    internal static class WeaponValues {
        // Each entry identifies a native use site. In particular, an RPC field read occurs
        // inside the receiving branch, so a local host transforms a shot only when executed.
        private sealed class Site {
            internal readonly Dictionary<int, WeaponProperty> Fields = new();
            internal bool SpendsAmmo;
            internal FieldInfo CapturedWeapon;
        }

        private static readonly Dictionary<MethodBase, Site> Sites = new();
        private static readonly MethodInfo AmmoSetter = AccessTools.PropertySetter(typeof(Weapon), "ammo");

        private static Site At(Type type, string name) {
            var method = AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.Name, name);
            if (!Sites.TryGetValue(method, out var site))
                Sites.Add(method, site = new Site());
            return site;
        }

        private static void Field<T>(string method, string name, WeaponProperty property) where T : Weapon {
            var field = AccessTools.Field(typeof(T), name);
            if (field?.FieldType != typeof(float))
                throw new MissingFieldException(typeof(T).Name, name);
            At(typeof(T), method).Fields.Add(field.MetadataToken, property);
        }

        private static IEnumerable<MethodBase> TargetMethods() {
            Sites.Clear();
            Field<ProjectileLauncher>("ShotClientRpc", "reloadTime", WeaponProperty.ReloadDuration);
            Field<ProjectileLauncher>("StartReload", "reloadTime", WeaponProperty.ReloadDuration);
            Field<BurstProjectileLauncher>("Shoot", "reloadTime", WeaponProperty.ReloadDuration);
            Field<DiscLauncher>("LaunchDiscClientRpc", "reloadTime", WeaponProperty.ReloadDuration);
            Field<Shotgun>("StartReload", "cooldown", WeaponProperty.ReloadDuration);
            Field<Railvolver>("Update", "shotInterval", WeaponProperty.FireCooldown);
            Field<KhepriStaff>("StartCharging", "chargeTime", WeaponProperty.ChargeDuration);
            Field<LaserCannon>("Use", "beamCooldown", WeaponProperty.FireCooldown);
            Field<LaserCannon>("Use", "beamTime", WeaponProperty.BeamDuration);
            Field<ProjectileLauncher>("Shoot", "recoil", WeaponProperty.RecoilForce);
            Field<BurstProjectileLauncher>("LaunchProjectile", "recoil", WeaponProperty.RecoilForce);
            Field<DiscLauncher>("LaunchDisc", "recoil", WeaponProperty.RecoilForce);
            Field<Railvolver>("ShootProjectile", "recoil", WeaponProperty.RecoilForce);
            Field<DeathRay>("Fire", "recoil", WeaponProperty.RecoilForce);
            Field<KhepriStaff>("LaunchProjectile", "recoil", WeaponProperty.RecoilForce);
            Field<Shotgun>("ShootClientRpc", "recoil", WeaponProperty.RecoilForce);

            Field<Grenade>("ArmClientRpc", "armTime", WeaponProperty.FuseDuration);

            var coroutine = AccessTools.EnumeratorMoveNext(AccessTools.DeclaredMethod(typeof(AutoShotgun), "ShootCoroutine"));
            var burst = new Site {
                SpendsAmmo = true,
                CapturedWeapon = coroutine.DeclaringType.GetFields(AccessTools.allDeclared)
                    .Single(field => field.FieldType == typeof(AutoShotgun))
            };
            burst.Fields.Add(AccessTools.Field(typeof(AutoShotgun), "timeBetweenRounds").MetadataToken, WeaponProperty.FireCooldown);
            burst.Fields.Add(AccessTools.Field(typeof(Shotgun), "cooldown").MetadataToken, WeaponProperty.ReloadDuration);
            burst.Fields.Add(AccessTools.Field(typeof(Shotgun), "recoil").MetadataToken, WeaponProperty.RecoilForce);
            Sites.Add(coroutine, burst);

            At(typeof(ProjectileLauncher), "Shoot").SpendsAmmo = true;
            At(typeof(BurstProjectileLauncher), "LaunchProjectile").SpendsAmmo = true;
            At(typeof(Shotgun), "Shoot").SpendsAmmo = true;
            At(typeof(Railvolver), "ShootProjectile").SpendsAmmo = true;
            At(typeof(DiscLauncher), "LaunchDisc").SpendsAmmo = true;
            At(typeof(KhepriStaff), "LaunchProjectile").SpendsAmmo = true;
            At(typeof(DeathRay), "Fire").SpendsAmmo = true;
            At(typeof(DeathCube), "FireAllLasersClientRpc").SpendsAmmo = true;
            At(typeof(LaserCannon), "StopBeam").SpendsAmmo = true;
            At(typeof(BoomSpear), "Explode").SpendsAmmo = true;
            At(typeof(ParticleBlade), "Impact").SpendsAmmo = true;
            At(typeof(ParticleBlade), "Damage").SpendsAmmo = true;
            return Sites.Keys;
        }

        internal static float Apply(float value, Weapon weapon, WeaponProperty property) {
            return ModifierRuntime.Transform<IWeaponModifier, (Weapon Weapon, WeaponProperty Property)>(
                value, (weapon, property), (effect, ctx, current, level) =>
                    effect.ModifyWeaponValue(ctx.Weapon, ctx.Property, current, level),
                positive: property != WeaponProperty.AmmoConsumption && property != WeaponProperty.RecoilForce);
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase original, ILGenerator generator) {
            var code = instructions.ToList();
            var site = Sites[original];
            var matched = new HashSet<int>();
            bool spent = false;
            LocalBuilder beamDuration = null;
            for (int i = 0; i < code.Count; ++i) {
                var instruction = code[i];
                yield return instruction;
                WeaponProperty property;
                if (instruction.opcode == OpCodes.Ldfld && instruction.operand is FieldInfo field &&
                    field.Module == typeof(Weapon).Module && site.Fields.TryGetValue(field.MetadataToken, out property)) {
                    matched.Add(field.MetadataToken);
                    if (property == WeaponProperty.BeamDuration && beamDuration != null) {
                        // The two deadlines in LaserCannon.Use must share the same duration.
                        yield return new CodeInstruction(OpCodes.Pop);
                        yield return new CodeInstruction(OpCodes.Ldloc, beamDuration);
                        continue;
                    }
                } else if (site.SpendsAmmo && i + 2 < code.Count && instruction.opcode == OpCodes.Ldc_R4 &&
                    Equals(instruction.operand, 1f) && code[i + 1].opcode == OpCodes.Sub && code[i + 2].Calls(AmmoSetter)) {
                    property = WeaponProperty.AmmoConsumption;
                    spent = true;
                } else continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                if (site.CapturedWeapon != null)
                    yield return new CodeInstruction(OpCodes.Ldfld, site.CapturedWeapon);
                yield return new CodeInstruction(OpCodes.Ldc_I4, (int)property);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(WeaponValues), nameof(Apply)));
                if (property == WeaponProperty.BeamDuration) {
                    beamDuration = generator.DeclareLocal(typeof(float));
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Stloc, beamDuration);
                }
            }
            if (matched.Count != site.Fields.Count || spent != site.SpendsAmmo)
                throw new InvalidOperationException($"Unexpected weapon implementation in {original.DeclaringType}.{original.Name}.");
        }
    }

    [HarmonyPatch(typeof(Weapon), "Start")]
    internal static class WeaponCapacity {
        private static void Postfix(Weapon __instance) {
            float native = __instance.maxAmmo;
            float capacity = WeaponValues.Apply(native, __instance, WeaponProperty.AmmoCapacity);
            if (capacity != native) {
                __instance.maxAmmo = capacity;
                __instance.ammo = capacity;
            }
        }
    }
}
