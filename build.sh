#!/usr/bin/env bash
# Builds a patched Il2CppInterop.Runtime.dll for BepInEx 6 on Unity 6000.3 games (Stormforge).
#
# Takes Il2CppInterop at the exact commit shipped with the targeted BepInEx build,
# applies the patches in ./patches and builds Il2CppInterop.Runtime in Release mode.
# Output: build/Il2CppInterop.Runtime.dll
set -euo pipefail

# Il2CppInterop commit shipped with BepInEx 6.0.0-be.793 (ProductVersion 1.5.3+dbda1cb...)
IL2CPPINTEROP_REPO="https://github.com/BepInEx/Il2CppInterop.git"
IL2CPPINTEROP_COMMIT="dbda1cb353b0f4253345dc45136d170b9e50a5a0"

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
WORK="$ROOT/build/work"
SRC="$WORK/Il2CppInterop"

mkdir -p "$WORK"
if [ ! -d "$SRC/.git" ]; then
    git clone --quiet "$IL2CPPINTEROP_REPO" "$SRC"
fi

cd "$SRC"
git fetch --quiet origin
git checkout --quiet --force "$IL2CPPINTEROP_COMMIT"
git clean --quiet -fdx

for patch in "$ROOT"/patches/*.diff; do
    echo "Applying $(basename "$patch")"
    git apply "$patch"
done

# Upstream pins the .NET 8 SDK (rollForward: latestFeature). Allow newer major SDKs;
# the target framework stays net6.0, so the output is unaffected.
sed -i 's/"latestFeature"/"latestMajor"/' global.json

dotnet build Il2CppInterop.Runtime/Il2CppInterop.Runtime.csproj -c Release -nologo -v quiet

cp bin/Il2CppInterop.Runtime/net6.0/Il2CppInterop.Runtime.dll "$ROOT/build/Il2CppInterop.Runtime.dll"
echo "Built: $ROOT/build/Il2CppInterop.Runtime.dll"
