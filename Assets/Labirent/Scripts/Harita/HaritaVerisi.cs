using System;
using System.Collections.Generic;
using UnityEngine;

namespace LumiLabirent
{
    /// <summary>
    /// harita.json içeriği. Satırlar yukarıdan aşağıya yazılır:
    /// '#' duvar üstü, '=' duvar yüzü, '.' yol, ' ' bahçe, 'a' 'b' 'c' çiçekli geçit, 'K' sembollü kapı.
    /// </summary>
    [Serializable]
    public class HaritaVerisi
    {
        [Serializable]
        public class Nesne { public string tip; public float x, y; public string veri; }

        public int genislik, yukseklik;
        public float baslangicX, baslangicY, hedefX, hedefY;
        public string[] satirlar;
        public string[] engeller;
        public List<Nesne> nesneler;

        public const string GecitHarfleri = "abc";
        public const char KapiHarfi = 'K';

        public static HaritaVerisi Oku(string json) => JsonUtility.FromJson<HaritaVerisi>(json);

        /// <summary>x sağa, y yukarı (Unity döşeme koordinatı).</summary>
        public char Al(int x, int y)
        {
            int s = yukseklik - 1 - y;
            return x < 0 || x >= genislik || s < 0 || s >= yukseklik ? ' ' : satirlar[s][x];
        }

        public bool Engel(int x, int y)
        {
            int s = yukseklik - 1 - y;
            return x >= 0 && x < genislik && s >= 0 && s < yukseklik && engeller[s][x] == 'x';
        }

        public static bool GizliMi(char c) => c == KapiHarfi || GecitHarfleri.IndexOf(c) >= 0;
        public bool DuvarUstu(int x, int y) { char c = Al(x, y); return c == '#' || (GizliMi(c) && Al(x, y + 1) != c); }
        public bool DuvarYuzu(int x, int y) { char c = Al(x, y); return c == '=' || (GizliMi(c) && Al(x, y + 1) == c); }
        public bool Yol(int x, int y) => Al(x, y) == '.';

        /// <summary>Bir geçidin 2x2 döşemelik alanının sol alt köşesi.</summary>
        public Vector2Int GecitKosesi(char harf)
        {
            for (int y = 0; y < yukseklik; y++)
                for (int x = 0; x < genislik; x++)
                    if (Al(x, y) == harf) return new Vector2Int(x, y);
            throw new Exception($"Haritada '{harf}' geçidi yok");
        }

        /// <summary>acik: açılmış geçitlerin harfleri.</summary>
        public bool Yurunur(int x, int y, string acik)
        {
            char c = Al(x, y);
            return (c == '.' || (GizliMi(c) && acik.IndexOf(c) >= 0)) && !Engel(x, y);
        }
    }
}
