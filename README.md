# ModModifierWebbedUp

ModifierModifier is back! This time as an extensible modding API that lets you create your own custom modifiers for
SpiderHeck and seamlessly integrate them into the game!

## Try it in SpiderHeck

With Silk 0.7.0 installed, copy `ModModifierWebbedUp.dll` into your SpiderHeck `Silk/Mods` folder and start the game. In
a local wave game, press **Insert** to open the modifier menu.

- **Left-click** a row to add one level. **Right-click** to remove one.
- Turn on **Bypass max level** to raise a modifier above its usual cap. Turning it off keeps the levels you already
  added.
- Press **Insert** again to close the menu.

With the optional examples enabled, try **Enhanced Movement** at level 1. It gives your spider 25% more ground movement force, a 25%
higher ground speed cap, and 50% more jump force. Right-click it back to level 0 to feel the difference.

Custom modifiers run in wave mode, offline or on a local host playing alone. When a remote player joins, the mod removes
custom entries because SpiderHeck syncs its modifier list by index. For built-in modifiers, the host can edit wave
levels and connected clients can view them.

## Make your own modifier

Reference `ModModifierWebbedUp.dll` from your Silk mod. This example adds one to the survival lives cap per level by
hooking the game’s existing `maxLives` query.

```csharp
using ModModWebbed.API;
using UnityEngine;

public sealed class ExtraLives : INativeLevelModifier {
    public string Key => "mymod.extra-lives";
    public string Title => "Extra Lives";
    public string Description => "Raises the survival lives cap by one per level.";
    public string DescriptionPlus => string.Empty;
    public int MaxLevel => 3;
    public Sprite Icon => null;
    public ModifierLocale Locale => null;

    public void Configure(ModifierBuilder builder) => builder.WithSurvival(true);

    public int ModifyNativeLevel(string key, int currentLevel, int level) =>
        key == "maxLives" ? currentLevel + level : currentLevel;
}
```

Call `new ExtraLives().Register();` in your Silk mod’s `Initialize()` method. Give each modifier a unique key of at most
61 UTF-8 bytes. The registry adds queued definitions when the local `ModifierManager` finishes `Awake`. If you register
later, the definition waits for the next manager. Open the Insert menu and raise **Extra Lives** to activate it.

| To change…                                                                   | Implement              |
|------------------------------------------------------------------------------|------------------------|
| The level the game reads for a built-in modifier                             | `INativeLevelModifier` |
| Ground movement force, jump force, air control, or ground and air speed caps | `IMovementModifier`    |
| A hit’s force, impact point, or stun flag, or whether the hit goes through   | `IDamageModifier`      |
| How many perk and map pairs appear after a wave                              | `IPerkChoiceModifier`  |

One modifier can implement several interfaces. For an effect that needs to start or stop when its level changes, add a
level-change callback with `builder.WithBehaviour(...)` in `Configure`.

### Localisation

`Title`, `Description`, and `DescriptionPlus` supply the fallback text. To translate them, return a `ModifierLocale`
from your modifier’s `Locale` property. You can read a JSON file with `LocaleLoader.Load(path)` or bundle it with your
mod and use `LocaleLoader.LoadEmbedded(assembly, resourceName)`. Enhanced Movement includes English and German
examples. [Modifier implementation](Source/Examples/EnhancedMovement.cs) · [Translation file](Source/Examples/Localization/enhancedMovement.json)

## Build from source

Install SpiderHeck and Silk 0.7.0. In Steam, open SpiderHeck’s **Manage → Browse local files** to find the game folder.
From the repository root, run the setup script in PowerShell, substituting your installation path.

```powershell
.\scripts\setup.ps1 -GamePath "D:\SteamLibrary\steamapps\common\SpiderHeck"
```

The script copies the game assemblies from `SpiderHeckApp_Data/Managed` and finds `Silk.dll` and `0Harmony.dll` under
`Silk/`. The project already points at the resulting `lib/` folder beside the solution, so Rider picks up those
references automatically. Git ignores this folder. Run the script again after updating the game or Silk.

The project targets .NET Framework 4.7.2. Before building, check the deployment path below. Then open
`ModModifierWebbedUp.sln` in Rider and select **Debug** or **Release**, or run
`dotnet build ModModifierWebbedUp.sln -c Release`. The Release DLL is written to `bin/Release/net472/`.

The project also copies the DLL into the author’s local SpiderHeck installation after each build. Update the `DeployMod`
destination to your own `Silk/Mods` folder, or remove that target to keep builds
local. [Project file](ModModifierWebbedUp.csproj)

### Example modifiers

The default build contains the framework and its testing UI. To include the twelve example modifiers and their English and German translations, build with the MSBuild property enabled:

```powershell
dotnet build ModModifierWebbedUp.sln -c Release -p:IncludeExamples=true
```

A subsequent build without the property deploys the framework-only DLL again. Third-party modifier registration is available in both builds.

[Developer API reference, progression rules and callback coverage](docs/api-reference.md)
