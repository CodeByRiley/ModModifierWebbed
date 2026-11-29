using ModModWebbed.API;

namespace ModModWebbed.Examples {
    internal sealed class BulletTime : ExampleModifier, IProjectileModifier {
        protected override string Id => "bulletTime";
        public override string Title => "Bullet Time";
        public override string Description => "Player projectiles launch more slowly.";
        public override string DescriptionPlus => "Further reduces launch speed.";
        public float ModifyProjectileValue(ProjectileContext context, float value, int level) =>
            context.Property == ProjectileProperty.LaunchImpulse || context.Property == ProjectileProperty.LaunchSpeed
                ? value / (1f + level * 0.25f) : value;
    }

    internal sealed class Ricochet : ExampleModifier, IProjectileModifier {
        protected override string Id => "ricochet";
        public override string Title => "Ricochet";
        public override string Description => "Player rail shots can bounce once more.";
        public override string DescriptionPlus => "Allows a second bounce.";
        public override int MaxLevel => 2;
        public float ModifyProjectileValue(ProjectileContext context, float value, int level) =>
            context.Property == ProjectileProperty.BounceCount ? value + level : value;
    }
}
