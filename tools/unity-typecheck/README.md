# Unity compile check without Unity

`tools/unity-typecheck/check.sh` compiles every runtime script under `unity/Assets` (Editor scripts are
skipped) against Unity's reference assemblies, so C# mistakes show up without opening the editor, for
example while Will's Mac is offline. Needs the .NET 8 SDK (`apt install dotnet-sdk-8.0`) and network
access to api.nuget.org the first time.

- The reference assemblies are UnityEngine 2021.3 (the newest on NuGet). Unity 6 renames the code uses
  (`linearVelocity`, `linearDamping`, `angularDamping`, `FindObjectsByType`) are mapped back before compiling.
- The Input System and URP are stubbed in `Stubs.cs` with only the members the game uses. If you use a
  new member of either, add it there.
- It catches compile errors only. Shaders, scenes, imports and behaviour still need the editor.

First found (19 Dec 2026): `Longship.SailExtras` used `dt`, which only exists in `Sail`, so main didn't compile.
