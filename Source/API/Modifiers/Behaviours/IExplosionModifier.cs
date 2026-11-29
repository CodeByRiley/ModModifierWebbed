namespace ModModWebbed.API {
    public enum ExplosionProperty { PlayerLethalRadius, LethalRadius, ImpactRadius, ImpactForce, ActiveSeconds }
    public interface IExplosionModifier : IModifierBehaviour {
        float ModifyExplosionValue(Explosion explosion, ExplosionProperty property, float value, int level);
    }

    public interface IGravityModifier : IModifierBehaviour {
        float ModifyAirGravityScale(SpiderController spider, float scale, int level);
    }

    public enum DamageTiming { ShieldImmunity, PlayerStun }
    public interface IDamageTimingModifier : IModifierBehaviour {
        float ModifyDuration(HealthSystem target, DamageTiming timing, float seconds, int level);
    }
}
