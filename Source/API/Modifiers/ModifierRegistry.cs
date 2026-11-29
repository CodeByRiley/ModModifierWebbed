using UnityEngine;

namespace ModModWebbed.API {
    public static class ModifierRegistry {
        private static readonly List<IModifier> Definitions = new List<IModifier>();
        private static readonly HashSet<string> Keys = new HashSet<string>(StringComparer.Ordinal);

        public static void Register(IModifier modifier) {
            if (modifier == null)
                throw new ArgumentNullException(nameof(modifier));
            ModifierBuilder.ValidateKey(modifier.Key);
            if (!Keys.Add(modifier.Key))
                throw new InvalidOperationException($"Modifier '{modifier.Key}' is already registered.");
            Definitions.Add(modifier);
        }

        internal static void RegisterAll(ModifierManager manager) {
            if (!ReferenceEquals(manager, ModifierManager.instance) || !ModifierRuntime.Available ||
                ModifierRuntime.NetworkTransitions != 0 || !ModifierBindings.IsLocalSession ||
                ModifierBindings.PreviousState(manager) != null)
                return;

            // Declarations made by Configure belong to the next manager.
            int count = Definitions.Count;
            for (int i = 0; i < count; ++i) {
                var definition = Definitions[i];
                ModifierBuilder builder = null;
                try {
                    builder = new ModifierBuilder(definition.Key)
                              .WithTitle(definition.Title)
                              .WithDescription(definition.Description)
                              .WithDescriptionPlus(definition.DescriptionPlus)
                              .WithMaxLevel(definition.MaxLevel)
                              .WithIcon(definition.Icon);

                    if (definition.Locale != null)
                        builder.WithLocale(definition.Locale);

                    definition.Configure(builder);

                    if (definition is IModifierBehaviour behaviour)
                        builder.WithBehaviour(behaviour);

                    builder.RegisterNative();
                } catch (Exception error) {
                    builder?.Discard();

                    Debug.LogException(new InvalidOperationException(
                                           $"Could not register '{definition.Key}'.", error
                                       ));
                }
            }
        }

        internal static void Clear() {
            Definitions.Clear();
            Keys.Clear();
        }
    }
}
