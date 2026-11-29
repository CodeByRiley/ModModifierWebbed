using UnityEngine;

namespace ModModWebbed.API {
    public enum ProjectileProperty {
        LaunchImpulse, LaunchSpeed, Lifetime, SizeMultiplier, HitForce, BounceCount, BurstCount, SpreadAngle
    }

    public readonly struct ProjectileContext {
        public Weapon Weapon { get; }
        public WeaponManager Shooter { get; }
        public GameObject Projectile { get; }
        public ProjectileProperty Property { get; }
        public bool PlayerFired { get; }

        internal ProjectileContext(Weapon weapon, WeaponManager shooter, GameObject projectile, ProjectileProperty property) {
            Weapon = weapon;
            Shooter = shooter;
            Projectile = projectile;
            Property = property;
            PlayerFired = shooter is SpiderWeaponManager;
        }
    }

    public interface IProjectileModifier : IModifierBehaviour {
        float ModifyProjectileValue(ProjectileContext context, float value, int level);
    }

    // Explicit opt-in for launches from a known enemy weapon holder.
    public interface IEnemyProjectileModifier : IProjectileModifier { }
}
