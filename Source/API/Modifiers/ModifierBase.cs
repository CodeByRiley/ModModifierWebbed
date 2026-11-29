using ModModWebbed.API.Utilities;
using UnityEngine;

namespace ModModWebbed.API {
    public abstract class ModifierBase : IModifier {
        public abstract string Key { get; }
        public abstract string Title { get; }
        public virtual string Description => string.Empty;
        public virtual string DescriptionPlus => Description;
        public virtual int MaxLevel => 1;
        public virtual Sprite Icon => null;
        public virtual ModifierLocale Locale => null;
        public virtual void Configure(ModifierBuilder builder) { }
    }

    public abstract class MovementModifier : ModifierBase, IMovementModifier {
        public virtual float ModifyMovementForce(SpiderController spider, float force, int level) => force;
        public virtual float ModifyJumpForce(SpiderController spider, float force, int level) => force;
        public virtual float ModifyAirControlForce(SpiderController spider, float force, int level) => force;
        public virtual float ModifyMaxAirVelocity(SpiderController spider, float speed, int level) => speed;
        public virtual float ModifyMaxGroundVelocity(SpiderController spider, float velocity, int level) => velocity;
    }

    public abstract class WeaponModifier : ModifierBase, IWeaponModifier {
        public virtual float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level) => value;
    }

    public abstract class ProjectileModifier : ModifierBase, IProjectileModifier {
        public virtual float ModifyProjectileValue(ProjectileContext context, float value, int level) => value;
    }

    public abstract class WebModifier : ModifierBase, IWebModifier {
        public virtual float ModifyWebValue(WebMaker web, WebProperty property, float value, int level) => value;
    }

    public abstract class DamageModifier : ModifierBase, IDamageModifier {
        public virtual void ModifyDamage(HealthSystem target, DamageContext context, int level) { }
    }

    public abstract class ExplosionModifier : ModifierBase, IExplosionModifier {
        public virtual float ModifyExplosionValue(Explosion explosion, ExplosionProperty property, float value, int level) => value;
    }

    public abstract class EnemyModifier : ModifierBase, IEnemyModifier {
        public virtual float ModifyEnemyValue(Component enemy, EnemyProperty property, float value, int level) => value;
    }
}
