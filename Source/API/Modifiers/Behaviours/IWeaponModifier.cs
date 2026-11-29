namespace ModModWebbed.API {
    public enum WeaponProperty {
        AmmoCapacity, AmmoConsumption, FireCooldown, ReloadDuration, RecoilForce, ChargeDuration, BeamDuration, FuseDuration
    }

    public interface IWeaponModifier : IModifierBehaviour {
        float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level);
    }
}
