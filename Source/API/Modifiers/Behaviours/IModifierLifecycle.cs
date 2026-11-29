namespace ModModWebbed.API {
    public interface IModifierLifecycle : IModifierBehaviour {
        void OnEnabled(int level);
        void OnLevelChanged(int previous, int current);
        void OnDisabled();
    }

    public interface ISurvivalSessionLifecycle : IModifierBehaviour {
        void OnSessionStarted(SurvivalMode mode, int level);
        void OnSessionEnded(SurvivalMode mode, int level);
    }

    public interface IPlayerRespawnLifecycle : IModifierBehaviour {
        void OnPlayerRespawned(SpiderHealthSystem player, int level);
    }

    public interface IWaveLifecycle : IModifierBehaviour {
        void OnWaveStarted(int wave, int level);
        void OnWaveCompleted(int wave, int level);
    }

    public interface IPlayerLifecycle : IModifierBehaviour {
        void OnPlayerSpawned(SpiderHealthSystem player, int level);
        void OnPlayerDied(SpiderHealthSystem player, int level);
    }
}
