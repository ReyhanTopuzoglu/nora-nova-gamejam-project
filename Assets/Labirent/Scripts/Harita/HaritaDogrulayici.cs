using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace LumiLabirent
{
    /// <summary>
    /// Labirentin çözülebilirliğini oyun akışıyla aynı sırada denetler. Nora 2x2 döşemelik bir gövdeyle temsil edilir,
    /// böylece çok dar bir aralık "açık yol" sayılmaz.
    /// </summary>
    public static class HaritaDogrulayici
    {
        static readonly Vector2Int[] Yonler = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        public struct Sonuc { public bool gecerli; public int enKisaYol; public string rapor; }

        public static Sonuc Denetle(HaritaVerisi h)
        {
            var r = new StringBuilder(); bool tamam = true;
            void Bak(string ad, bool ok) { r.AppendLine((ok ? "[TAMAM] " : "[HATA]  ") + ad); tamam &= ok; }

            var bas = new Vector2(h.baslangicX, h.baslangicY); var hedef = new Vector2(h.hedefX, h.hedefY);
            var kapali = Tara(h, bas, ""); var cicek = Tara(h, bas, "a"); var tum = Tara(h, bas, "aK"); var sirlar = Tara(h, bas, "abcK");

            Bak("Başlangıç noktası yürünebilir", kapali.Count > 0);
            Bak("Geçitler kapalıyken hedefe ulaşılamıyor", !Yakin(kapali, hedef));
            Bak("İlk çiçekli geçide başlangıçtan ulaşılıyor", Yakin(kapali, Onu(h, 'a')));
            Bak("Sembol kapısı çiçekli geçitten önce erişilemez", !Yakin(kapali, Onu(h, HaritaVerisi.KapiHarfi)));
            Bak("Çiçekli geçit açılınca sembol kapısına ulaşılıyor", Yakin(cicek, Onu(h, HaritaVerisi.KapiHarfi)));
            foreach (var n in h.nesneler)
            {
                var on = new Vector2(n.x, n.y - 1f);
                if (n.veri.StartsWith("ipucu")) Bak($"{n.veri} ({n.tip}) kapıdan önce incelenebiliyor", Yakin(cicek, on));
                if (n.tip.StartsWith("plaka_")) Bak($"{n.tip} sembolüne ulaşılıyor", Yakin(cicek, on));
                if (n.veri.StartsWith("sir")) Bak($"{n.veri} gizli odası yalnızca kendi geçidiyle açılıyor", !Yakin(tum, on) && Yakin(sirlar, on));
            }
            Bak("Sembol kapısı kapalıyken hedefe ulaşılamıyor", !Yakin(cicek, hedef));
            Bak("Bütün zorunlu geçitler açılınca hedefe ulaşılıyor", Yakin(tum, hedef));
            int yol = int.MaxValue; foreach (var p in tum) if (Vector2.Distance(Orta(p.Key), hedef) < 1.5f) yol = Mathf.Min(yol, p.Value);
            r.AppendLine($"En kısa çözüm: {yol} döşeme; yürünebilir konum: {sirlar.Count}");
            return new Sonuc { gecerli = tamam, enKisaYol = yol, rapor = r.ToString() };
        }

        /// <summary>İki nokta arasındaki en kısa yol (döşeme köşesi noktaları). Otomatik test kullanır.</summary>
        public static List<Vector2> YolBul(HaritaVerisi h, Vector2 a, Vector2 b, string acik)
        {
            var g = Tara(h, b, acik); Vector2Int en = default; float m = float.MaxValue;
            foreach (var k in g.Keys) { float d = Vector2.Distance(Orta(k), a); if (d < m) { m = d; en = k; } }
            var yol = new List<Vector2>(); if (g.Count == 0 || m > 2) return yol;
            yol.Add(Orta(en));
            while (g[en] > 0)
                foreach (var d in Yonler) if (g.TryGetValue(en + d, out int v) && v == g[en] - 1) { en += d; yol.Add(Orta(en)); break; }
            return yol;
        }

        static Vector2 Orta(Vector2Int p) => new Vector2(p.x + 1, p.y + 1);
        static Vector2 Onu(HaritaVerisi h, char g) { var k = h.GecitKosesi(g); return new Vector2(k.x + 1, k.y - 1); }
        static bool Yakin(Dictionary<Vector2Int, int> s, Vector2 p)
        {
            foreach (var k in s.Keys) if (Vector2.Distance(Orta(k), p) < 1.5f) return true;
            return false;
        }

        static bool Sigar(HaritaVerisi h, Vector2Int p, string acik) =>
            h.Yurunur(p.x, p.y, acik) && h.Yurunur(p.x + 1, p.y, acik) && h.Yurunur(p.x, p.y + 1, acik) && h.Yurunur(p.x + 1, p.y + 1, acik);

        static Dictionary<Vector2Int, int> Tara(HaritaVerisi h, Vector2 bas, string acik)
        {
            var g = new Dictionary<Vector2Int, int>(); var q = new Queue<Vector2Int>();
            // başlangıca en yakın, gövdenin sığdığı yer
            Vector2Int b = default; float en = 1.6f;
            for (int x = -2; x <= 1; x++) for (int y = -2; y <= 1; y++)
            {
                var p = new Vector2Int(Mathf.RoundToInt(bas.x) + x, Mathf.RoundToInt(bas.y) + y); float d = Vector2.Distance(Orta(p), bas);
                if (d < en && Sigar(h, p, acik)) { en = d; b = p; }
            }
            if (en >= 1.6f) return g;
            g[b] = 0; q.Enqueue(b);
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                foreach (var d in Yonler) { var n = p + d; if (!g.ContainsKey(n) && Sigar(h, n, acik)) { g[n] = g[p] + 1; q.Enqueue(n); } }
            }
            return g;
        }
    }
}
