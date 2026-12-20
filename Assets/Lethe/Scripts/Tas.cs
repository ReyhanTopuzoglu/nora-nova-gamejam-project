using UnityEngine;

namespace LetheGolu
{
    /// <summary>Göldeki bir taşın görünüşü: sönük ve ışıklı gövde, sembol, hâle.</summary>
    public class Tas : MonoBehaviour
    {
        public int no; public Transform govdeKoku; public SpriteRenderer isikliGovde, sembol, hale; public Collider2D tiklamaAlani; public Durak durak;
        static readonly Color Altin = new Color(1f, .70f, .36f), Mor = new Color(.74f, .42f, 1f);

        float isik, isikHedef, uzerinde, sembolA, sembolHedef, basma, vurgu; bool yol, mor; Vector3 sembolYeri;
        public bool SembolAcik => sembolHedef > .8f && sembolA > .8f;
        public bool SembolKapali => sembolHedef == 0 && sembolA < .05f;
        public bool YolIsigi => yol && isik > .5f;
        public Vector2 Yuzey => durak.transform.position;

        void Awake() { sembolYeri = sembol.transform.localPosition; Uygula(); }

        public void SembolVer(Sprite s) => sembol.sprite = s;
        /// <summary>Başlangıç ekranındaki sönük oyma görünüşü.</summary>
        public void Soluk() { sembolHedef = .5f; isikHedef = 0; }
        public void Ac() { sembolHedef = 1; isikHedef = .75f; }
        public void Kapat() { sembolHedef = 0; isikHedef = 0; vurgu = 0; }
        public void Eslesti() { isikHedef = 1; vurgu = 1; }
        public void YoluAydinlat(bool morMu) { yol = true; mor = morMu; isikHedef = 1; vurgu = 1; sembolHedef = .85f; }
        public void Bas() => basma = 1;
        public void Uzerinde(bool u) => uzerinde = u ? .28f : 0;

        void Update()
        {
            float d = Time.deltaTime; isik = Mathf.MoveTowards(isik, isikHedef, d * 4); sembolA = Mathf.MoveTowards(sembolA, sembolHedef, d * 5); vurgu = Mathf.MoveTowards(vurgu, 0, d * 1.4f); basma = Mathf.MoveTowards(basma, 0, d * 5); Uygula();
        }

        void Uygula()
        {
            float B(float v) => Mathf.Round(v * 8) / 8;   // pixel art'a uygun basamaklı geçiş
            isikliGovde.color = new Color(1, 1, 1, B(isik)); sembol.color = new Color(1, 1, 1, B(sembolA));
            sembol.transform.localPosition = sembolYeri + Vector3.up * (sembolHedef > .9f && sembolA < .9f ? 1 / 16f : 0);   // açılırken bir piksel yükselir
            float nefes = yol ? .5f + .5f * Mathf.Sin(Time.time * 1.7f + no * .9f) : 0; var r = yol ? Color.Lerp(Altin, Mor, (mor ? .55f : 0) + nefes * .45f) : Altin;
            r.a = Mathf.Clamp01(Mathf.Max(isik < .1f ? uzerinde : 0, isik * (yol ? .42f + .12f * nefes : .3f)) + vurgu * .45f); hale.color = r;
            govdeKoku.localPosition = new Vector3(0, basma > .25f ? -1 / 16f : 0);   // Nora konunca taş hafifçe batar
        }
    }
}
