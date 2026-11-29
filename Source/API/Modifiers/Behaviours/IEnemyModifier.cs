using UnityEngine;

namespace ModModWebbed.API {
    public enum EnemyProperty { MovementForce, AttackCooldown, EngagementRange, SpeedLimit, ImpactMultiplier }

    public interface IEnemyModifier : IModifierBehaviour {
        float ModifyEnemyValue(Component enemy, EnemyProperty property, float value, int level);
    }

    public enum SpawnProperty { EnemyBatchDelay, ConcurrentEnemyThreshold, WeaponRespawnDelay }
    public interface ISpawnModifier : IModifierBehaviour {
        float ModifySpawnValue(SpawnProperty property, float value, int wave, int level);
    }

    public interface ISpawnSelectionModifier : IModifierBehaviour {
        bool AllowEnemy(SurvivalEnemy candidate, int wave, int level);
        bool AllowWeapon(SpawnableWeapon candidate, bool rare, int wave, int level);
    }

    public enum WaveProperty { EnemyBudget, ExtraLifeReward }
    public interface IWaveModifier : IModifierBehaviour {
        float ModifyWaveValue(WaveProperty property, float value, int wave, int level);
    }
}
