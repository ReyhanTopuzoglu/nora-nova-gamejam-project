#!/bin/bash
# kullanım: vn-unity.sh <Sınıf.Metod> <günlük adı> [ek argümanlar]
PP="$(cd "$(dirname "$0")/.." && pwd -W)"; M=$1; L="$PP/Logs/$2.log"; shift 2; mkdir -p "$PP/Logs"
"/c/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe" -batchmode -projectPath "$PP" -executeMethod "NoraVN.EditorTools.$M" -logFile "$L" "$@"; echo "exit $?"
grep -E "error CS|Exception|\[NoraVN\]|Shader error|executeMethod" "$L" | sort -u | head -30
