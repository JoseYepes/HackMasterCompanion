#!/usr/bin/env bash
# Ejecuta una categoría de pruebas de navegador en la CI y falla también si alguna se omite: allí tiene
# que estar todo lo que necesitan (F017, specs/014-pruebas-interfaz/contracts/pruebas.md).
# Uso: bash tools/tests/run-category.sh <categoría>
set -euo pipefail

export DOTNET_CLI_UI_LANGUAGE=en
log=$(mktemp)
dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=$1" | tee "$log"
if ! grep -qE 'Failed: +0, Passed: +[1-9][0-9]*, Skipped: +0,' "$log"; then
  echo "::error::Se ha omitido alguna prueba de la categoría $1, o no hay ninguna."
  exit 1
fi
