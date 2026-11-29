#!/usr/bin/env bash
# Tests en direct du runtime canvas contre Dataworld : le filet de cohérence entre les deux briques, sans secret.
# Une instance par suite, sur le schéma et les données de son app (canvas/docs/fr/testing.md).
set -euo pipefail
cd "$(dirname "$0")/.."

url=http://localhost:5555
# les fixtures viennent du paquet Pp.Canvas.Fixtures, copi dans la sortie des tests
apps=canvas/engine/tests/bin/Debug/net10.0/fixtures/apps

dotnet build database/src -c Release --nologo -v q
dotnet build canvas/engine/tests --nologo -v q

# suite, .msapr, données initiales
suite() {
  dotnet database/src/bin/Release/net10.0/dataworld.dll serve "$2" --db :memory: --data "$3" &
  local pid=$!
  trap "kill $pid 2>/dev/null || true" EXIT
  local ready=
  for _ in $(seq 30); do
    if curl -sf "$url/api/data/v9.2/" >/dev/null; then ready=1; break; fi
    sleep 1
  done
  [ -n "$ready" ] || { echo "Dataworld ne répond pas sur $url" >&2; exit 1; }
  PP_CANVAS_ENV=$url dotnet test canvas/engine/tests --no-build --nologo --filter "FullyQualifiedName~PpCanvas.Tests.$1"
  kill $pid
  wait $pid 2>/dev/null || true
  trap - EXIT
}

suite DataverseTests "$apps/Donnees/Donnees.msapr" database/tests/fixtures/data
suite DataverseN2NTests "$apps/N2N/N2N.msapr" "$apps/N2N/tests/data"
