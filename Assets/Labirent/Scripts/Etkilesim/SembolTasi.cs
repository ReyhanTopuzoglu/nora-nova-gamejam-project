using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LumiLabirent
{
    public enum Sembol { Ay, Yildiz, KumSaati }

    /// <summary>Duvardaki ay, yıldız ya da kum saati taşı. Seçimi kapıya bildirir.</summary>
    public class SembolTasi : Etkilesimli
    {
        public Sembol sembol; public SembolKapisi kapi; public SpriteRenderer tas; public Light2D isik;
        public override bool Etkin => !kapi.Acildi;
        bool mesgul;

        public override void Yaklasildi() { if (!mesgul) isik.intensity = .45f; }
        public override void Uzaklasildi()
        {
            if (kapi.Acildi) return;   // doğru cevabın ışığı ve metni kalsın
            if (!mesgul) isik.intensity = 0;
            ArayuzYoneticisi.Ornek.MesajKapat();
        }
        public override void Etkiles() { if (!mesgul) StartCoroutine(kapi.Dene(this) ? Dogru() : Yanlis()); }

        IEnumerator Dogru()
        {
            isik.color = new Color(1, .85f, .5f); tas.color = new Color(1, .95f, .8f);
            EfektYoneticisi.Ornek.Parilti((Vector2)transform.position + Vector2.up, 14, 1.1f);
            for (float t = 0; t < 1; t += Time.deltaTime * 2) { isik.intensity = Mathf.Lerp(.4f, .9f, t); yield return null; }
        }

        IEnumerator Yanlis()
        {
            mesgul = true; var ilk = tas.transform.localPosition; var renk = isik.color;
            isik.color = new Color(.55f, .3f, .9f); isik.intensity = .9f; tas.color = new Color(.62f, .55f, .75f);
            for (float t = 0; t < .45f; t += Time.deltaTime) { tas.transform.localPosition = ilk + Vector3.right * ((Mathf.Sin(t * 60) > 0 ? 1 : -1) / 16f); yield return null; }
            tas.transform.localPosition = ilk; yield return new WaitForSeconds(.35f);
            tas.color = Color.white; isik.color = renk; isik.intensity = 0; mesgul = false;
        }
    }
}
