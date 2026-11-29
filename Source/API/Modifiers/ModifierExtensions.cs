namespace ModModWebbed.API {
    public static class ModifierExtensions {
        public static void Register(this IModifier modifier) {
            ModifierRegistry.Register(modifier);
        }
    }
}