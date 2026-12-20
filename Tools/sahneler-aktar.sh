#!/bin/bash
# Mezarlık, yanan ev ve Lethe Gölü sahnelerini kendi projelerinden buraya kopyalar (editör araçları hariç; sahneler kendi projelerinde düzenlenir).
# TerkEv yazı tipi kopyalanmaz: aynı dosya aynı kimlikle Assets/Letter içinde var.
# Hiçbir şey silmez, yalnızca üzerine yazar. Lethe'de LetheYoneticisi.cs kopyalanmaz: buradaki sürüm Esc'i ana menüye bağlar.
cd "$(dirname "$0")/.."
kopya() { mkdir -p "$2"; (cd "$1" && find . -type f -not -path '*/Editor/*' -not -name 'Editor.meta' -not -name 'SonrakiBolum_YerTutucu*' -not -path '*/Fonts/*' -not -name 'Fonts.meta' -print0 | tar --null -T - -cf -) | tar -C "$2" -xf -; cp "$1.meta" "$2.meta"; }
[ -f Assets/Lethe/Scripts/LetheYoneticisi.cs ] && cp Assets/Lethe/Scripts/LetheYoneticisi.cs /tmp/LetheYoneticisi.cs
kopya ../Nora-yanan-ev-preview/Assets/YananEv Assets/YananEv
# TerkEv mezarlıktan kopyalanmaz: buradaki sürüm 3B evle geldi ve daha yeni.
kopya ../Nora-mezarlik-preview/Assets/Mezarlik Assets/Mezarlik
kopya ../Nora-lethe-golu/Assets/Lethe Assets/Lethe
[ -f /tmp/LetheYoneticisi.cs ] && mv /tmp/LetheYoneticisi.cs Assets/Lethe/Scripts/LetheYoneticisi.cs
true
