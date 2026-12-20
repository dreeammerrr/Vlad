#!/usr/bin/env bash
# Optional external Roslyn check using the installed Editor's own references and uGUI.
set -euo pipefail
cd "$(dirname "$0")/.."
data="${UNITY_DATA:?Set UNITY_DATA to the Unity Editor Data directory}"
data=$(cd "$data" && pwd)
sdk="$(dotnet --list-sdks | awk '/^8\./ {print $1; exit}')"
sdkbase="$(dotnet --list-sdks | sed -n 's/^8\.[^ ]* \[\(.*\)\]$/\1/p' | head -n 1)"
test -n "$sdk"
out=Builds/CodeCheck
mkdir -p "$out"
refs="$out/refs.rsp"
printf -- '-r:"%s"\n' "$sdkbase"/../packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll "$data"/Managed/UnityEngine/Unity*.dll > "$refs"
ui="$data/Resources/PackageManager/BuiltInPackages/com.unity.ugui/Runtime/UGUI"
if [[ ! -d "$ui" ]]; then ui=$(find Library/PackageCache -path '*/com.unity.ugui@*/Runtime/UGUI' -type d -print -quit); fi
test -d "$ui"
find "$ui" -type f -name '*.cs' | sed 's/^/"/;s/$/"/' > "$out/ui.rsp"
compile_unity_assembly() {
    dotnet "$sdkbase/$sdk/Roslyn/bincore/csc.dll" -nologo -t:library -langversion:9 -nostdlib -nowarn:1701,1702,0436 "@$refs" "$@"
}
compile_unity_assembly -out:"$out/UnityEngine.UI.dll" -define:UNITY_6000_0_OR_NEWER,UNITY_2022_3_OR_NEWER,UNITY_2023_2_OR_NEWER,PACKAGE_PHYSICS,PACKAGE_PHYSICS2D,PACKAGE_UITOOLKIT,ENABLE_LEGACY_INPUT_MANAGER "@$out/ui.rsp"
compile_unity_assembly -out:"$out/Game.dll" -define:UNITY_EDITOR -r:"$out/UnityEngine.UI.dll" Assets/Scripts/*.cs
compile_unity_assembly -out:"$out/Game.Editor.dll" -define:UNITY_EDITOR -r:"$out/UnityEngine.UI.dll" -r:"$out/Game.dll" Assets/Editor/*.cs
compile_unity_assembly -out:"$out/Runtime.dll" -r:"$out/UnityEngine.UI.dll" Assets/Scripts/*.cs
echo "Roslyn compilation passed."
