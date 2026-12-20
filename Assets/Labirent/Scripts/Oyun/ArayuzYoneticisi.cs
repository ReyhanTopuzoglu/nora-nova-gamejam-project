using NoraDili;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LumiLabirent
{
    /// <summary>Bütün ekran yazıları ve dairesel geçiş. Metinler sahnedeki Text bileşenlerinden düzenlenir.</summary>
    [DefaultExecutionOrder(-60)]
    public class ArayuzYoneticisi : MonoBehaviour
    {
        public static ArayuzYoneticisi Ornek { get; private set; }
        public CanvasScaler olcek; public Camera kamera; public Vector2Int referans = new Vector2Int(480, 270);
        public GameObject baslangic, mesaj, duraklama, bitis, kontroller; public Text mesajMetni, bitisSuresi, cikisYazisi; public HaritaPaneli harita; public Image iris;
        Material irisMalzemesi; float mesajSonu, kontrolSonu;

        void Awake()
        {
            Ornek = this; irisMalzemesi = new Material(iris.material); iris.material = irisMalzemesi; irisMalzemesi.SetFloat("_Yaricap", 0); iris.enabled = true;
            foreach (var g in new[] { baslangic, mesaj, duraklama, bitis, kontroller }) g.SetActive(false);
            Olcekle();
        }

        // Piksel harfler yalnızca tam katlarla büyür.
        void Olcekle() => olcek.scaleFactor = Mathf.Max(1, Mathf.Min(Screen.width / referans.x, Screen.height / referans.y));

        void Update()
        {
            Olcekle();
            if (mesaj.activeSelf && Time.time > mesajSonu) mesaj.SetActive(false);
            if (kontroller.activeSelf && Time.time > kontrolSonu) kontroller.SetActive(false);
        }

        public void BaslangicGoster(bool a) => baslangic.SetActive(a);
        public void DuraklamaGoster(bool a) => duraklama.SetActive(a);
        public void KontrolleriGoster(float sure) { kontroller.SetActive(true); kontrolSonu = Time.time + sure; }
        public void KontrolleriGizle() => kontroller.SetActive(false);
        public void MesajGoster(string m, float sure = 9) { KontrolleriGizle(); mesajMetni.text = Dil.T(m); mesaj.SetActive(true); mesajSonu = Time.time + sure; }
        public void MesajKapat() { if (mesaj) mesaj.SetActive(false); }
        public void BitisGoster(float sn) { bitis.SetActive(true); bitisSuresi.text = Dil.T($"Süre: {(int)sn / 60}:{(int)sn % 60:00}"); }

        /// <summary>0 kapalı, 1 açık.</summary>
        public IEnumerator Iris(float bas, float son, float sure, Transform merkez)
        {
            iris.enabled = true;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / sure)
            {
                Vector2 v = kamera.WorldToViewportPoint(merkez.position + Vector3.up * 1.1f);
                irisMalzemesi.SetVector("_Merkez", new Vector4(v.x, v.y, (float)Screen.width / Screen.height, referans.y));
                irisMalzemesi.SetFloat("_Yaricap", Mathf.Lerp(bas, son, Mathf.SmoothStep(0, 1, t)) * 2.1f); yield return null;
            }
            irisMalzemesi.SetFloat("_Yaricap", son * 2.1f); iris.enabled = son < 1;
        }
    }
}
