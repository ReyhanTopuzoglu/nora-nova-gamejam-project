using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Audio/Ses klasöründeki kayıtları satırlara bağlar (2026-12-20). Dosya adı VO_(düğüm)_(satır)_(konuşmacı).wav; metinler Tools/VNAudio/seslendirme.csv ile karşılaştırılır, uyuşmayan bağlanmaz.
    /// Yeniden çalıştırmak güvenli: var olan metinlere dokunmaz, yalnızca onaylanan yeni satırlar yoksa ekler. Yeni kayıt gelince klasöre koyup yeniden çalıştır.
    /// </summary>
    public static class VNSeslendirme
    {
        public const string Klasor = VNYol.Kok + "/Audio/Ses";
        static T V<T>(string yol) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>($"{VNYol.Veri}/{yol}.asset"); if (!a) throw new Exception("Bulunamadı: " + yol); return a; }
        static StoryNode Dugum(string id) => V<StoryNode>("Hikaye/" + id);
        static string Sade(string s) => s.Replace("08.59", "sekiz elli dokuz").Replace("23.12", "yirmi üç on iki").Trim().Trim('"');

        [MenuItem("Tools/Nora VN/Seslendirmeyi bağla")]
        public static void Bagla()
        {
            AssetDatabase.Refresh(); var metin = new Dictionary<string, string>(); foreach (var s in File.ReadAllLines("Tools/VNAudio/seslendirme.csv").Skip(1)) { var p = s.Split(';'); if (p.Length > 3) metin[Path.GetFileNameWithoutExtension(p[0])] = p[3]; }
            YeniSatirlar(metin); int n = 0, sorun = 0;
            foreach (var yol in Directory.GetFiles(Klasor, "*.wav").Select(f => f.Replace('\\', '/')).OrderBy(f => f))
            {
                string ad = Path.GetFileNameWithoutExtension(yol); var im = (AudioImporter)AssetImporter.GetAtPath(yol); if (im.forceToMono) { im.forceToMono = false; im.SaveAndReimport(); }   // buğulu iç sesler stereo
                var ses = AssetDatabase.LoadAssetAtPath<AudioClip>(yol); if (!metin.TryGetValue(ad, out var beklenen)) { Debug.LogError("[NoraVN] Listede olmayan ses: " + ad); sorun++; continue; }
                string hata = Yerlestir(ad, ses, beklenen); if (hata != null) { Debug.LogError($"[NoraVN] {ad}: {hata}"); sorun++; } else n++;
            }
            AssetDatabase.SaveAssets(); var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); Debug.Log($"[NoraVN] {n} ses bağlandı, {sorun} sorun; denetimde {h.Count} sorun"); Sonuc = sorun + h.Count;
        }
        static int Sonuc;
        public static void RunCommandLine() { Bagla(); EditorApplication.Exit(Sonuc == 0 ? 0 : 1); }

        static void YeniSatirlar(Dictionary<string, string> metin)
        {
            var nora = V<CharacterDefinition>("Karakterler/Nora"); string T(string ad) => metin[ad]; StoryLine Satir(string m, string ifade) => new StoryLine { speaker = nora, expression = ifade, text = m };
            var ani = Dugum("0c_NarAnisi"); string t = T("VO_0c_NarAnisi_N01_NoraIc"); if (!ani.lines.Any(l => l.text == t)) { var l = Satir(t, "Normal"); l.background = V<BackgroundDefinition>("ArkaPlanlar/Koy"); ani.lines.Add(l); EditorUtility.SetDirty(ani); }   // anıdan köye dönülür, sonra eve girilir
            var lethe = Dugum("10b_LetheOyunu"); t = T("VO_10b_LetheOyunu_N01_NoraIc"); if (!lethe.lines.Any(l => l.text == t)) { lethe.lines.Add(Satir(t, "Uzgun")); EditorUtility.SetDirty(lethe); }
            var has = Dugum("15_HastanedeUyanis"); int yer = has.lines.FindIndex(l => l.text == T("VO_15_HastanedeUyanis_02_Anne")) + 1; if (yer < 1) throw new Exception("Annenin ilk satırı bulunamadı");
            foreach (var kod in new[] { "N01", "N02", "N03" }) { t = T($"VO_15_HastanedeUyanis_{kod}_Anne"); if (!has.lines.Any(l => l.text == t)) { has.lines.Insert(yer, new StoryLine { speaker = V<CharacterDefinition>("Karakterler/Anne"), expression = "Normal", text = t }); EditorUtility.SetDirty(has); } yer++; }   // Büşra istedi, 2026-12-20
            void AnneEkle(string sonra, params string[] kodlar) { int y = has.lines.FindIndex(l => l.text == sonra) + 1; if (y < 1) throw new Exception("Hastanede satır bulunamadı: " + sonra); foreach (var kod in kodlar) { var m = T($"VO_15_HastanedeUyanis_{kod}_Anne"); if (!has.lines.Any(l => l.text == m)) { has.lines.Insert(y, new StoryLine { speaker = V<CharacterDefinition>("Karakterler/Anne"), expression = "Normal", text = m }); EditorUtility.SetDirty(has); } y++; } }
            AnneEkle("Onu kaybettik canım.", "N04", "N05"); AnneEkle("Annesi saate baktı.", "N06", "N07");
            var fan = Dugum("09_FanuslarinUlkesi"); t = T("VO_09_FanuslarinUlkesi_N01_Tempus"); var eski = fan.lines.Find(l => l.text.StartsWith("Unutulan her anının")); if (eski != null && eski.text != t) { eski.text = t; EditorUtility.SetDirty(fan); } if (!fan.lines.Any(l => l.text == t)) { int y = fan.lines.FindIndex(l => l.text == T("VO_09_FanuslarinUlkesi_05_Tempus")); if (y < 0) throw new Exception("Tempus'un ilk satırı bulunamadı"); var ilk = fan.lines[y]; fan.lines.Insert(y + 1, new StoryLine { speaker = ilk.speaker, expression = ilk.expression, text = t }); EditorUtility.SetDirty(fan); }
            t = T("VO_15_HastanedeUyanis_N08_Nora"); if (!has.lines.Any(l => l.text == t)) { int y = has.lines.FindIndex(l => l.text == T("VO_15_HastanedeUyanis_N07_Anne")); if (y < 0) throw new Exception("Annenin mezar satırı bulunamadı"); has.lines.Insert(y, Satir(t, "Uzgun")); EditorUtility.SetDirty(has); }
            KopruSonucu(0, "02a_KenaraYaklas", T("VO_02_KirikKopru_N01_Anlatici")); KopruSonucu(1, "02b_SayfayiDuzelt", T("VO_02_KirikKopru_N02_Anlatici"));
            string yol = VNYol.Veri + "/Hikaye/00b1_Merdiven.asset"; if (AssetDatabase.LoadAssetAtPath<StoryNode>(yol)) return;
            var oda = Dugum("00b_TabloOdasi"); var d = ScriptableObject.CreateInstance<StoryNode>(); d.id = "00b1_Merdiven"; d.title = oda.title; d.authorNote = "Yapbozdan sonra, çatı katından önce tek satır."; d.background = oda.background; d.ambience = oda.ambience;
            foreach (var c in oda.cast) d.cast.Add(new StageChange { character = c.character, hide = c.hide, slot = c.slot, pose = c.pose, offset = c.offset, scale = c.scale, flip = c.flip });
            d.lines.Add(Satir(T("VO_00b_TabloOdasi_N01_NoraIc"), "Normal")); d.next = oda.next; AssetDatabase.CreateAsset(d, yol); oda.next = d; EditorUtility.SetDirty(oda);
            var b = V<StoryChapter>("Bolum01"); b.nodes.Insert(b.nodes.IndexOf(oda) + 1, d); EditorUtility.SetDirty(b);
        }

        /// <summary>Köprüdeki seçeneğin sonucu: tek satır, sonra hikâye ortak yoldan sürer.</summary>
        static void KopruSonucu(int secenek, string id, string metin)
        {
            string yol = $"{VNYol.Veri}/Hikaye/{id}.asset"; if (AssetDatabase.LoadAssetAtPath<StoryNode>(yol)) return; var k = Dugum("02_KirikKopru");
            var d = ScriptableObject.CreateInstance<StoryNode>(); d.id = id; d.title = k.title; d.authorNote = "Köprü seçiminin sonucu: " + k.choices[secenek].text; d.background = k.background; d.ambience = k.ambience; d.next = k.next; d.lines.Add(new StoryLine { text = metin }); AssetDatabase.CreateAsset(d, yol);
            k.choices[secenek].next = d; EditorUtility.SetDirty(k); var b = V<StoryChapter>("Bolum01"); b.nodes.Insert(b.nodes.IndexOf(k) + 1 + secenek, d); EditorUtility.SetDirty(b);
        }

        /// <summary>Sesi yerine koyar; sorun varsa nedenini döndürür.</summary>
        static string Yerlestir(string ad, AudioClip ses, string beklenen)
        {
            var p = ad.Split('_'); string kod = p[p.Length - 2], id = string.Join("_", p.Skip(1).Take(p.Length - 3)); var n = Dugum(id); string var_;
            T Ayar<T>(string a) where T : ScriptableObject => V<T>("MiniOyunlar/" + a);
            string Uyar(string metin) { metin = metin.Contains("Nora: ") ? metin.Substring(metin.IndexOf("Nora: ") + 6) : metin; return Sade(metin) == Sade(beklenen) ? null : "metin uyuşmuyor: " + metin; }
            if (char.IsDigit(kod[0]))
            {
                int i = int.Parse(kod) - 1; if (i >= n.lines.Count || Uyar(n.lines[i].text) != null) { int j = n.lines.FindIndex(l => Uyar(l.text) == null); if (j >= 0) i = j; }   // araya yeni satır girmişse numara kayar
                if (i >= n.lines.Count || Uyar(n.lines[i].text) != null) foreach (var d in V<StoryChapter>("Bolum01").nodes) { var l = d.lines.Find(x => Uyar(x.text) == null); if (l != null) { l.voice = ses; EditorUtility.SetDirty(d); return null; } }   // satır başka düğüme taşınmış (tamamlanan mektup)
                if (i >= n.lines.Count) return "satır yok"; var_ = Uyar(n.lines[i].text); if (var_ != null) return var_; n.lines[i].voice = ses; EditorUtility.SetDirty(n); return null;
            }
            if (kod[0] == 'N')
            {
                foreach (var d in V<StoryChapter>("Bolum01").nodes) foreach (var l in d.lines) if (l.text == beklenen) { l.voice = ses; EditorUtility.SetDirty(d); return null; }
                return "yeni satır oyunda yok";
            }
            switch (id + "_" + kod)
            {
                case "00a_EvKoridor_G01": { var a = Ayar<SearchRoomSettings>("Ayar_EvKoridoru"); var h = a.hotspots.Single(x => x.kind == HotspotKind.Anahtar); if ((var_ = Uyar(h.message)) != null) return var_; h.voice = ses; EditorUtility.SetDirty(a); return null; }
                case "00b_TabloOdasi_G01": { var a = Ayar<JigsawSettings>("Ayar_TabloYapboz"); if ((var_ = Uyar(a.solvedMessage)) != null) return var_; a.solvedVoice = ses; EditorUtility.SetDirty(a); return null; }
                case "09a_YolAyrimi_G01": case "09a_YolAyrimi_G02": { var a = Ayar<DirectionSettings>("Ayar_YonSecimi"); var o = a.options.SingleOrDefault(x => !x.correct && Uyar(x.wrongText) == null); if (o == null) return "yanlış yol yazısı yok"; o.wrongVoice = ses; EditorUtility.SetDirty(a); return null; }
                case "09c_CepSaati_G01": { var a = Ayar<ClockCodeSettings>("Ayar_YolAyrimi0859"); if ((var_ = Uyar(a.rightMessage)) != null) return var_; a.rightVoice = ses; EditorUtility.SetDirty(a); return null; }
                case "07_IlkMektup_M01": n.cutsceneVoice = ses; EditorUtility.SetDirty(n); return null;
            }
            return "bu kod için yer tanımlı değil";
        }
    }
}
