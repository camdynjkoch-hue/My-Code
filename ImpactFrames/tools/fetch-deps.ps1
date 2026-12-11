# Downloads the redistributable build dependencies for building Impact Frames WITHOUT a BONELAB install.
# See fetch-deps.sh for details.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$deps = Join-Path $root "lib\deps"
$tmp = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid().ToString())
New-Item -ItemType Directory -Force -Path (Join-Path $deps "MelonLoader"), $tmp | Out-Null
$mlVersion = if ($env:ML_VERSION) { $env:ML_VERSION } else { "v0.7.0" }
try {
    Write-Host "Downloading MelonLoader $mlVersion..."
    Invoke-WebRequest "https://github.com/LavaGang/MelonLoader/releases/download/$mlVersion/MelonLoader.x64.zip" -OutFile "$tmp\ml.zip"
    Expand-Archive "$tmp\ml.zip" -DestinationPath "$tmp\ml" -Force
    foreach ($f in "MelonLoader.dll", "0Harmony.dll", "Il2CppInterop.Runtime.dll", "Il2CppInterop.Common.dll") {
        Copy-Item "$tmp\ml\MelonLoader\net6\$f" (Join-Path $deps "MelonLoader\$f") -Force
    }
    Write-Host "Downloading BoneLib (latest)..."
    Invoke-WebRequest "https://github.com/yowchap/BoneLib/releases/latest/download/BoneLib.zip" -OutFile "$tmp\bonelib.zip"
    Expand-Archive "$tmp\bonelib.zip" -DestinationPath "$tmp\bonelib" -Force
    Copy-Item (Get-ChildItem "$tmp\bonelib" -Recurse -Filter BoneLib.dll | Select-Object -First 1).FullName (Join-Path $deps "BoneLib.dll") -Force
    Write-Host "Done. Dependencies are in $deps"
} finally {
    Remove-Item -Recurse -Force $tmp
}
