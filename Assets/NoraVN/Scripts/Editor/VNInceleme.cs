using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN.EditorTools
{
    /// <summary>Açık olan VN_Oyun sahnesine nesne inceleme parçalarını ekler: işaret, metin paneli, büyüteçteki nokta. Sahnenin kalanına dokunmaz, yeniden çalıştırılabilir.</summary>
    public static class VNInceleme
    {
        public static void SahneyeEkle() { var s = EditorSceneManager.OpenScene(VNYol.Oyun); Kur(); EditorSceneManager.SaveScene(s); }
        static void Sil(Transform ust, string ad) { var t = ust.Find(ad); if (t) Object.DestroyImmediate(t.gameObject); }
        public static void Kur()
        {
            var v = Object.FindFirstObjectByType<InspectView>(FindObjectsInactive.Include); var kok = v.transform; var t = kok.parent; var resim = (RectTransform)t.Find("ArkaPlan/Simdiki"); var buyutec = t.Find("HikayeKatmani/Buyutec");
            foreach (var ad in new[] { "IsaretSablonu", "NesneMetni" }) Sil(kok, ad); Sil(buyutec, "Nokta");
            var isaret = UI.Resim(kok, "IsaretSablonu", "UI/UI_Daire", UI.A(UI.Koyu, .85f)); isaret.rectTransform.Yer(.5f, .5f, 0, 0, 58, 58); UI.Resim(isaret.transform, "Halka", "UI/UI_DaireCizgi", UI.Altin).rectTransform.Dolu(); UI.Resim(isaret.transform, "Simge", "UI/UI_Buyutec", new Color(1, .9f, .68f)).rectTransform.Dolu(14, 14, 14, 14);
            isaret.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false; isaret.gameObject.SetActive(false);
            var p = UI.Resim(kok, "NesneMetni", "UI/UI_Panel", new Color(1, 1, 1, .92f)); p.rectTransform.Yer(.5f, 0, 0, 92, 1440, 232); var ad2 = UI.Metin(p.transform, "Ad", "", 36, UI.Altin); ad2.rectTransform.Yer(.5f, 1, 0, -14, 1300, 48); var m = UI.Metin(p.transform, "Metin", "", 34, UI.Yazi); m.rectTransform.Dolu(60, 16, 60, 64); p.gameObject.SetActive(false);
            var ipucu = (RectTransform)kok.Find("Ipucu"); ipucu.sizeDelta = new Vector2(980, 52); ipucu.GetComponent<Image>().color = UI.A(UI.Koyu, .88f); ipucu.GetComponentInChildren<TMP_Text>(true).color = UI.Yazi; ipucu.GetComponentInChildren<TMP_Text>(true).text = "İşaretli yerlere tıkla, tekerlekle yakınlaş, sürükleyerek gez";
            var nokta = UI.Resim(buyutec, "Nokta", "UI/UI_Daire", UI.Altin); nokta.rectTransform.Yer(1, 1, 2, 2, 24, 24);
            UI.Bagla(v, "story", Object.FindFirstObjectByType<StoryManager>(FindObjectsInactive.Include), "picture", resim, "markerTemplate", isaret, "panel", p.gameObject, "title", ad2, "body", m); UI.Bagla(Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include), "inspectBadge", nokta.gameObject);
        }
    }
}
