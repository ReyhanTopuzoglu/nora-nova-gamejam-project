using System.Linq;
using DilekAgaci;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace NoraVN.EditorTools
{
    /// <summary>DilekAgaci sahnesine tıklanan anıları ekler. Ağaca ve öteki nesnelere dokunmaz; tekrar çalıştırılırsa yalnızca kendi nesnesini yeniler.</summary>
    public static class DilekAnilariKurucu
    {
        public static void RunKur()
        {
            var sahne = EditorSceneManager.OpenScene("Assets/DilekAgaci/Scenes/DilekAgaci.unity"); foreach (var g in sahne.GetRootGameObjects().Where(g => g.name == "DilekAnilari")) Object.DestroyImmediate(g);
            var k = new GameObject("DilekAnilari").AddComponent<DilekAnilari>(); k.sekans = Object.FindFirstObjectByType<AgacSekans>(); k.kamera = Camera.main; var kurdeleler = Object.FindObjectsByType<AgacKurdele>(FindObjectsSortMode.None);
            var t = UI.Tuval("DilekCanvas", 50); t.transform.SetParent(k.transform, false); k.tuval = t; k.ses = k.gameObject.AddComponent<AudioSource>(); k.ses.playOnAwake = false; k.ses.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/NoraVN/Audio/Pelerin_Parilti.wav");
            var ust = UI.Kutu(t.transform, "Isaretler"); ust.Dolu(); k.isaretler = ust.gameObject.AddComponent<CanvasGroup>();

            Button Isaret(string ad, float w, float h, string simge, float boy)
            {
                var i = UI.Resim(ust, ad, null, Color.clear, true); i.rectTransform.Yer(.5f, .5f, 0, 0, w, h); i.gameObject.AddComponent<CanvasGroup>(); var b = i.gameObject.AddComponent<Button>(); b.navigation = new Navigation { mode = Navigation.Mode.None };
                var d = UI.Resim(i.transform, "Daire", "UI/UI_Daire", UI.A(UI.Koyu, .88f)); d.rectTransform.Yer(.5f, .5f, 0, 0, boy, boy); UI.Resim(d.transform, "Cizgi", "UI/UI_DaireCizgi", UI.A(UI.Altin, .9f)).rectTransform.Dolu(); UI.Resim(d.transform, "Simge", simge, UI.Altin).rectTransform.Dolu(boy * .2f, boy * .2f, boy * .2f, boy * .2f);
                UI.Renkler(b); b.targetGraphic = d; return b;
            }
            void Ani(string harf, string baslik, string metin, string video = null)
            {
                var kr = kurdeleler.Single(x => x.name == "Kurdele_" + harf); float o = 1920f / AgacRuzgar.W; var v = video == null ? null : AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/NoraVN/Video/" + video + ".mp4"); if (video != null && !v) throw new System.Exception("Video yok: " + video);
                k.anilar.Add(new DilekAnilari.Ani { title = baslik, text = metin, video = v, kurdele = kr, isaret = Isaret("Ani_" + harf, (kr.kutu.z - kr.kutu.x) * o * .7f, (kr.kutu.w - kr.kutu.y) * o * .75f, "UI/UI_Buyutec", 54) });
            }
            // Metinler Claude'un taslağı, Büşra'nın onayı bekleniyor. Anlatıcının sözüne uyar: kimi gerçekleşmiş, kimi yarım kalmış, kimi unutulmuş.
            Ani("A", "Gerçekleşmiş bir dilek", "Bir çocuk, ilk kar yağdığında babasının eve dönmüş olmasını dilemiş. O sabah karın üstünde eve doğru gelen ayak izleri varmış.");
            Ani("C", "", "", "ANI_NarYeme");
            Ani("F", "Yarım kalmış bir dilek", "Biri denizi görmeyi dilemiş. Bavulunu hazırlamış, kapının yanına koymuş. Bavul hâlâ orada duruyormuş.");
            Ani("G", "Unutulmuş bir dilek", "Yazının çoğu silinmiş. Yalnızca tek bir kelime okunuyor: \"Keşke...\"");
            k.anaIsaret = Isaret("AnaKurdele", 110, 220, "UI/UI_Yildiz", 72);

            var ip = UI.Resim(ust, "Ipucu", "UI/UI_Dugme", UI.A(UI.Koyu, .72f)); ip.rectTransform.Yer(.5f, 0, 0, 30, 1120, 58); UI.Metin(ip.transform, "Yazi", "Kurdelelere dokunup anılara bak. Hazır olunca yıldızlı kurdeleye dokun.", 30, UI.Yazi).rectTransform.Dolu(20, 0, 20, 0);
            var p = UI.Pencere(t.transform, "AniPenceresi", "", 1000, 470, out var kok); k.pencere = kok; var zb = kok.AddComponent<Button>(); zb.transition = Selectable.Transition.None; zb.navigation = new Navigation { mode = Navigation.Mode.None };
            k.baslik = p.Find("Baslik").GetComponent<TMPro.TMP_Text>(); k.metin = UI.Metin(p, "Metin", "", 38, UI.Yazi); ((RectTransform)k.metin.transform).Yer(.5f, 1, 0, -130, 840, 200); k.kapat = UI.Dugme(p, "Kapat", "Kapat"); ((RectTransform)k.kapat.transform).Yer(.5f, 0, 0, 40, 260, 70); kok.SetActive(false);
            EditorSceneManager.MarkSceneDirty(sahne); EditorSceneManager.SaveScene(sahne); Debug.Log($"[NoraVN] Dilek Ağacı anıları kuruldu: {k.anilar.Count}"); EditorApplication.Exit(0);
        }
    }
}
