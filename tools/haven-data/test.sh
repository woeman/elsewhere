#!/bin/bash
# Checks that the Unity (C#) and web (JavaScript) battle rules agree, turn by turn. Needs node and the .NET 8 SDK.
set -e
cd "$(dirname "$0")/../.."
REPO="$PWD"; T="$(mktemp -d)"
python3 tools/haven-data/build.py
cp tools/haven-data/rules-test/* "$T/"
dotnet build -nologo -v q -p:Repo="$REPO" -o "$T/out" "$T/rules-test.csproj" | grep -E "error|warn" || true
dotnet "$T/out/rules-test.dll" unity/Assets/Elsewhere/Resources/Haven/haven.json > "$T/cs.txt"
node preview/haven-isle/tests/battle-run.js trace > "$T/js.txt"
cmp "$T/cs.txt" "$T/js.txt" && echo "Rules agree over $(wc -l < "$T/js.txt") turns."
# The main quest: any order, saving between steps, old journals.
mkdir "$T/quest" && cp tools/haven-data/quest-test/* "$T/quest/"
dotnet build -nologo -v q -p:Repo="$REPO" -o "$T/quest-out" "$T/quest/quest-test.csproj" | grep -E "error|warn" || true
dotnet "$T/quest-out/quest-test.dll" "$REPO"
