#!/usr/bin/env bash
# Ejecuta una categoría de pruebas de navegador en la CI y falla también si alguna se omite: allí tiene
# que estar todo lo que necesitan (F017, specs/014-pruebas-interfaz/contracts/pruebas.md).
# Uso: bash tools/tests/run-category.sh <categoría> [mínimo]
# Con un mínimo se admiten omitidas, pero tienen que pasar al menos esas pruebas (categoría Published, que
# se reparte entre dos trabajos).
set -euo pipefail

export DOTNET_CLI_UI_LANGUAGE=en
# Registro de pasos (F017). Aquí y no en el flujo: dentro de un contenedor la ruta del repositorio es otra.
if [ -n "${GITHUB_WORKSPACE:-}" ]; then
  export HACKMASTER_TRACES="$GITHUB_WORKSPACE/traces"
fi
log=$(mktemp)
dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=$1" | tee "$log"
passed=$(sed -nE 's/.*Passed: +([0-9]+), Skipped.*/\1/p' "$log" | tail -1)
skipped=$(sed -nE 's/.*Skipped: +([0-9]+), Total.*/\1/p' "$log" | tail -1)
if [ "${passed:-0}" -lt "${2:-1}" ] || { [ $# -lt 2 ] && [ "${skipped:-1}" != 0 ]; }; then
  echo "::error::Categoría $1: han pasado ${passed:-0} pruebas y se han omitido ${skipped:-?}; se esperaban más."
  exit 1
fi
