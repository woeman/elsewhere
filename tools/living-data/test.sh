#!/bin/bash
# Checks that Unity's Swarm.cs and the web's swarm.js move creatures the same way, that every real group behaves, and how long a frame takes.
# Needs python3, node and the .NET 8 SDK.
set -e
cd "$(dirname "$0")/../.."
REPO="$PWD"; T="$(mktemp -d)"
python3 tools/living-data/build.py
cp tools/living-data/swarm-test/* "$T/"
dotnet build -nologo -v q -c Release -p:Repo="$REPO" -o "$T/out" "$T/swarm-test.csproj" | grep -E "error|warn" || true
dotnet "$T/out/swarm-test.dll" > "$T/cs.txt"
node preview/living-worlds/tests/swarm-run.js > "$T/js.txt"
python3 - "$T/cs.txt" "$T/js.txt" <<'PY'
import sys
a, b = ([l.split() for l in open(p)] for p in sys.argv[1:])
assert len(a) == len(b) and all(x[:3] == y[:3] for x, y in zip(a, b)), "different scripts"
worst = max(abs(float(p) - float(q)) for x, y in zip(a, b) for p, q in zip(x[3:], y[3:]))
print(f"C# and JavaScript agree on {len(a)} positions, worst difference {worst:.4f} m"); sys.exit(worst > .01)
PY
node preview/living-worlds/tests/swarm-run.js stats
dotnet "$T/out/swarm-test.dll" time
