#!/usr/bin/env bash
# Builds the release ZIP of the BepInEx Pack for Stormforge.
#
# Downloads the official BepInEx build (checksum-verified), replaces Il2CppInterop.Runtime.dll with the
# patched build from build.sh, adds the modded-notice plugin (plugin/), the preconfigured BepInEx.cfg,
# license texts and a README.
# Building the plugin needs a game folder with BepInEx installed and started once (interop assemblies);
# set STORMFORGE_DIR if it is not found automatically.
# Output: dist/BepInExPack_Stormforge-<version>.zip (extract into the game folder, next to Stormforge.exe)
set -euo pipefail

PACK_VERSION="1.0.0"

BEPINEX_VERSION="6.0.0-be.793+dbc82f0"
BEPINEX_URL="https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip"
BEPINEX_SHA256="5b63d7d0e92a2448ccd13b738ff95ff1cc1026c6d718555d4df8e6c824953ac4"

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CACHE="$ROOT/build/cache"
STAGE="$ROOT/build/package"
DIST="$ROOT/dist"
PATCHED_DLL="$ROOT/build/Il2CppInterop.Runtime.dll"
ZIP_NAME="BepInExPack_Stormforge-$PACK_VERSION.zip"

# 1. Patched Il2CppInterop.Runtime.dll
if [ ! -f "$PATCHED_DLL" ]; then
    echo "Patched DLL not found, running build.sh"
    "$ROOT/build.sh"
fi

# 2. Notice plugin (needs a game folder with BepInEx interop assemblies, see plugin/ModdedNotice.csproj)
PLUGIN_VERSION="$(sed -n 's/.*PluginVersion = "\(.*\)";.*/\1/p' "$ROOT/plugin/Plugin.cs")"
if [ "$PLUGIN_VERSION" != "$PACK_VERSION" ]; then
    echo "Version mismatch: PACK_VERSION=$PACK_VERSION, plugin/Plugin.cs PluginVersion=$PLUGIN_VERSION" >&2
    exit 1
fi
dotnet build "$ROOT/plugin/ModdedNotice.csproj" -c Release -nologo -v quiet ${STORMFORGE_DIR:+-p:StormforgeDir="$STORMFORGE_DIR"}
PLUGIN_DLL="$ROOT/plugin/bin/Release/BepInExPack_Stormforge.ModdedNotice.dll"

# 3. Official BepInEx build (cached, checksum-verified)
mkdir -p "$CACHE"
BEPINEX_ZIP="$CACHE/BepInEx-$BEPINEX_VERSION.zip"
if [ ! -f "$BEPINEX_ZIP" ]; then
    echo "Downloading BepInEx $BEPINEX_VERSION"
    curl -sfL -o "$BEPINEX_ZIP.tmp" "$BEPINEX_URL"
    mv "$BEPINEX_ZIP.tmp" "$BEPINEX_ZIP"
fi
echo "$BEPINEX_SHA256  $BEPINEX_ZIP" | sha256sum --check --quiet

# 4. Stage
rm -rf "$STAGE"
mkdir -p "$STAGE"
unzip -q "$BEPINEX_ZIP" -d "$STAGE"

cp "$PATCHED_DLL" "$STAGE/BepInEx/core/Il2CppInterop.Runtime.dll"

mkdir -p "$STAGE/BepInEx/plugins/BepInExPack_Stormforge"
cp "$PLUGIN_DLL" "$STAGE/BepInEx/plugins/BepInExPack_Stormforge/"

mkdir -p "$STAGE/BepInEx/config"
# BepInEx writes its config with CRLF line endings on Windows; ship it the same way.
sed 's/$/\r/' "$ROOT/config/BepInEx.cfg" > "$STAGE/BepInEx/config/BepInEx.cfg"

LIC="$STAGE/BepInExPack_Stormforge/licenses"
mkdir -p "$LIC"
cp "$ROOT/LICENSE"                       "$LIC/BepInExPack_Stormforge-MIT.txt"
cp "$ROOT/licenses/BepInEx-LGPL-2.1.txt" "$LIC/BepInEx-LGPL-2.1.txt"
cp "$ROOT/patches/LICENSE-LGPL-3.0"      "$LIC/Il2CppInterop-LGPL-3.0.txt"
sed -e "s/{PACK_VERSION}/$PACK_VERSION/g" -e "s/{BEPINEX_VERSION}/$BEPINEX_VERSION/g" \
    "$ROOT/package/README.txt" | sed 's/$/\r/' > "$STAGE/BepInExPack_Stormforge/README.txt"

# 5. Zip (contents at the archive root, so it extracts straight into the game folder)
mkdir -p "$DIST"
rm -f "$DIST/$ZIP_NAME"
(cd "$STAGE" && zip -q -r -X "$DIST/$ZIP_NAME" .)

echo "Built: $DIST/$ZIP_NAME"
sha256sum "$DIST/$ZIP_NAME"
