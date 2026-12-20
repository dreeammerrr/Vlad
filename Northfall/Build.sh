#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-}"
if [[ -z "$editor" ]]; then
    for candidate in "$HOME/Unity/Hub/Editor/$version/Editor/Unity" "/opt/Unity/Hub/Editor/$version/Editor/Unity" "/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity" "$(command -v Unity || true)"; do
        if [[ -x "$candidate" ]]; then editor="$candidate"; break; fi
    done
fi
if [[ ! -x "$editor" ]]; then echo "Set UNITY_EDITOR to the Unity $version executable." >&2; exit 2; fi
mkdir -p Builds
quit=(-quit)
case "${1:-apk}" in
    apk) method=BuildAndroid; target=(-buildTarget Android);;
    smoke) method=Smoke; target=(-northfallSmoke); quit=();;
    prepare) method=Prepare; target=();;
    *) echo "Usage: $0 [apk|prepare|smoke]" >&2; exit 2;;
esac
"$editor" -batchmode -nographics "${quit[@]}" -projectPath "$PWD" "${target[@]}" -executeMethod "Northfall.EditorTools.Factory.$method" -logFile "$PWD/Builds/$method.log" || {
    tail -n 100 "Builds/$method.log"; exit 1;
}
if [[ "$method" == BuildAndroid ]]; then
    test -s Builds/Northfall.apk
    echo "$PWD/Builds/Northfall.apk"
elif [[ "$method" == Smoke ]]; then
    grep -F "NORTHFALL_SMOKE_OK" "Builds/Smoke.log"
else
    test -s Assets/Resources/Northfall.asset
    echo "Northfall catalog is ready"
fi
