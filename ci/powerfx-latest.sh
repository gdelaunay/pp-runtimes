#!/usr/bin/env bash
# Tests du runtime canvas avec la dernière version de Power Fx publiée sur nuget.org (préversions comprises) : mesure l'écart
# avec la version figée (PowerFxVersion de canvas/engine/src/PpCanvas.csproj), qui dépend de ses internes. Version imposée : $1.
set -euo pipefail
cd "$(dirname "$0")/.."

version=${1:-$(curl -sf https://api.nuget.org/v3-flatcontainer/microsoft.powerfx.core/index.json \
  | grep -o '"[^"]*"' | tr -d '"' | tail -n 1)}
echo "Power Fx $version"
dotnet test canvas/engine -p:PowerFxVersion="$version"
