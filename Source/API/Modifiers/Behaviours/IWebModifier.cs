namespace ModModWebbed.API {
    public enum WebProperty { LaunchDistance, PullForce, AttachmentCooldown }

    public interface IWebModifier : IModifierBehaviour {
        float ModifyWebValue(WebMaker web, WebProperty property, float value, int level);
    }
}
