# ModifierModifierWebbedUp

A Silk mod for SpiderHeck. Other mods can edit native modifier levels and register local wave modifiers from Unity’s main thread.

## In-game modifier menu

Press **Insert** to open or close the editor. Scroll the list, left-click a row to add one wave level, or right-click to subtract one. **Bypass max level** allows increases above the normal cap. Turning it off preserves existing levels. A network client can view the list, and the host can edit it. The menu follows the current manager, including newly registered custom modifiers.

The overlay uses the original ModifierModifier panel and toggle textures. [Original UI source](https://github.com/CodeByRiley/ModifierModifier/tree/793e3b7/ModifierModifier)

## Editing levels

A handle resolves its key against the current manager on each operation, so it survives a scene or manager replacement.

```csharp
var damage = new ModModWebbed.Utilities.Mods("example.damage");
damage.Add(1);                                    // Wave mode, capped at maxLevel
damage.Set(12, GameMode.Wave, overdrive: true);   // Explicitly allow levels above maxLevel
int level = damage.GetLevel(GameMode.Wave);
```

Missing keys read as zero and edits do nothing. Levels have a floor of zero. In a listening session the API calls the game’s host-checked setter, which sends its usual keyed RPC. Offline edits use the same native mode-specific assignment that the host setter calls internally. The game decides how a given effect handles an overdrive level.

## Registering a local wave modifier

Call `new ExtraLives().Register()` during your mod’s initialization on the Unity main thread. The registry keeps the definition and installs it when the active local manager finishes `Awake`. Definitions declared later wait for the next manager to awaken. Duplicate keys are rejected. Keys can use up to 61 UTF-8 bytes.

```csharp
using ModModWebbed.API;

public sealed class ExtraLives : INativeLevelModifier {
    public string Key => "example.extra-lives";

    public void Configure(ModifierBuilder builder) {
        builder.WithTitle("MyMod/ExtraLives").WithMaxLevel(5);
    }

    public int ModifyNativeLevel(string key, int currentLevel, int level) {
        return key == "maxLives" ? currentLevel + level : currentLevel;
    }
}
```

Supply your own I2 terms and icon in `Configure`. The registry binds the definition’s behaviour automatically. A plain `IModifier` can also configure a level-change delegate with `WithBehaviour`. To create an immediate, manager-scoped modifier manually, use `ModifierBuilder.RegisterNative()` after that manager is ready. `Build()` creates a standalone native modifier.

## Executing gameplay effects

The included `modmod.enhancedMovement` definition is registered at startup. Raise its level in the Insert menu to increase ground force, ground speed and jump force.

| Interface | When it runs | What to return |
| --- | --- | --- |
| `INativeLevelModifier` | After the game resolves an existing key through `GetModLevel` | The effective level for this read. Return the input for unrelated keys. Nested level queries inside this callback read the native result. |
| `IMovementModifier` | When a spider uses ground movement force, jump force, air-control force, or its maximum ground or air velocity | Each callback receives the spider, current value, and level. Forces accept finite values of zero or greater. The ground cap must be positive because the game divides by it. |
| `IPerkChoiceModifier` | When wave completion offers perks | Return the number of paired perks and maps. Active adjustments are limited to 1–9 so there is always a choice and native card scale stays positive. |
| `IDamageModifier` | Before a spider or enemy processes a damage attempt | Edit `Force`, `Point` or `Stun` on the supplied `ModModWebbed.API.Utilities.DamageContext`. Later behaviours and the native damage method receive those edits. Set `Cancelled = true` to stop the hit. |

One object can implement multiple interfaces. The executor reads the current wave level at the call site and skips levels at or below zero, inactive wave mode, and versus play. Effects compose in registration order. The first damage veto ends the chain. If a damage callback throws, its edits are discarded. Keep these callbacks side-effect free because the game can query the same value repeatedly. A built-in mechanic that reads its level at spawn sees the effective level at spawn.

## Behaviour and lifetime

The two native mode fields are tracked separately. A callback from zero to a positive level enables an effect, and a callback back to zero disables it. Manager setters, resets and snapshot restores record transitions after their writes. Nested native calls that observe the same value produce one notification. Callbacks run in order at `LateUpdate`, outside the game’s mutation loop. Changes made by a callback are delivered on a subsequent update. Direct field writes are sampled once per frame and intermediate values can coalesce. A throwing callback is logged and the remaining callbacks continue.

Registrations belong to one manager. Manager destruction, API unload, starting a client or dedicated server, network shutdown, leaving the local lobby state or approving a remote player releases them. Release flushes pending callbacks and reports a final transition to zero for active effects. Starting the local host preserves these entries. After removal, registry definitions return at level zero on the next eligible manager initialization. Direct builder registrations belong only to their original manager.

## Native compatibility

The installed SpiderHeck implementation creates its runtime list and sizes its network snapshot in `ModifierManager.Awake`. Full-state RPCs address entries by index. The API appends local entries after initialization and removes them before remote use, preserving the native network array and built-in indexes. Registration is available offline or on a local host whose sole connected client is itself. A pending native restore must finish first.

Versus profiles, custom tiers and map serialization use built-in `SerializationModifierName` values. Registration rejects those definition flags to avoid assigning a built-in modifier’s save identity to a custom one. Consumers own any persistence by key. Localization terms and UI card rendering need in-game verification.

Build with `dotnet build ModModWebbed.csproj` for .NET Framework 4.7.2.
