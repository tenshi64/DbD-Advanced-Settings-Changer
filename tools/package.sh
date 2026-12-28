#!/usr/bin/env bash
# Builds what a release offers, on Windows with Inno Setup 6.7 or later:
#   artifacts/release/DbD-Settings-Changer-Setup.exe
#   artifacts/release/DbD-Settings-Changer-Portable.zip
# Extra arguments go to "dotnet publish".
set -euo pipefail
cd "$(dirname "$0")/.."

app="artifacts/app"
out="artifacts/release"
rm -rf "$app" "$out"
mkdir -p "$out"

dotnet publish src/DbdSettings.App -p:PublishProfile=win-x64 -o "$app" "$@"
version=$(dotnet msbuild src/DbdSettings.App -getProperty:Version | tr -d '\r')

cp LICENSE "$app/LICENSE.txt"
7z a -tzip -mx=9 "$out/DbD-Settings-Changer-Portable.zip" "./$app/DbD Settings Changer.exe" "./$app/LICENSE.txt"

iscc="${ISCC:-/c/Program Files (x86)/Inno Setup 6/ISCC.exe}"
MSYS2_ARG_CONV_EXCL='*' "$iscc" /Qp "/DAppVersion=$version" \
  "/DSourceDir=$(cygpath -aw "$app")" "/DOutputDir=$(cygpath -aw "$out")" 'installer\setup.iss'
ls -l "$out"
