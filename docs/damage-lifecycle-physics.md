# Damage, movement, explosions and lifecycle

## Damage

Implement `IDamageModifier.ModifyDamage(HealthSystem target, DamageContext context, int level)` to observe an attempted direct hit on a spider or enemy. The callback runs before the target resolves immunity, shield consumption, impact or death. Set `Cancelled` to skip that hit, including its shield loss. Set `Force`, `Point`, or `Stun` to change the arguments passed on. Cancelling ends the chain. A thrown callback discards its pending edits. Each invalid vector keeps its previous value.

`Shielded` and `Immune` describe the target at dispatch. Enemy direct-damage immunity includes the native ignoreDirectDamage setting. `Source` identifies the immediate component for Explosion, RailShot, EnergyBall, LaserCannon and spider afterlife damage. Other callers supply null. A projectile or explosion may expose an owner ID. The source is the object that delivered the hit and can differ from its owner.

Heavy Impact scales direct force on enemies. Native spider damage consumes a shield or triggers the death effect. Enemy damage applies an impulse and consumes a shield or triggers an explosion. The public callback runs on the direct method only. Downstream audiovisual RPCs and the secondary impact of breaking a spider shield do not dispatch it again. Independent collision hits remain independent calls. Environmental disintegration and impact-only attacks are separate native operations.

`IDamageTimingModifier.ModifyDuration(target, timing, seconds, level)` accepts finite, nonnegative seconds. PlayerStun changes the incoming stun duration before the native stacking rule and one-second cap. ShieldImmunity changes the grace period when either a spider or an enemy breaks a shield. Glass Cannon combines the shield timing interface with weapon cycling.

## Airborne gravity

`IGravityModifier.ModifyAirGravityScale(spider, scale, level)` transforms the native body stabilizer's airborne gravity multiplier when the game applies it. The input includes the lightweight perk. Featherweight also implements IMovementModifier to improve airborne steering.

## Lifecycle

| Interface | Callbacks and timing |
| --- | --- |
| IModifierLifecycle | OnEnabled(level) then OnLevelChanged(0, level) on activation. Each later transition reports previous and current levels. OnLevelChanged(previous, 0) then OnDisabled() on deactivation. |
| IWaveLifecycle | OnWaveStarted(wave, level) after the native in-progress flag is set. OnWaveCompleted(wave, level) when the completion coroutine clears it, before advancing the wave or presenting a perk. Failure and cancellation of a wave do not award completion. |
| IPlayerLifecycle | OnPlayerSpawned(player, level) after initialization of a spider body, including replacement bodies on respawn. OnPlayerDied(player, level) when that body enters normal or astral death through ExplodeInDirection. |

Gameplay events require an active local survival modifier. Level notifications use the runtime's ordered transition queue. Lifecycle observers use the effective survival level, with zero outside the active mode. A manager close queues a final transition to zero. Use OnDisabled to release references and clear per-run state. The existing builder level notification continues reporting native wave and versus level changes.

Second Wind counts completed waves while active. At levels one, two and three, it grants a native shield every three, two or one completed waves respectively. Disabling the modifier clears partial progress.

## Explosions

`IExplosionModifier.ModifyExplosionValue(explosion, property, value, level)` runs on an instance after its native Start has applied perks. It supplies the explosion component, including its native explosionOwnerId. LethalRadius and PlayerLethalRadius are the two native distance checks, ImpactRadius is the overlap query, and ImpactForce is the base knockback before distance scaling. ActiveSeconds changes both the light fade denominator and the end of host damage processing. Native ignorePerks explosions retain their original settings.

Chain Reaction expands the three radii together. It creates no new explosions. The native game retains responsibility for collision layers, disarms, audiovisual effects, damage ownership and chain reactions. A duration change applies to the damage window, and a radius change applies to physics without rescaling art.

## Verified in SpiderHeck

A headless game run used the native input manager to join a local gamepad player and started survival. The native eligible perk pool contained all twelve example keys, each with a valid sprite. A test explosion in active survival changed its impact radius from 20 to 26 at Chain Reaction level two. During wave one, calling the native airborne gravity setter on the spawned spider changed its gravity from 2.5 to 1.785714 at Featherweight level two. A direct hit on the shielded spider consumed its shield and produced 0.125 seconds of immunity at Glass Cannon level one. Stopping the mode reset Second Wind from level one to zero.

These checks exercised native registration and selected gameplay paths. They did not verify visual card rendering, every damage source, all wave lifecycle notifications or Second Wind's periodic reward.
