#!/bin/bash
# Tam oyun testi, geçerse derleme, sonra derlenen oyunda labirentin klavye testi. Kullanım: bash Tools/tam-dongu.sh <ad> <tr|en|yalniz-derle>
cd "$(dirname "$0")/.."; C=../Nora-vn-cikti
if [ "$2" != yalniz-derle ]; then rm -f $C/test_raporu.txt
bash Tools/vn-unity.sh VNOyunTesti.RunCommandLine "$1-test" -dil "$2" | tail -2 | cut -c1-200; grep -E -A20 "KALDI|SONUÇ" $C/test_raporu.txt | cut -c1-260; grep -h "labirent: kapı" "Logs/$1-test.log" | head -1
grep -h "error CS" "Logs/$1-test.log" | sort -u | head -5; grep -q "SONUÇ.* 0 kaldı" $C/test_raporu.txt || exit 1
fi
tasklist | grep -qi "nora.exe" && { echo "Nora.exe açık, derleme yapılmadı"; exit 1; }
bash Tools/vn-unity.sh VNDerleme.RunCommandLine "$1-derle" -cikti 'C:\Users\busra\UnityProjects\Nora-vn-cikti\Prototip-ses-2' > /dev/null; grep "NoraVN\] Derleme" "Logs/$1-derle.log" | head -1
cmp ProjectSettings/QualitySettings.asset $C/Data-yedek-2026-12-20-ev3b-oncesi/QualitySettings.asset && echo "kalite ayarı aynı"
K=$C/labirent-test; mkdir -p $K/kayit; rm -f $K/*.png $K/sonuc.txt; printf '{"chapterId":"bolum01","nodeId":"06a_TavsaninEvi"}' > $K/kayit/kayit.json
W='C:\Users\busra\UnityProjects\Nora-vn-cikti\labirent-test'; timeout 420 $C/Prototip-ses-2/Nora.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -noraDeneme "$W\\kayit" -otomatikTest "$W" -hizli > /dev/null; grep -E "HATA|GEÇTİ|görevler bitti|Hedef|hikâye|eksikken|uzaklaş" $K/sonuc.txt
