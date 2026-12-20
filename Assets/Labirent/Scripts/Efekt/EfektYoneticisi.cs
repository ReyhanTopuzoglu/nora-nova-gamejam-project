using System.Collections.Generic;
using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Parıltı, toz ve baloncukları tek havuzdan çizer. Ortam baloncukları kameranın çevresinde seyrek dolaşır.</summary>
    [DefaultExecutionOrder(-45)]
    public class EfektYoneticisi : MonoBehaviour
    {
        public static EfektYoneticisi Ornek { get; private set; }
        public Sprite[] pariltiKareleri, baloncuklar; public Sprite tozSprite; public Material isiksizMalzeme; public Camera kamera;
        public int ortamBaloncugu = 7;

        enum Tur { Parilti, Toz, Baloncuk, Ortam }
        class Parca { public SpriteRenderer r; public Vector2 konum, hiz; public float yas, omur, faz; public Tur tur; }
        readonly List<Parca> canli = new List<Parca>(); readonly Stack<Parca> bos = new Stack<Parca>(); int ortam;

        void Awake() => Ornek = this;

        Parca Yeni(Tur tur, Vector2 p, Vector2 hiz, float omur, Sprite s, Color renk)
        {
            var k = bos.Count > 0 ? bos.Pop() : new Parca();
            if (!k.r)
            {
                k.r = new GameObject("Efekt").AddComponent<SpriteRenderer>(); k.r.transform.SetParent(transform, false);
                k.r.sharedMaterial = isiksizMalzeme; k.r.sortingLayerName = "Efekt";
            }
            k.tur = tur; k.konum = p; k.hiz = hiz; k.omur = omur; k.yas = 0; k.faz = Random.value * 6.28f;
            k.r.sprite = s; k.r.color = renk; k.r.enabled = true; k.r.transform.localScale = Vector3.one; k.r.transform.position = p; canli.Add(k); return k;
        }

        public void Parilti(Vector2 p, int adet, float yayilma)
        {
            for (int i = 0; i < adet; i++)
                Yeni(Tur.Parilti, p + Random.insideUnitCircle * yayilma, new Vector2(Random.Range(-.3f, .3f), Random.Range(.1f, .8f)), Random.Range(.5f, 1.2f), pariltiKareleri[0], Color.white);
        }

        public void Toz(Vector2 p)
        {
            var k = Yeni(Tur.Toz, p, new Vector2(Random.Range(-.7f, .7f), Random.Range(.15f, .5f)), Random.Range(.4f, .9f), tozSprite, new Color(.8f, .66f, .84f, .8f));
            k.r.transform.localScale = Vector3.one * Random.Range(2, 4);
        }

        public void Baloncuk(Vector2 p, bool kucuk = false) =>
            Yeni(Tur.Baloncuk, p, new Vector2(Random.Range(-.15f, .15f), Random.Range(.35f, .7f)), Random.Range(3f, 5f), baloncuklar[kucuk ? 0 : Random.Range(0, baloncuklar.Length)], new Color(1, 1, 1, .9f));

        void OrtamEkle()
        {
            float y = kamera.orthographicSize, x = y * kamera.aspect; Vector2 m = kamera.transform.position; ortam++;
            Yeni(Tur.Ortam, m + new Vector2(Random.Range(-x, x), Random.Range(-y - 2, y)), new Vector2(Random.Range(-.1f, .1f), Random.Range(.2f, .42f)), Random.Range(9f, 16f), baloncuklar[Random.Range(0, baloncuklar.Length)], new Color(1, 1, 1, 0));
        }

        void Update()
        {
            while (ortam < ortamBaloncugu) OrtamEkle();
            for (int i = canli.Count - 1; i >= 0; i--)
            {
                var k = canli[i]; k.yas += Time.deltaTime; float t = k.yas / k.omur;
                if (t >= 1)
                {
                    k.r.enabled = false; canli.RemoveAt(i); bos.Push(k);
                    if (k.tur == Tur.Ortam) ortam--;
                    if (k.tur == Tur.Baloncuk) Parilti(k.konum + Vector2.up * .4f, 2, .25f);   // patlarken ışır
                    continue;
                }
                k.konum += k.hiz * Time.deltaTime; var p = k.konum;
                if (k.tur >= Tur.Baloncuk) p.x += Mathf.Sin(k.yas * 1.3f + k.faz) * .22f;
                k.r.transform.position = new Vector3(Mathf.Round(p.x * 32) / 32, Mathf.Round(p.y * 32) / 32, 0);
                if (k.tur == Tur.Parilti) k.r.sprite = pariltiKareleri[Mathf.Min(pariltiKareleri.Length - 1, (int)(t * pariltiKareleri.Length))];
                if (k.tur == Tur.Toz) k.r.color = new Color(.8f, .66f, .84f, .8f * (1 - t));
                if (k.tur == Tur.Ortam) k.r.color = new Color(1, 1, 1, .75f * Mathf.Clamp01(Mathf.Min(t, 1 - t) * 6));
            }
        }
    }
}
