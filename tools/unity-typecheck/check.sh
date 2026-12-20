#!/bin/bash
# Compile-checks Elsewhere's runtime C# (unity/Assets/**/*.cs, not Editor scripts) without Unity:
# against Unity's reference assemblies from NuGet (UnityEngine.Modules 2021.3.33) plus small stubs
# for the Input System and URP (Stubs.cs). Unity 6 renames (linearVelocity etc.) are mapped back.
# Needs the .NET 8 SDK (apt install dotnet-sdk-8.0). Run from anywhere: tools/unity-typecheck/check.sh
# Catches C# errors (typos, missing names, wrong types). It can't check shaders, scenes, or behaviour.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
REPO="$(cd "$HERE/../.." && pwd)"
WORK="${TMPDIR:-/tmp}/elsewhere-typecheck"
mkdir -p "$WORK/refs"
if [ ! -f "$WORK/refs/lib/netstandard2.0/UnityEngine.dll" ]; then
  curl -sSL -o "$WORK/refs.nupkg" https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
  (cd "$WORK/refs" && unzip -q -o ../refs.nupkg)
fi
rm -rf "$WORK/src" && mkdir -p "$WORK/src"
(cd "$REPO/unity/Assets" && find . -name '*.cs' -not -path '*/Editor/*' | while read f; do
  mkdir -p "$WORK/src/$(dirname "$f")"
  sed -E 's/\.linearVelocity/.velocity/g; s/\.linearDamping/.drag/g; s/\.angularDamping/.angularDrag/g; s/FindObjectsByType<([A-Za-z]+)>\(FindObjectsSortMode\.None\)/FindObjectsOfType<\1>()/g' "$f" > "$WORK/src/$f"
done)
cp "$HERE/Stubs.cs" "$WORK/Stubs.cs"
cat > "$WORK/check.csproj" <<PROJ
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion><Nullable>disable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0618;CS0414;CS0649;CS0169;CS0219;CS0162;CS0067;CS8632</NoWarn>
    <DefineConstants>UNITY_6000_0_OR_NEWER;UNITY_2021_3_OR_NEWER;ENABLE_INPUT_SYSTEM;UNITY_STANDALONE</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="src/**/*.cs" /><Compile Include="Stubs.cs" />
    <Reference Include="refs/lib/netstandard2.0/UnityEngine*.dll" />
  </ItemGroup>
</Project>
PROJ
cd "$WORK" && dotnet build -nologo -v q 2>&1 | grep -E " error " | sed -E "s#.*/src/(\./)?##; s#\[.*##" | sort -u || true
echo "Done. No lines above means no compile errors."
