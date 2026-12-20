#!/bin/bash
# iki mektup + kart: kur, kısa testler (tr, en), kart kareleri, sonra tam döngü
cd "$(dirname "$0")/.."; R=../Nora-vn-cikti/test_raporu.txt; C=../Nora-vn-cikti
bash Tools/vn-unity.sh VNMektupCin.RunMetinler mektup_metin | tail -2; bash Tools/vn-unity.sh VNKartKurucu.RunKur kart_kur | tail -1
bash Tools/vn-unity.sh VNOyunTesti.RunMektup mektup_en -dil en | tail -1; echo "== mektup en"; grep -E "KALDI|SONUÇ|sığıyor" $R; cp $C/sahne_07_son.png $C/mektup_en_1.png; cp $C/sahne_12b_son.png $C/mektup_en_2.png
bash Tools/vn-unity.sh VNOyunTesti.RunKart kart_test | tail -1; echo "== kart"; grep -E "KALDI|SONUÇ|Nora:" $R
bash Tools/tam-dongu.sh mektup tr
