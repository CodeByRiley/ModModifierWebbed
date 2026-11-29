using HarmonyLib;
using Unity.Netcode;

namespace ModModWebbed.API {
    internal static class ModifierBindings {
        // The Silk reference assembly exposes these fields, but the shipped game makes them private.
        internal static readonly AccessTools.FieldRef<ModifierManager, List<ModifierData>> Definitions =
            AccessTools.FieldRefAccess<ModifierManager, List<ModifierData>>("modifierData");
        internal static readonly AccessTools.FieldRef<ModifierManager, List<Modifier>> Instances =
            AccessTools.FieldRefAccess<ModifierManager, List<Modifier>>("_modifiers");
        internal static readonly AccessTools.FieldRef<ModifierManager, ModifierManager.NetworkModifier[]> PreviousState =
            AccessTools.FieldRefAccess<ModifierManager, ModifierManager.NetworkModifier[]>("_lastModsState");

        internal static readonly Action<ModifierManager, Modifier, GameMode, int> SetLocal =
            AccessTools.MethodDelegate<Action<ModifierManager, Modifier, GameMode, int>>(
                AccessTools.Method(typeof(ModifierManager), "SetLevelByGameMode"));

        internal static bool IsListening => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        internal static bool CanEditLevels {
            get {
                var network = NetworkManager.Singleton;
                return network == null || !network.IsListening || network.IsHost;
            }
        }

        internal static bool IsLocalSession {
            get {
                if (!IsListening)
                    return true;
                var net = NetworkManager.Singleton;
                var multiplayer = MultiplayerManager.Instance;
                return net.IsHost && multiplayer != null && multiplayer.LobbyManager != null
                    && multiplayer.LobbyManager.LobbyState == LobbyState.local
                    && net.ConnectedClientsIds.Count == 1 && net.ConnectedClientsIds[0] == net.ServerClientId;
            }
        }

        internal static int Level(Modifier mod, GameMode mode) {
            switch (mode) {
                case GameMode.Wave: return mod?.levelInSurvival ?? 0;
                case GameMode.Versus: return mod?.levelInVersus ?? 0;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }
    }
}
