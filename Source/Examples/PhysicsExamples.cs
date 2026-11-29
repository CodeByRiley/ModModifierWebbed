using ModModWebbed.API;
using ModModWebbed.API.Utilities;

namespace ModModWebbed.Examples {
    internal sealed class Featherweight : ExampleModifier, IGravityModifier, IMovementModifier {
        protected override string Id => "featherweight";
        public override string Title => "Featherweight";
        public override string Description => "Fall more slowly and steer harder in midair.";
        public override string DescriptionPlus => "Further reduces airborne gravity and improves steering.";
        public float ModifyAirGravityScale(SpiderController spider, float value, int level) => value / (1f + level * 0.2f);
        public float ModifyAirControlForce(SpiderController spider, float value, int level) => value * (1f + level * 0.2f);
        public float ModifyMovementForce(SpiderController spider, float value, int level) => value;
        public float ModifyJumpForce(SpiderController spider, float value, int level) => value;
        public float ModifyMaxGroundVelocity(SpiderController spider, float value, int level) => value;
        public float ModifyMaxAirVelocity(SpiderController spider, float value, int level) => value;
    }

    internal sealed class HeavyImpact : ExampleModifier, IDamageModifier {
        protected override string Id => "heavyImpact";
        public override string Title => "Heavy Impact";
        public override string Description => "Direct hits on enemies apply more knockback.";
        public override string DescriptionPlus => "Adds another 25% to enemy hit force.";
        public void ModifyDamage(HealthSystem target, DamageContext context, int level) {
            if (target is EnemyHealthSystem) context.Force *= 1f + level * 0.25f;
        }
    }

    internal sealed class GlassCannon : ExampleModifier, IWeaponModifier, IDamageTimingModifier {
        protected override string Id => "glassCannon";
        public override string Title => "Glass Cannon";
        public override string Description => "Cycle weapons faster, but lose protection sooner after a shield breaks.";
        public override string DescriptionPlus => "Increases cycling speed and shortens shield immunity further.";
        public float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level) =>
            weapon.equipped && weapon.owner is SpiderWeaponManager &&
            (property == WeaponProperty.ReloadDuration || property == WeaponProperty.FireCooldown)
                ? value / (1f + level * 0.3f) : value;
        public float ModifyDuration(HealthSystem target, DamageTiming timing, float seconds, int level) =>
            target is SpiderHealthSystem && timing == DamageTiming.ShieldImmunity ? seconds / (1 + level) : seconds;
    }

    internal sealed class ChainReaction : ExampleModifier, IExplosionModifier {
        protected override string Id => "chainReaction";
        public override string Title => "Chain Reaction";
        public override string Description => "Explosions reach 15% farther.";
        public override string DescriptionPlus => "Adds another 15% to blast radii.";
        public float ModifyExplosionValue(Explosion explosion, ExplosionProperty property, float value, int level) =>
            property == ExplosionProperty.ImpactRadius || property == ExplosionProperty.LethalRadius ||
            property == ExplosionProperty.PlayerLethalRadius ? value * (1f + 0.15f * level) : value;
    }

    internal sealed class SecondWind : ExampleModifier, IWaveLifecycle, IModifierLifecycle {
        protected override string Id => "secondWind";
        public override string Title => "Second Wind";
        public override string Description => "Every three completed waves, grant living players a shield.";
        public override string DescriptionPlus => "Reduces the number of waves needed by one.";
        private int _completed;
        public void OnEnabled(int level) => _completed = 0;
        public void OnLevelChanged(int previous, int current) { }
        public void OnDisabled() => _completed = 0;
        public void OnWaveStarted(int wave, int level) { }
        public void OnWaveCompleted(int wave, int level) {
            if (++_completed < 4 - level) return;
            _completed = 0;
            foreach (var player in SpiderHealthSystem.s_activeSpiders)
                if (player && !player.dead && !player.astralDead) player.EnableShield();
        }
    }
}
