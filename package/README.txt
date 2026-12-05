BepInEx Pack for Stormforge {PACK_VERSION}
=========================================

Makes BepInEx 6 (IL2CPP) work with Stormforge. Required by Stormforge BepInEx mods.

Contents:
- BepInEx {BEPINEX_VERSION} (official build, unmodified)
- BepInEx/core/Il2CppInterop.Runtime.dll: patched build that fixes the crash on Unity 6000.3
  (Il2CppInterop PR #291)
- BepInEx/config/BepInEx.cfg: preconfigured (Unity base libraries pinned to 6000.3.26,
  debug messages in the disk log)

Installation
------------
1. Extract the whole archive into the Stormforge game folder, next to Stormforge.exe.
   (Steam: right-click Stormforge > Manage > Browse local files)
2. Start the game. The first start takes a minute or two while BepInEx generates its
   interop assemblies. A console window opens alongside the game.
3. BepInEx/LogOutput.log should contain "Chainloader startup complete", and the game
   should reach the main menu.
4. Put mods into BepInEx/plugins/.

Uninstallation
--------------
Delete winhttp.dll, doorstop_config.ini, .doorstop_version, changelog.txt and the folders
BepInEx, dotnet and BepInExPack_Stormforge from the game folder.
Alternatively, just delete or rename winhttp.dll to disable all mods.

Troubleshooting
---------------
- With the shipped config, BepInEx/LogOutput.log contains the line
  "Class::GetDefaultFieldValue found: 0x...". The address must end in 0. If it does not,
  the fix did not apply and the game will crash.
- The warning "Class::Init signatures have been exhausted, using a substitute!" in the log
  is expected and harmless.
- After a game update, BepInEx regenerates the interop assemblies on the next start.

Source, build script and issue tracker:
https://github.com/UniquePanda/stormforge-bepinex-pack

Licenses
--------
- BepInEx: LGPL-2.1 (licenses/BepInEx-LGPL-2.1.txt), https://github.com/BepInEx/BepInEx
  The bundled components of the official BepInEx build keep their own licenses.
- Il2CppInterop: LGPL-3.0 (licenses/Il2CppInterop-LGPL-3.0.txt), https://github.com/BepInEx/Il2CppInterop
  The patched Il2CppInterop.Runtime.dll is built from commit dbda1cb with PR #291 applied;
  source and build script are in the repository above.
- Pack scripts and documentation: MIT (licenses/BepInExPack_Stormforge-MIT.txt)
