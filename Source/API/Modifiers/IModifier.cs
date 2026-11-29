#nullable enable
using UnityEngine;

namespace ModModWebbed.API {
    public interface IModifier {
        string Key { get; }
        string Title { get; }
        string Description { get; }
        string DescriptionPlus { get; }
        int MaxLevel { get; }
        Sprite Icon { get; }
        ModifierLocale Locale { get; }
        void Configure(ModifierBuilder builder);
    }
}