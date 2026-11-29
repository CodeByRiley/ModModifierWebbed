using System.Reflection;
using System.Text;
using I2.Loc;
using ModModWebbed.API;
using UnityEngine;

namespace ModModWebbed.API {
    public partial class ModifierBuilder {
        private ModifierData _definition;
        private Action<Modifier, GameMode, int, int> _onChange;
        private IModifierBehaviour _behaviour;

        private ModifierData Data =>
            _definition ?? throw new InvalidOperationException("This definition has already been built.");

        private ModifierLocale _locale;
        private string _title;
        private string _description;
        private string _descriptionPlus;

        internal static void ValidateKey(string key) {
            if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) > 61)
                throw new ArgumentException("Supply a nonblank key of at most 61 UTF-8 bytes.", nameof(key));
        }

        public ModifierBuilder(string key) {
            ValidateKey(key);
            _definition = ScriptableObject.CreateInstance<ModifierData>();
            Data.key = key;
            Data.maxLevel = 1;
            Data.survival = true;
        }

#region With Helpers

        public ModifierBuilder WithMaxLevel(int level) {
            Data.maxLevel = Mathf.Max(1, level);
            return this;
        }

        public ModifierBuilder WithIcon(Sprite icon) {
            Data.icon = icon;
            return this;
        }

        public ModifierBuilder WithTitle(string title) {
            Data.name = title;
            _title = title;
            return this;
        }

        public ModifierBuilder WithTitle(LocalizedString title) {
            Data.title = title;
            _title = null;
            return this;
        }

        public ModifierBuilder WithDescription(string description) {
            _ = Data;
            _description = description;
            return this;
        }

        public ModifierBuilder WithDescription(LocalizedString description) {
            Data.description = description;
            _description = null;
            return this;
        }

        public ModifierBuilder WithDescriptionPlus(string description) {
            _ = Data;
            _descriptionPlus = description;
            return this;
        }

        public ModifierBuilder WithDescriptionPlus(LocalizedString description) {
            Data.descriptionPlus = description;
            _descriptionPlus = null;
            return this;
        }

        public ModifierBuilder WithLocale(string path) {
            return WithLocale(LocaleLoader.Load(path));
        }

        public ModifierBuilder WithLocale(
            Assembly assembly, string resource
        ) {
            return WithLocale(
                LocaleLoader.LoadEmbedded(assembly, resource)
            );
        }

        public ModifierBuilder WithLocale(ModifierLocale locale) {
            if (_definition == null)
                throw new InvalidOperationException(
                    "This definition has already been built."
                );

            _locale = locale
                      ?? throw new ArgumentNullException(nameof(locale));

            return this;
        }

        public ModifierBuilder WithSurvival(bool enabled) {
            Data.survival = enabled;
            return this;
        }

        public ModifierBuilder WithVersus(bool enabled) {
            Data.versus = enabled;
            return this;
        }

        public ModifierBuilder WithMapEditor(bool enabled) {
            Data.mapEditor = enabled;
            return this;
        }

        public ModifierBuilder WithCustomTiers(bool enabled) {
            Data.customTiers = enabled;
            return this;
        }

        public ModifierBuilder WithBehaviour(Action<Modifier, GameMode, int, int> onLevelChanged) {
            if (_definition == null)
                throw new InvalidOperationException("This definition has already been built.");
            _onChange = onLevelChanged ?? throw new ArgumentNullException(nameof(onLevelChanged));
            return this;
        }

        public ModifierBuilder WithBehaviour(IModifierBehaviour behaviour) {
            if (_definition == null)
                throw new InvalidOperationException("This definition has already been built.");
            _behaviour = behaviour ?? throw new ArgumentNullException(nameof(behaviour));
            return this;
        }

#endregion

        private void ApplyLocale() {
            if (_title != null || string.IsNullOrEmpty(Data.title.mTerm)) {
                Data.title = ModifierLocalization.Register(
                    Data.key,
                    "Title",
                    _title ?? Data.key,
                    _locale,
                    translation => translation.Title
                );
            }

            if (_description != null || string.IsNullOrEmpty(Data.description.mTerm)) {
                Data.description = ModifierLocalization.Register(
                    Data.key,
                    "Description",
                    _description,
                    _locale,
                    translation => translation.Description
                );
            }

            if (_descriptionPlus != null || string.IsNullOrEmpty(Data.descriptionPlus.mTerm)) {
                Data.descriptionPlus = ModifierLocalization.Register(
                    Data.key,
                    "DescriptionPlus",
                    _descriptionPlus,
                    _locale,
                    translation => translation.DescriptionPlus
                );
            }
        }

        internal void Discard() {
            if (_definition != null)
                UnityEngine.Object.Destroy(_definition);
            _definition = null;
        }

        public Modifier Build() {
            ApplyLocale();

            var modifier = CreateModifier();
            _definition = null;

            return modifier;
        }

        public Modifier RegisterNative() {
            var scope = ModifierRuntime.ForRegistration(Data);

            ApplyLocale();

            var modifier = CreateModifier();

            scope.Add(modifier, _onChange, _behaviour);

            _definition = null;
            return modifier;
        }
    }
}