namespace ModModWebbed.API {
    public interface INativeLevelModifier : IModifierBehaviour {
        int ModifyNativeLevel(string key, int currentLevel, int level);
    }
}
