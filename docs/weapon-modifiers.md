# Weapon behaviours

Implement `IWeaponModifier` on a registered modifier to transform weapon values in local survival. Each callback receives the weapon, the property being evaluated, the result from earlier registered modifiers, and the current level. Return the incoming value for properties outside your modifier's scope.

```csharp
public float ModifyWeaponValue(Weapon weapon, WeaponProperty property, float value, int level) {
    if (property == WeaponProperty.ReloadDuration &&
        weapon.equipped && weapon.owner is SpiderWeaponManager)
        return value / (1f + 0.2f * level);
    return value;
}
```

| Property | Units and timing | Implemented coverage |
| --- | --- | --- |
| AmmoCapacity | Ammo units, after native starting ammo perks. Sets capacity and starting ammo together. | Weapons that call the base Weapon.Start. At this point a spawned pickup may have no owner. |
| AmmoConsumption | Units spent per native deduction. Zero permits a free use. | Projectile and burst launchers, base shotgun, railvolver, disc launcher, Khepri staff, death ray, death cube, laser cannon, boom spear and particle blade. |
| FireCooldown | Seconds between shots or after the beam ends. | Railvolver and laser cannon. |
| ReloadDuration | Seconds until the weapon is ready again. | Projectile and burst launchers, disc launcher and the base shotgun reload path. |
| RecoilForce | Magnitude of the weapon's native firing recoil. Zero suppresses it. | Projectile and burst launchers, disc launcher, railvolver, death ray, Khepri staff and shotgun firing paths. |
| ChargeDuration | Seconds until the staff is charged. | Khepri staff. |
| BeamDuration | Seconds per activation, including the native beaming-tech bonus. | Laser cannon. Both active and cooldown deadlines use the same result. |

These callbacks reject negative values, NaN and infinity. Capacity and durations also require a positive value. When a callback throws or returns an invalid result the next modifier receives the last accepted value. An equipped weapon may belong to an enemy. Inspect the holder when designing player-only effects.

AutoShotgun's coroutine has its own ammo deduction and timers. Those use sites are outside the current hooks. The weapon hierarchy has no shared timer for arbitrary weapon lifetime. BeamDuration describes the active laser beam specifically.

Deep Pockets demonstrates a spawn-time effect that applies before pickup. Overclocked and Superconductor demonstrate holder-specific effects at use time. Each example includes English and German perk text.

## Verification status

The weapon examples compile for net472. Inspection of the installed MyScriptAssembly.dll confirmed the twelve hooked ammo deductions and every targeted weapon field read. Offline survival testing is pending, including native perk interaction, ammo display, reload timing and beam expiry.
