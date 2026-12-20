#!/bin/bash
# Lumi labirentini kendi projesinden buraya kopyalar (editör araçları hariç; labirent kendi projesinde düzenlenir) ve hikâyeye bağlar.
# Hiçbir şey silmez, yalnızca üzerine yazar.
cd "$(dirname "$0")/.."; K=../Nora-lumi-labirent/Assets; H=Assets/Labirent
for k in Art Audio Data Materials Scenes Scripts Shaders; do mkdir -p "$H/$k"; cp -r "$K/Labirent/$k/." "$H/$k/"; cp "$K/Labirent/$k.meta" "$H/$k.meta"; done; cp "$K/Labirent.meta" Assets/Labirent.meta
bash Tools/vn-unity.sh VNLabirent.RunCommandLine labirent-bagla
