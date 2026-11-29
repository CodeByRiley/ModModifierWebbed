using ModModWebbed.API;
using ModModWebbed.Utilities;
using UnityEngine;

namespace ModModWebbed.Examples {
    internal abstract class ExampleModifier : IModifier {
        protected abstract string Id { get; }
        public string Key => "modmodwebbedup." + Id;
        public abstract string Title { get; }
        public abstract string Description { get; }
        public abstract string DescriptionPlus { get; }
        public virtual int MaxLevel => 3;
        private ModifierLocale _locale;
        private static Sprite _icon;
        public Sprite Icon => _icon ? _icon : (_icon = SpriteLoader.LoadEmbeddedSprite("toggleon"));
        public ModifierLocale Locale => _locale ??= LocaleLoader.LoadEmbedded(typeof(ExampleModifier).Assembly,
            $"ModModWebbed.Localization.{Id}.json");
        public virtual void Configure(ModifierBuilder builder) { }

        internal static void ReleaseIcon() {
            if (!_icon) return;
            var texture = _icon.texture;
            UnityEngine.Object.Destroy(_icon);
            UnityEngine.Object.Destroy(texture);
            _icon = null;
        }
    }

    internal sealed class DeepPockets : ExampleModifier, IWeaponModifier {
        protected override string Id => "deepPockets";
        public override string Title => "Deep Pockets";
        public override string Description => "New weapons hold 25% more ammunition.";
        public override string DescriptionPlus => "Adds another 25% of starting capacity.";
        public float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level) =>
            property == WeaponProperty.AmmoCapacity ? value * (1f + 0.25f * level) : value;
    }

    internal sealed class Overclocked : ExampleModifier, IWeaponModifier {
        protected override string Id => "overclocked";
        public override string Title => "Overclocked";
        public override string Description => "Supported player weapons reload and cycle faster.";
        public override string DescriptionPlus => "Adds another 20% to cycling speed.";
        public float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level) =>
            weapon.equipped && weapon.owner is SpiderWeaponManager &&
            (property == WeaponProperty.FireCooldown || property == WeaponProperty.ReloadDuration)
                ? value / (1f + 0.2f * level) : value;
    }

    internal sealed class Superconductor : ExampleModifier, IWeaponModifier {
        protected override string Id => "superconductor";
        public override string Title => "Superconductor";
        public override string Description => "Player laser cannon beams last 25% longer.";
        public override string DescriptionPlus => "Adds another 25% of beam duration.";
        public float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level) =>
            property == WeaponProperty.BeamDuration && weapon.equipped && weapon.owner is SpiderWeaponManager
                ? value * (1f + 0.25f * level) : value;
    }
}
