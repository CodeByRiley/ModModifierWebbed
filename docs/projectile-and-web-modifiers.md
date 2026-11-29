# Projectile and web callbacks

Both interfaces participate in registration-order dispatch for active local survival modifiers. Return the incoming value for properties your modifier leaves alone. Each callback receives the current level.

## Projectiles

Implement `IProjectileModifier.ModifyProjectileValue(ProjectileContext context, float value, int level)`. The context records the firing weapon and holder. Projectile is the spawned GameObject, except during BurstCount when the launcher has yet to create it. Ordinary implementations receive player shots. Implement `IEnemyProjectileModifier` to also receive supported launches by an identified EnemyWeaponManager. Unowned shots and attacks from enemy brains without a launcher are outside this dispatch.

| Property | When it applies |
| --- | --- |
| LaunchSpeed | Railvolver velocity assignment, in game units per second. |
| LaunchImpulse | Projectile launcher, burst launcher, disc launcher and Khepri staff. Preserves native direction and Rigidbody2D mass response. |
| Lifetime | On creation for a BasicProjectile with a positive native timer. Seconds. Zero disables that timer in the game. |
| SizeMultiplier | On creation, applied once to the instance's existing local scale. Starts at one and accepts 0.05 through 8. |
| HitForce | Native RailShot power or EnergyBall damageForce on creation. |
| BounceCount | Railvolver wall reflections after the native mirror-lasers calculation. Rounded to 0–2, the two reflection slots implemented by RailShot. |
| BurstCount | Number of objects created by a burst launcher. Rounded to 1–32. Native collision exclusions and ammo accounting still run. |

Bullet Time demonstrates both native launch mechanisms. Ricochet adds one wall reflection per level. Energy-field deflections use a separate native rule. The examined projectile paths do not have a common penetration budget or a shared spread angle. Burst-launcher torque rotates an already launched body.

## Webs

Implement `IWebModifier.ModifyWebValue(WebMaker web, WebProperty property, float value, int level)`.

| Property | When it applies |
| --- | --- |
| LaunchDistance | Reach of the aiming indicator, shot raycast and missed-shot endpoint. Changed ranges have a 200-unit minimum because the last native assist cast starts 200 units from the player. |
| PullForce | Force applied during the native physics step, including the game's own power-web perk, initial boost and reaction on the attached rigidbody. |
| AttachmentCooldown | Seconds until the next airborne web launch. The game computes its native delay first. Ground jump timing is independent. |

Elastic Webbing adds 20% reach per level. The game pulls the spider toward an attachment point. The inspected WebMaker has no independent maximum rope length after attachment, timed web expiry, or retraction-speed field.

## Validation

Checked the installed game assembly for launch call sites, field accessibility, the web cooldown write, and native rail reflection flags. A headless run loaded the mod and installed its Harmony patches. Offline survival verification of trajectories, reflections, perk selection and web physics remains pending.
