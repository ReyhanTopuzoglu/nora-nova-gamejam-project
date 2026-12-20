using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LetheGolu
{
    /// <summary>Mum titremesi, parıltılar, su halkaları ve yol ışıkları. Yalnız görseldir, oynanışı etkilemez.</summary>
    public class Efektler : MonoBehaviour
    {
        public SpriteRenderer[] mumlar; public SpriteRenderer gecitHalesi, zemin; public Sprite[] parilti, halka; public Sprite piksel; public Material toplamali, duz;
        public static readonly Color Altin = new Color(1f, .80f, .48f), Mor = new Color(.80f, .56f, 1f), Su = new Color(.58f, .60f, 1f);
        readonly Stack<SpriteRenderer> havuz = new Stack<SpriteRenderer>(); float[] faz; float sonraki, parlama, parlamaHedef, gecit = .22f, gecitHedef = .22f; Material su;

        void Awake() { su = zemin.material; faz = new float[mumlar.Length]; for (int i = 0; i < faz.Length; i++) faz[i] = Random.value * 50; }
        public void GoluParlat() => parlamaHedef = 1;
        public void GecidiParlat(float g) => gecitHedef = g;

        void Update()
        {
            for (int i = 0; i < mumlar.Length; i++) { float n = Mathf.PerlinNoise(faz[i], Time.time * 2.6f); mumlar[i].color = new Color(1, .66f, .34f, Mathf.Round((.2f + n * .3f) * 14) / 14); }
            parlama = Mathf.MoveTowards(parlama, parlamaHedef, Time.deltaTime * .4f); su.SetFloat("_Parlama", parlama);
            gecit = Mathf.MoveTowards(gecit, gecitHedef, Time.deltaTime * .5f); gecitHalesi.color = new Color(1, .72f, .5f, gecit * (.88f + .12f * Mathf.Sin(Time.time * 2.2f)));
            if ((sonraki -= Time.deltaTime) < 0) { sonraki = Random.Range(.25f, .7f) / (1 + parlama * 2); Parilti(new Vector2(Random.Range(7f, 26f), Random.Range(2.5f, 11f)), 1, 0, Random.value < .5f ? Altin : Mor, .5f); }
        }

        SpriteRenderer Al(Vector2 p, Sprite s, Color c, Material m, string katman, int sira)
        {
            SpriteRenderer r; if (havuz.Count > 0) r = havuz.Pop(); else { r = new GameObject("Efekt").AddComponent<SpriteRenderer>(); r.transform.SetParent(transform); }
            r.gameObject.SetActive(true); r.sprite = s; r.sharedMaterial = m; r.sortingLayerName = katman; r.sortingOrder = sira; r.transform.position = Girdi.Oturt(p); r.color = c; return r;
        }
        void Birak(SpriteRenderer r) { r.gameObject.SetActive(false); havuz.Push(r); }

        public void Parilti(Vector2 merkez, int adet, float yaricap, Color renk, float yuksel = 1)
        {
            for (int i = 0; i < adet; i++) { var u = Random.insideUnitCircle * yaricap; StartCoroutine(Parla(merkez + new Vector2(u.x, u.y * .55f), renk, yuksel, adet > 1 ? Random.value * .25f : 0)); }
        }
        IEnumerator Parla(Vector2 p, Color c, float yuksel, float gecikme)
        {
            yield return new WaitForSeconds(gecikme); var r = Al(p, parilti[0], c, toplamali, "Efekt", 10); float s = Random.Range(.5f, .9f), x = Random.Range(-.3f, .3f);
            for (float t = 0; t < 1; t += Time.deltaTime / s) { r.sprite = parilti[Mathf.Min((int)(t * parilti.Length), parilti.Length - 1)]; r.transform.position = Girdi.Oturt(p + new Vector2(x * t, yuksel * t)); yield return null; }
            Birak(r);
        }

        /// <summary>Taşın çevresindeki suda genişleyen halka.</summary>
        public void Halka(Vector2 yuzey, Color c) => StartCoroutine(Yayil(yuzey + Vector2.down * 6 / 16f, c));
        IEnumerator Yayil(Vector2 p, Color c)
        {
            var r = Al(p, halka[0], c, duz, "Zemin", 5);
            for (float t = 0; t < 1; t += Time.deltaTime / .95f) { r.sprite = halka[Mathf.Min((int)(t * halka.Length), halka.Length - 1)]; yield return null; }
            Birak(r);
        }

        /// <summary>İki taş arasındaki suya kalıcı ışık noktaları dizer.</summary>
        public void YolCiz(Vector2 a, Vector2 b, Color c) { float boy = (b - a).magnitude; for (float d = 1.4f; d < boy - 1.3f; d += .32f) StartCoroutine(Nokta(Vector2.Lerp(a, b, d / boy) + Vector2.down * .45f, c, d)); }
        IEnumerator Nokta(Vector2 p, Color c, float f)
        {
            yield return new WaitForSeconds(f * .12f); var r = Al(p, piksel, c, toplamali, "Zemin", 6); r.transform.localScale = Vector3.one * .5f;
            while (true) { c.a = .5f + .5f * Mathf.Max(0, Mathf.Sin(Time.time * 3 - f * 1.6f)); r.color = c; yield return null; }
        }
    }
}
