using System.Reflection;
using HarmonyLib;
using I2.Loc;
using ModModWebbed.API;
using ModModWebbed.Examples;
using ModModWebbed.Source.Patches;
using ModModWebbed.UI;
using Silk;
using Unity.Netcode;
using UnityEngine;

namespace ModModWebbed {
    [SilkMod(ModInfo.Name, new[] { ModInfo.Author }, ModInfo.Version, "0.7.0", ModInfo.Id, 1)]
    public class ModModWebbed : SilkMod {
        // Silk calls Initialize on a managed instance before attaching a separate Unity component.
        private static Harmony _harmony;
        private static ModifierMenu _menu;

        public override void Initialize() {
            if (_harmony != null)
                return;
            _harmony = new Harmony("com.CodeByRiley.ModifierModifier");
            try {
                _harmony.PatchAll(typeof(ModifierManagerPatches));
                _harmony.PatchAll(typeof(LevelChanges));
                _harmony.PatchAll(typeof(NetworkTransition));
                _harmony.PatchAll(typeof(LobbyChange));
                _harmony.PatchAll(typeof(ClientApproval));
                _harmony.PatchAll(typeof(NativeLevelQuery));
                _harmony.PatchAll(typeof(MovementPatches.GroundMovement));
                _harmony.PatchAll(typeof(MovementPatches.GroundVelocity));
                _harmony.PatchAll(typeof(MovementPatches.AirVelocity));
                _harmony.PatchAll(typeof(MovementPatches.AirControl));
                _harmony.PatchAll(typeof(MovementPatches.JumpForce));
                _harmony.PatchAll(typeof(WeaponValues));
                _harmony.PatchAll(typeof(WeaponCapacity));
                _harmony.PatchAll(typeof(ProjectileLaunch));
                _harmony.PatchAll(typeof(RailReflections));
                _harmony.PatchAll(typeof(ClusterSpread));
                _harmony.PatchAll(typeof(BurstCount));
                _harmony.PatchAll(typeof(WebPatches.Range));
                _harmony.PatchAll(typeof(WebPatches.Pull));
                _harmony.PatchAll(typeof(WebPatches.Cooldown));
                _harmony.PatchAll(typeof(PerkChoices));
                _harmony.PatchAll(typeof(LifecyclePatches.SessionStart));
                _harmony.PatchAll(typeof(LifecyclePatches.SessionEnd));
                _harmony.PatchAll(typeof(LifecyclePatches.Respawn));
                _harmony.PatchAll(typeof(LifecyclePatches.Spawned));
                _harmony.PatchAll(typeof(LifecyclePatches.Died));
                _harmony.PatchAll(typeof(LifecyclePatches.Wave));
                _harmony.PatchAll(typeof(DamageSources));
                _harmony.PatchAll(typeof(DamagePatches));
                _harmony.PatchAll(typeof(DamageDurations.Stun));
                _harmony.PatchAll(typeof(DamageDurations.ShieldImmunity));
                _harmony.PatchAll(typeof(AirGravity));
                _harmony.PatchAll(typeof(ExplosionValues));
                _harmony.PatchAll(typeof(EnemyValues));
                _harmony.PatchAll(typeof(SurvivalValues.Weapons));
                _harmony.PatchAll(typeof(SurvivalValues.EnemyBatches));
                _harmony.PatchAll(typeof(SurvivalValues.WeaponDelay));
                _harmony.PatchAll(typeof(SurvivalValues.Reward));
                _harmony.PatchAll(typeof(MenuVersionHint));
                new EnhancedMovement().Register();
                new DeepPockets().Register();
                new Overclocked().Register();
                new Superconductor().Register();
                new BulletTime().Register();
                new Ricochet().Register();
                new ElasticWebbing().Register();
                ModifierRuntime.Available = true;
            }
            catch {
                _harmony.UnpatchSelf();
                _harmony = null;
                throw;
            }
        }

        private void Awake() {
            if (ModifierRuntime.Available && _menu == null)
                _menu = gameObject.AddComponent<ModifierMenu>();
        }

        public override void Unload() {
            if (_harmony == null)
                return;
            if (_menu != null) {
                _menu.enabled = false;
                Destroy(_menu);
                _menu = null;
            }

            MenuVersionHint.Clear();
            ModifierRuntime.Available = false;
            if (ModifierRuntime.Current != null)
                ModifierRuntime.Current.Close();
            ModifierRegistry.Clear();
            ExampleModifier.ReleaseIcon();
            _harmony.UnpatchSelf();
            _harmony = null;
        }
    }

    [HarmonyPatch]
    internal static class LevelChanges {
        private static IEnumerable<MethodBase> TargetMethods() {
            foreach (string name in new[] {
                         "SetLevelByGameMode", "SetModSurvivalLevel",
                         "ResetAllSurvivalModifiers", "ResetAllVersusModifiers", "ResetAllWaveModifiersClientRpc",
                         "ResetAllVersusModifiersClientRpc", "ModSyncResponceClientRpc", "ReturnLastModifiersSettings"
                     })
                yield return AccessTools.DeclaredMethod(typeof(ModifierManager), name);
        }

        private static void Postfix(ModifierManager __instance) => ModifierRuntime.Observe(__instance);
    }

    [HarmonyPatch]
    internal static class NetworkTransition {
        private static IEnumerable<MethodBase> TargetMethods() {
            foreach (string name in new[] { "StartServer", "StartClient", "Shutdown" })
                yield return AccessTools.DeclaredMethod(typeof(NetworkManager), name);
        }

        private static void Prefix(out bool __state) {
            __state = false;
            Begin(ref __state);
        }

        internal static void Begin(ref bool state) {
            ++ModifierRuntime.NetworkTransitions;
            state = true;
            if (ModifierRuntime.Current != null)
                ModifierRuntime.Current.Close();
        }

        private static void Finalizer(bool __state) => End(__state);

        internal static void End(bool transitioned) {
            if (transitioned)
                --ModifierRuntime.NetworkTransitions;
        }
    }

    [HarmonyPatch(typeof(ILobbyManager), "set_LobbyState")]
    internal static class LobbyChange {
        private static void Prefix(LobbyState __0, out bool __state) {
            __state = false;
            if (__0 != LobbyState.local)
                NetworkTransition.Begin(ref __state);
        }

        private static void Finalizer(bool __state) => NetworkTransition.End(__state);
    }

    [HarmonyPatch(typeof(NetworkManager), "HandleApproval")]
    internal static class ClientApproval {
        private static void Prefix(NetworkManager __instance, ulong ownerClientId, bool approved, out bool __state) {
            __state = false;
            if (approved && ownerClientId != __instance.ServerClientId)
                NetworkTransition.Begin(ref __state);
        }

        private static void Finalizer(bool __state) => NetworkTransition.End(__state);
    }
}