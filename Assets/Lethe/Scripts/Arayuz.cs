using System.Collections;
using UnityEngine;

namespace LetheGolu
{
    /// <summary>Üstteki hafıza paneli, ilerleme elmasları, kontrol yazısı ve dairesel geçiş.</summary>
    public class Arayuz : MonoBehaviour
    {
        public Transform panel; public PikselYazi yonerge; public SpriteRenderer[] elmaslar; public Sprite elmasDolu, elmasBos; public GameObject kontroller; public SpriteRenderer iris;
        public string baslaMetni = "Başlamak için tıkla", izleMetni = "Sembolleri aklında tut.", oynaMetni = "Aynı sembolleri eşleştir.";
        Material m; Vector3 panelYeri;
        public bool PanelAcik => panel.gameObject.activeSelf;

        void Awake() { m = iris.material; panelYeri = panel.position; kontroller.SetActive(false); Ilerleme(0); }
        public void Ilerleme(int n) { for (int i = 0; i < elmaslar.Length; i++) elmaslar[i].sprite = i < n ? elmasDolu : elmasBos; }

        public IEnumerator PaneliKapat()
        {
            for (float t = 0; t < 1; t += Time.deltaTime / .7f) { panel.position = Girdi.Oturt(panelYeri + Vector3.up * (t * t * 6)); yield return null; }
            panel.gameObject.SetActive(false);
        }

        public IEnumerator Iris(bool ac, float sure, Vector2 merkez)
        {
            iris.enabled = true; m.SetVector("_Merkez", merkez * Girdi.PPU);
            for (float t = 0; t < 1; t += Time.deltaTime / sure) { m.SetFloat("_Yaricap", Mathf.SmoothStep(0, 1, ac ? t : 1 - t) * 500); yield return null; }
            m.SetFloat("_Yaricap", ac ? 600 : 0); iris.enabled = !ac;
        }
    }
}
