# BepInEx Pack for Stormforge

AI disclaimer: Claude Code is used in developing this pack. See section **AI Usage** below.

Makes [BepInEx 6](https://github.com/BepInEx/BepInEx) (IL2CPP, bleeding edge) work with
[Stormforge](https://store.steampowered.com/app/2826790/) (Unity 6000.3.28f1, IL2CPP, metadata v39).

Stock BepInEx 6.0.0-be.793 does not run out of the box on this game. Two issues need to be fixed:

1. **Missing Unity base libraries.** `unity.bepinex.dev` has no package for Unity 6000.3.28 (HTTP 404),
   so interop generation fails. The closest available version (6000.3.26) works fine.
2. **Crash right after `Chainloader startup complete`** with `Fatal error. Internal CLR error. (0x80131506)`.
   Il2CppInterop resolves `Class::GetDefaultFieldValue` to the wrong address because Unity 6000.3 inlines
   `Field::GetDefaultFieldValue` into `Field::StaticGetValue`, and then hooks the middle of an unrelated function.
   See [Il2CppInterop#283](https://github.com/BepInEx/Il2CppInterop/issues/283). This pack ships
   Il2CppInterop.Runtime built with [Il2CppInterop PR #291](https://github.com/BepInEx/Il2CppInterop/pull/291)
   applied. The fix was released in Il2CppInterop 1.6.0 on 2026-12-06, but no BepInEx build
   ships it yet (be.793 still uses 1.5.3). When BepInEx ships an Il2CppInterop that includes PR #291, step 2 of the
   installation is no longer needed.

## Modded notice

The pack includes a small plugin (`plugin/`, installed to `BepInEx/plugins/BepInExPack_Stormforge/`) so that
issues caused by mods don't end up with the game developers unnoticed:

- a notice in the main menu: modded game, number of plugins, please reproduce issues without mods first
- a notice above the game's bug report form, and a visible `[Modded: BepInEx Pack for Stormforge <version>; plugins: ...]`
  line prefilled in its description (the player can still edit it)

The plugin only adds UI elements and that line; it does not change game state. It also logs the pack version
(`Loading [BepInEx Pack for Stormforge <version>]`).

## Installation

Download `BepInExPack_Stormforge-<version>.zip` ([Nexus Mods](https://www.nexusmods.com/stormforge/mods/1) /
[GitHub releases](https://github.com/UniquePanda/stormforge-bepinex-pack/releases)) and extract the whole
archive into the game folder, next to `Stormforge.exe`. It contains everything below, already set up.
Start the game; the first start takes a minute or two while interop assemblies are generated.

## Installation (manual, without the pack ZIP)

1. Download `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip` from
   <https://builds.bepinex.dev/projects/bepinex_be> and extract it into the game folder
   (next to `Stormforge.exe`).
2. Replace `BepInEx/core/Il2CppInterop.Runtime.dll` with the patched one from this pack.
3. In `BepInEx/config/BepInEx.cfg` (created on first start, or copy it in beforehand), set:
   ```ini
   [IL2CPP]
   UnityBaseLibrariesSource = https://unity.bepinex.dev/libraries/6000.3.26.zip
   ```
4. Start the game. The first start takes a minute or two while interop assemblies are generated.
   `BepInEx/LogOutput.log` should end with `Chainloader startup complete`, and the game should reach the main menu.

## Building the patched DLL

Requirements: git, .NET SDK 8 or newer.

```bash
./build.sh
```

The script checks out Il2CppInterop at the commit shipped with BepInEx be.793 (`dbda1cb`), applies
everything in `patches/` and writes `build/Il2CppInterop.Runtime.dll`.

## Building the release ZIP

Requirements: git, curl, zip, unzip, .NET SDK 8 or newer, a game folder with BepInEx (see below).

```bash
./package.sh
```

Runs `build.sh` if needed, builds the notice plugin, downloads the official BepInEx build (SHA-256 verified), swaps in the patched
`Il2CppInterop.Runtime.dll`, adds the preconfigured `config/BepInEx.cfg` and license texts, and writes
`dist/BepInExPack_Stormforge-<version>.zip`. The pack version is set in `package.sh` and must match
`PluginVersion` in `plugin/Plugin.cs` (checked by the script).

Building the plugin needs a Stormforge installation with BepInEx that has been started once (the plugin
compiles against the generated `BepInEx/interop` assemblies). It is found via `../stormforge` or the default
Steam path; otherwise set `STORMFORGE_DIR=/path/to/Stormforge`.

The shipped config differs from the BepInEx defaults in two settings:
`[IL2CPP] UnityBaseLibrariesSource` (pinned to 6000.3.26) and `[Logging.Disk] LogLevels` (adds `Debug`,
so the log shows whether the fix applied).

## Verifying

With disk log level `Debug` or `All`, the log should contain:

```
Field::GetDefaultFieldValue is inlined into Field::StaticGetValue
Class::GetDefaultFieldValue found: 0x...
```

The resolved address must be 16-byte aligned (ends in `0`). If it is not, the fix did not apply
and the game will crash.

The warning `Class::Init signatures have been exhausted, using a substitute!` is expected and harmless.

## Compatibility

| Component | Version |
|---|---|
| Stormforge | Early Access, Unity 6000.3.28f1 (build of 2026-12-04) |
| BepInEx | 6.0.0-be.793+dbc82f0 |
| Il2CppInterop | 1.5.3 (`dbda1cb`) + PR #291 |

The game version is the one that this was last tested with. It's very likely that newer versions still work, so feel free to give it a try.

## License

- This repository (`build.sh`, documentation) is licensed under the MIT License, see [LICENSE](LICENSE).
- The files in `patches/` are modifications of Il2CppInterop and are licensed under LGPL-3.0,
  see [patches/LICENSE-LGPL-3.0](patches/LICENSE-LGPL-3.0).
- BepInEx is licensed under LGPL-2.1.
- Il2CppInterop is licensed under LGPL-3.0. The patched `Il2CppInterop.Runtime.dll` is a modified build;
  the full modification is in `patches/` and can be rebuilt with `build.sh`.

## Credits

- [BepInEx](https://github.com/BepInEx/BepInEx) and [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop) by the BepInEx team and contributors.
- The patch in `patches/il2cppinterop-pr291.diff` is taken from
  [Il2CppInterop PR #291](https://github.com/BepInEx/Il2CppInterop/pull/291) by HardHeadHackerHead.

## AI Usage
I (UniquePanda) heavily rely on Claude Code when creating mods in my free time.
I'm a professional software developer in my day job. There I read every line the AI writes.
For fun and free-time projects, I accept AI-written code that "just works" without necessarily reviewing everything to the last detail.
I still look at the code and steer the AI in the desired direction, but I don't apply the same standards I use for my professional work.
