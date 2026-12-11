#!/usr/bin/env bash
# Downloads the redistributable build dependencies for building Impact Frames WITHOUT a BONELAB install:
#   - MelonLoader 0.7.0 (MelonLoader.dll, 0Harmony.dll, Il2CppInterop.Runtime.dll, Il2CppInterop.Common.dll)
#   - BoneLib (latest release, BoneLib.dll)
# Game-generated Il2Cpp assemblies cannot be downloaded; ReferenceStubs/ stands in for them.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DEPS="$HERE/lib/deps"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

ML_VERSION="${ML_VERSION:-v0.7.0}"
mkdir -p "$DEPS/MelonLoader"

echo "Downloading MelonLoader $ML_VERSION..."
curl -fsSL -o "$TMP/ml.zip" "https://github.com/LavaGang/MelonLoader/releases/download/$ML_VERSION/MelonLoader.x64.zip"
unzip -qo "$TMP/ml.zip" -d "$TMP/ml"
for f in MelonLoader.dll 0Harmony.dll Il2CppInterop.Runtime.dll Il2CppInterop.Common.dll; do
    cp "$TMP/ml/MelonLoader/net6/$f" "$DEPS/MelonLoader/$f"
done

echo "Downloading BoneLib (latest)..."
curl -fsSL -o "$TMP/bonelib.zip" "https://github.com/yowchap/BoneLib/releases/latest/download/BoneLib.zip"
unzip -qo "$TMP/bonelib.zip" -d "$TMP/bonelib"
cp "$(find "$TMP/bonelib" -name BoneLib.dll | head -n1)" "$DEPS/BoneLib.dll"

echo "Done. Dependencies are in $DEPS"
