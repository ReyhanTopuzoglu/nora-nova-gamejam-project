using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoraDili
{
    /// <summary>
    /// Oyunun bütün dil işleri burada. Çeviriler tek dosyada: NoraDil/Resources/NoraDil/metinler.csv. İlk sütun Türkçe kaynak, her ek sütun bir dil.
    /// Yeni dil eklemek için dosyaya yeni bir sütun eklenir (ilk satır dil kodu, ikinci satır dilin ekrandaki adı); Ayarlar'da kendiliğinden görünür.
    /// Hikâye dosyalarındaki ve sahnelerdeki Türkçe metinler değişmez. Çevirisi olmayan yazı Türkçe kalır.
    /// </summary>
    public static class Dil
    {
        public const string KaynakDil = "tr";
        public static string Kod { get; private set; } = KaynakDil;
        /// <summary>Dil değişti ve ekrandaki yazılar yenilendi.</summary>
        public static event Action Degisti;
        /// <summary>Çevirisi bulunamayan Türkçe metinler (testler okur).</summary>
        public static readonly HashSet<string> Eksikler = new HashSet<string>();

        static List<string> kodlar, adlar; static Dictionary<string, string[]> tablo; static HashSet<string> ceviriler; static int sutun;
        static readonly Dictionary<string, string> hazir = new Dictionary<string, string>(); static readonly Dictionary<Component, string> yazilar = new Dictionary<Component, string>(); static readonly Regex Sayi = new Regex(@"\d+");

        public static IReadOnlyList<string> Kodlar { get { Yukle(); return kodlar; } }
        public static string Ad(string kod) { Yukle(); int i = kodlar.IndexOf(kod); return i < 0 ? kod : adlar[i]; }
        /// <summary>Türkçe metnin dosyada satırı var mı.</summary>
        public static bool Var(string tr) { Yukle(); return Satir(tr) != null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Sifirla() { Kod = KaynakDil; sutun = 0; tablo = null; hazir.Clear(); yazilar.Clear(); Eksikler.Clear(); Degisti = null; SceneManager.sceneLoaded -= SahneAcildi; SceneManager.sceneLoaded += SahneAcildi; }
        static void SahneAcildi(Scene s, LoadSceneMode m)
        {
            var olu = new List<Component>(); foreach (var k in yazilar.Keys) if (!k) olu.Add(k); foreach (var k in olu) yazilar.Remove(k);
            foreach (var g in s.GetRootGameObjects()) Etiketle(g);
        }

        public static void Sec(string kod)
        {
            Yukle(); int i = kodlar.IndexOf(kod); if (i < 0) { i = 0; kod = KaynakDil; } if (kod == Kod) return; Kod = kod; sutun = i; hazir.Clear();
            foreach (var p in new List<KeyValuePair<Component, string>>(yazilar)) if (p.Key) Koy(p.Key, T(p.Value)); else yazilar.Remove(p.Key);
            Degisti?.Invoke();
        }

        /// <summary>Türkçe metnin seçili dildeki karşılığı. Sayılar {0}, {1} kalıbıyla, geniş boşluklarla ayrılmış tuş yardımları parça parça çevrilir.</summary>
        public static string T(string tr)
        {
            if (sutun == 0 || string.IsNullOrWhiteSpace(tr)) return tr; if (hazir.TryGetValue(tr, out var s)) return s;
            s = Cevir(tr); if (s == null) { s = tr; if (HarfVar(tr) && !ceviriler.Contains(tr)) Eksikler.Add(tr); }
            if (hazir.Count > 4000) hazir.Clear(); hazir[tr] = s; return s;
        }
        static string Cevir(string tr)
        {
            var r = Satir(tr); if (r != null) return sutun < r.Length && r[sutun].Length > 0 ? r[sutun] : null;
            var sayilar = Sayi.Matches(tr); if (sayilar.Count > 0) { int n = 0; r = Satir(Sayi.Replace(tr, _ => "{" + n++ + "}")); if (r != null && sutun < r.Length && r[sutun].Length > 0) { var b = r[sutun]; for (int i = 0; i < sayilar.Count; i++) b = b.Replace("{" + i + "}", sayilar[i].Value); return b; } }
            if (tr.StartsWith("Nora: ")) { var k = Cevir(tr.Substring(6)); return k == null ? null : "Nora: " + k; }
            if (tr.Contains("      ")) { var p = tr.Split(new[] { "      " }, StringSplitOptions.None); for (int i = 0; i < p.Length; i++) { p[i] = Cevir(p[i]); if (p[i] == null) return null; } return string.Join("      ", p); }
            return null;
        }
        static bool HarfVar(string s) { foreach (char c in s) if (char.IsLetter(c)) return true; return false; }
        static string Sade(string s) => s.Replace("\r", "");
        static string[] Satir(string tr) { Yukle(); return tr != null && tablo.TryGetValue(Sade(tr), out var r) ? r : null; }

        /// <summary>Yazı alanına Türkçe metni seçili dilde koyar; dil değişince alan kendiliğinden yenilenir.</summary>
        public static void Yaz(this TMP_Text alan, string tr) { yazilar[alan] = tr; Koy(alan, T(tr)); }
        public static void Yaz(this Text alan, string tr) { yazilar[alan] = tr; Koy(alan, T(tr)); }
        /// <summary>Alanın Türkçe kaynağı; Yaz ile konmadıysa ekrandaki metnin kendisi.</summary>
        public static string Kaynak(TMP_Text alan) => yazilar.TryGetValue(alan, out var s) ? s : alan.text;
        /// <summary>Alan şu an çevrilmiş mi (testler okur).</summary>
        public static string KaynakYaDaBos(Component alan) => yazilar.TryGetValue(alan, out var s) ? s : null;
        static void Koy(Component c, string s) { if (c is TMP_Text t) { if (t.text != s) t.text = s; } else if (c is Text u && u.text != s) u.text = s; }

        /// <summary>Nesnenin altındaki, dosyada karşılığı olan bütün hazır yazıları (gizliler dahil) dile bağlar.</summary>
        public static void Etiketle(GameObject kok)
        {
            foreach (var t in kok.GetComponentsInChildren<TMP_Text>(true)) if (!yazilar.ContainsKey(t) && Var(t.text)) t.Yaz(t.text);
            foreach (var t in kok.GetComponentsInChildren<Text>(true)) if (!yazilar.ContainsKey(t) && Var(t.text)) t.Yaz(t.text);
        }

        // ------------------------------------------------------------------ dosya
        static void Yukle()
        {
            if (tablo != null) return; tablo = new Dictionary<string, string[]>(); ceviriler = new HashSet<string>(); kodlar = new List<string> { KaynakDil }; adlar = new List<string> { "Türkçe" };
            var d = Resources.Load<TextAsset>("NoraDil/metinler"); if (!d) { Debug.LogError("[NoraVN] Dil dosyası yok: NoraDil/Resources/NoraDil/metinler.csv"); return; }
            var l = Ayir(d.text); if (l.Count < 2) return; kodlar = new List<string>(l[0]); adlar = new List<string>(l[1]);
            for (int i = 2; i < l.Count; i++) { var r = l[i]; if (r[0].Length == 0) continue; for (int k = 0; k < r.Length; k++) r[k] = r[k].Replace("\\n", "\n"); tablo[r[0]] = r; for (int k = 1; k < r.Length; k++) ceviriler.Add(r[k]); }
        }
        /// <summary>Noktalı virgülle ayrılmış, Excel'in açabildiği dosya. Tırnaklı hücrede ; ve "" olabilir.</summary>
        static List<string[]> Ayir(string s)
        {
            var l = new List<string[]>(); var r = new List<string>(); var h = new StringBuilder(); bool tirnak = false; s = s.TrimStart('\uFEFF').Replace("\r", "");
            void Hucre() { r.Add(h.ToString()); h.Clear(); } void Son() { Hucre(); if (r.Count > 1 || r[0].Length > 0) l.Add(r.ToArray()); r.Clear(); }
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (tirnak) { if (c != '"') h.Append(c); else if (i + 1 < s.Length && s[i + 1] == '"') { h.Append('"'); i++; } else tirnak = false; }
                else if (c == '"' && h.Length == 0) tirnak = true; else if (c == ';') Hucre(); else if (c == '\n') Son(); else h.Append(c);
            }
            if (h.Length > 0 || r.Count > 0) Son(); return l;
        }
    }
}
