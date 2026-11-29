# Modifier API reference

Register an `IModifier` with `ModifierRegistry.Register(definition)` or `definition.Register()` during Silk initialization. Its key identifies a persistent declaration. Each eligible native manager gets its own game modifier, and the declaration can supply behaviours for several systems. Levels, dispatch and perk offers are scoped to local survival.

## A jump-only modifier

```csharp
using ModModWebbed.API;

public sealed class SpringLegs : MovementModifier {
    public override string Key => "sample.springLegs";
    public override string Title => "Spring Legs";
    public override string Description => "Adds 15% jump force per level.";
    public override int MaxLevel => 3;
    public override float ModifyJumpForce(SpiderController spider, float force, int level)
        => force * (1f + 0.15f * level);

    public override void Configure(ModifierBuilder builder) => builder
        .WithMinimumWave(3)
        .WithPrerequisite("sample.basicLegs", 1)
        .WithRarity(ModifierRarity.Uncommon);
}
```

This example needs a registered `sample.basicLegs` with an active survival level before the game offers Spring Legs. Remove that prerequisite for a standalone modifier. `ModifierBase` supplies default metadata and an empty Configure callback. MovementModifier, WeaponModifier, ProjectileModifier, WebModifier, DamageModifier, ExplosionModifier and EnemyModifier provide identity or empty behaviour methods. Add interfaces directly to combine behaviours.

## Registration and metadata

| Builder method | Effect |
| --- | --- |
| WithTitle, WithDescription, WithDescriptionPlus | Literal fallback or an existing I2 LocalizedString. DescriptionPlus is the upgrade text. |
| WithIcon, WithMaxLevel | Assign a Sprite and a cap of at least one. |
| WithLocale | Accepts a ModifierLocale dictionary, a JSON file path, or an Assembly and manifest resource name. |
| WithSurvival, WithVersus, WithMapEditor, WithCustomTiers | Native registration supports survival definitions. The other modes use built-in serialization IDs. |
| WithBehaviour | Set the behaviour object or add the level notification delegate. These overloads occupy separate slots. |
| Build, RegisterNative | Consume the builder. Build returns a standalone Modifier. RegisterNative attaches the modifier to the current eligible manager. |
| WithWeight | Relative selection weight. Zero excludes the perk. Rejects negative values, NaN and infinity. |
| WithRarity | Assigns a weight of 1, 0.5 or 0.25 for Common, Uncommon or Rare. The last rarity or weight call determines the weight. |
| WithMinimumWave, WithMaximumWave | Inclusive wave bounds. |
| WithPrerequisite(key, level) | Requires an active modifier at or above the specified level. Multiple keys form a progression tree. |
| WithIncompatibleModifier(key) | While either modifier is active the other cannot be offered. Works with native modifier keys. |
| WithUnique | Stops offering the perk after the first level. |
| WithAvailability | Receives the current SurvivalMode and returns whether the perk is eligible. A thrown exception excludes that candidate for the offer. |

The coroutine evaluates eligibility before deciding whether to display perks. It keeps the same candidates across the reveal delay. Native weighting remains uniform for unconfigured modifiers. Weighted draws retain the native single retry on duplicates, preserving the card count even for a one-perk pool. Eligibility applies to offers. The Insert menu can still activate a modifier directly for testing.

## Gameplay callback coverage

| Interface | Inputs and behaviour |
| --- | --- |
| INativeLevelModifier | Native key, current query result and custom level. Returns the effective level. |
| IMovementModifier, IGravityModifier | Ground force, jump force, air steering, velocity limits and airborne gravity. |
| IWeaponModifier, IProjectileModifier, IWebModifier | Weapon use, player projectile launches and web physics. |
| IDamageModifier, IDamageTimingModifier, IExplosionModifier | Direct hits, attribution, shield and stun timing, and native blast processing. |
| IEnemyModifier | Component, EnemyProperty, current float and level. MovementForce applies to Wasp, Roller, Khepri and Whisp locomotion. AttackCooldown and EngagementRange apply at verified AI field reads for Wasp, Khepri, Whisp and Turret. SpeedLimit changes the native integer damping threshold on EnemyHealthSystem. ImpactMultiplier changes its native impact response after the feeble-enemies adjustment. |
| ISpawnModifier | SpawnProperty, current float, wave and level. EnemyBatchDelay is the inter-batch wait. ConcurrentEnemyThreshold changes the outer native live-enemy check, rounded to 1–64 when modified. Native burst rules and pending spawn effects still apply. WeaponRespawnDelay changes the scheduled replacement delay after native perk adjustments. Modified delays are at least 0.1 seconds. |
| ISpawnSelectionModifier | AllowEnemy filters positive-cost candidates within the native wave and remaining budget. AllowWeapon filters the current survival pool before the native rarity draw. An empty enemy pool ends the batch. An empty weapon pool falls back to the original choices so the spawner receives a prefab. Treat supplied candidate definitions as read-only. |
| IWaveModifier | EnemyBudget changes the initial spend for a wave. Custom values are bounded by the greater of 4096 and the native budget. ExtraLifeReward changes the number of lives granted on a perk wave, bounded by missing lives. Neither hook advances waves or spawns enemies directly. |
| IPerkChoiceModifier | Return the desired number of map/perk pairs, 1–9, from the incoming count and level. |
| IModifierLifecycle, IWaveLifecycle, IPlayerLifecycle | Effective level transitions, wave start/completion, and player body spawn/death. |

Enemy movement uses force and velocity damping. There is no universal enemy acceleration stat, numerical health pool or shared detection radius. The game uses per-brain engagement tests. Weapon pickups use the weapon spawner. The inspected survival pipeline exposes no independent generic pickup schedule. Parkour and versus spawning use additional game-specific paths.

Property transforms compose in registration order. An inactive modifier receives no gameplay callback. Return the supplied value for properties you leave alone. The dispatcher contains third-party exceptions and rejects non-finite numerical results. See the individual references for each property's bounds and ownership rules.

## Resources

Use `SpriteLoader.LoadSprite(path)` or `LoadEmbeddedSprite(assembly, resourceName)` in the ModModWebbed.Utilities namespace. Cache the resulting Sprite and destroy both it and its texture when your mod unloads. ModifierLocale and LocaleLoader are in ModModWebbed.API. JSON maps language codes to Title, Description and DescriptionPlus. A missing translation falls back to the English entry, then literal metadata. Both the native cards and the Insert menu resolve the same I2 terms.

[Weapon callbacks](weapon-modifiers.md) · [Projectile and web callbacks](projectile-and-web-modifiers.md) · [Damage, gravity, explosions and lifecycle](damage-lifecycle-physics.md)
