#nullable enable
using ModModWebbed.API;
using ModModWebbed.Utilities;
using UnityEngine;

namespace ModModWebbed {
    public class EnhancedMovement : IMovementModifier {
        public string Key => "modmodwebbedup.enhancedMovement";
        public string Title => "Enhanced Movement";
        public string Description => "Increases movement speed and jump force.";
        public string DescriptionPlus => string.Empty;
        public int MaxLevel => 5;
        private Sprite? _icon;

        internal void ReleaseIcon() {
            if (_icon == null) return;
            var texture = _icon.texture;
            UnityEngine.Object.Destroy(_icon);
            UnityEngine.Object.Destroy(texture);
            _icon = null;
        }

        public Sprite Icon {
            get {
                if (_icon == null)
                    _icon = SpriteLoader.LoadEmbeddedSprite("toggle");

                return _icon;
            }
        }

        public ModifierLocale Locale => LocaleLoader.LoadEmbedded(
            typeof(EnhancedMovement).Assembly,
            "ModModWebbed.Localization.enhancedMovement.json"
        );

        public void Configure(ModifierBuilder builder) {
            builder
                .WithMaxLevel(MaxLevel)
                .WithSurvival(true)
                .WithDescriptionPlus(string.Empty)
                .WithLocale(Locale);
        }
        
        public float ModifyMovementForce(
            SpiderController spider, float force, int level
        ) => force * (1f + level * 0.25f);

        public float ModifyMaxGroundVelocity(
            SpiderController spider, float velocity, int level
        ) => velocity * (1f + level * 0.25f);

        public float ModifyJumpForce(
            SpiderController spider, float force, int level
        ) => force * (1f + level * 0.5f);

        public float ModifyAirControlForce(
            SpiderController spider, float force, int level
        ) => force;

        public float ModifyMaxAirVelocity(
            SpiderController spider, float velocity, int level
        ) => velocity;
    }
}