namespace ModModWebbed.API {
    public interface IPerkChoiceModifier : IModifierBehaviour {
        int ModifyChoiceCount(int count, int level);
    }
}