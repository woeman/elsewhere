#!/bin/sh
# Copies preview/shared/commuter.js next to every world that uses The Commuter, so each world
# folder can be published on its own. Run from anywhere after editing the shared copy.
cd "$(dirname "$0")/../.." || exit 1
for d in preview/*/ prototypes/*/; do
  [ -f "$d/commuter.js" ] && [ "$d" != "preview/shared/" ] && cp preview/shared/commuter.js "$d/commuter.js" && echo "updated $d"
done
