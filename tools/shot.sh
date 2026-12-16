#!/usr/bin/env bash
# Captura la vista Game del Editor abierto (1080 x 2400) en Trazo/Screenshots/<nombre>.png.
# Opcionalmente ejecuta antes un fragmento de C# en el Editor.
# Uso: tools/shot.sh <nombre> ['<codigo C#>'] [segundos_de_espera]
export UNITY_PROJECT_PATH='C:\Users\Usuario\Documents\Trazo\Trazo' MSYS_NO_PATHCONV=1
name="$1"; code="$2"; wait="${3:-1}"
if [ -n "$code" ]; then
  unity command script eval --caller plugin --skill unity-cli -- --code "$code" 2>&1 | grep -v "^$" | grep -v "CS0618" | tail -2
fi
sleep "$wait"
unity command capture game_view --caller plugin --skill unity-cli -- --source screen --width 1080 --height 2400 \
  --output-path "Screenshots/$name.png" 2>&1 | grep -E "savedPath|rror" | cut -c1-140
