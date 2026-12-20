using System.Collections;
using UnityEngine;

namespace LumiLabirent
{
    /// <summary>B mekaniği: doğru sembol seçilince yere gömülen taş duvar. Doğru sembol Inspector'dan değiştirilebilir.</summary>
    public class SembolKapisi : MonoBehaviour
    {
        public Sembol dogruSembol = Sembol.KumSaati;
        public SpriteRenderer kapi; public Sprite[] kareler; public Collider2D engel;
        public float acilmaSuresi = 1.8f;
        [TextArea] public string yanlisMetni, dogruMetni;
        public bool Acildi { get; private set; }
        public bool GecisAcik => !engel.enabled;
        public int YanlisSayisi { get; private set; }

        public bool Dene(SembolTasi tas)
        {
            if (Acildi) return false;
            if (tas.sembol != dogruSembol) { YanlisSayisi++; SesYoneticisi.Ornek.Carpma(.7f); ArayuzYoneticisi.Ornek.MesajGoster(yanlisMetni); return false; }
            Acildi = true; SesYoneticisi.Ornek.Onay(); ArayuzYoneticisi.Ornek.MesajGoster(dogruMetni, 3.5f); StartCoroutine(Ac(tas.transform.position)); return true;
        }

        IEnumerator Ac(Vector2 tas)
        {
            var e = EfektYoneticisi.Ornek; Vector2 p = transform.position; var ilk = kapi.transform.localPosition;
            for (float t = 0; t < 1; t += Time.deltaTime * 1.6f)   // ışık taştan kapıya akar
            { if (Random.value < .5f) e.Parilti(Vector2.Lerp(tas, p, t) + Vector2.up * (1 + Mathf.Sin(t * 3.14f) * .6f), 1, .15f); yield return null; }
            SesYoneticisi.Ornek.TasKapi();
            for (float t = 0; t < 1; t += Time.deltaTime / acilmaSuresi)
            {
                kapi.sprite = kareler[Mathf.Min(kareler.Length - 1, (int)(t * kareler.Length))];
                kapi.transform.localPosition = ilk + Vector3.right * ((Mathf.Sin(t * 110) > 0 ? 1 : 0) / 16f);
                if (Random.value < .35f) e.Toz(p + new Vector2(Random.Range(-1f, 1f), Random.Range(0f, .3f)));
                if (Random.value < .15f) e.Parilti(p + new Vector2(Random.Range(-1f, 1f), Random.Range(0f, 2f)), 1, .4f);
                yield return null;
            }
            kapi.sprite = kareler[kareler.Length - 1]; kapi.transform.localPosition = ilk; engel.enabled = false;
            e.Parilti(p + Vector2.up, 16, 1.4f);
            for (int i = 0; i < 6; i++) e.Baloncuk(p + new Vector2(Random.Range(-1f, 1f), Random.Range(0f, 1.5f)), i % 2 == 0);
        }
    }
}
