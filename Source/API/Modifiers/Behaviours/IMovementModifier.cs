namespace ModModWebbed.API {
    public interface IMovementModifier : IModifierBehaviour {
        float ModifyMovementForce(SpiderController spider, float force, int level);
        float ModifyJumpForce(SpiderController spider, float force, int level);
        float ModifyAirControlForce(SpiderController spider, float force, int level);
        float ModifyMaxAirVelocity(SpiderController spider, float speed, int level);
        float ModifyMaxGroundVelocity(SpiderController spider, float velocity, int level);
    }
}
