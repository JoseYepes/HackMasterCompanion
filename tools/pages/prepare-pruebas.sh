#!/usr/bin/env bash
# Prepara el código para publicar la web de pruebas (F028, specs/013-entorno-pruebas/research.md R4):
# nombre propio y dirección de su API. CAMBIA archivos de src/: se usa en la copia del CI, antes de
# `dotnet publish`, para que los resúmenes del trabajador de servicio (F013) salgan ya bien.
#
#   bash tools/pages/prepare-pruebas.sh https://<web de pruebas>/
#   dotnet publish src/HackMaster.Web -c Release -o publish-pruebas -p:WasmApplicationEnvironmentName=Pruebas
set -euo pipefail

url="${1:?Falta la dirección de la web de pruebas, terminada en /}"
www="$(dirname "$0")/../../src/HackMaster.Web/wwwroot"

[[ "$url" =~ ^https://[A-Za-z0-9.-]+/$ ]] || { echo "Dirección no válida: $url" >&2; exit 1; }
# Las pruebas nunca pueden escribir en los datos de los usuarios (FR-006).
if grep -qF "\"$url\"" "$www/appsettings.json"; then
  echo "$url es la API de los usuarios." >&2
  exit 1
fi

printf '{\n  "Api": {\n    "BaseUrl": "%s"\n  }\n}\n' "$url" > "$www/appsettings.Pruebas.json"

sed -i 's|"name": "HackMaster Companion"|"name": "HackMaster Pruebas"|; s|"short_name": "HackMaster"|"short_name": "HM Pruebas"|' "$www/manifest.webmanifest"
sed -i 's|<title>HackMaster Companion</title>|<title>HackMaster Pruebas</title>|; s|\(apple-mobile-web-app-title" content="\)HackMaster"|\1HM Pruebas"|' "$www/index.html"

# Si alguien cambia esos textos, mejor parar que publicar pruebas con el nombre de la de los usuarios.
grep -q '"name": "HackMaster Pruebas"' "$www/manifest.webmanifest"
grep -q '"short_name": "HM Pruebas"' "$www/manifest.webmanifest"
grep -q '<title>HackMaster Pruebas</title>' "$www/index.html"
grep -q 'apple-mobile-web-app-title" content="HM Pruebas"' "$www/index.html"
