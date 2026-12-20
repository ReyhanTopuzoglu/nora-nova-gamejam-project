using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Nora'nın fizik tabanlı hareketi. Sürtünmesiz gövde duvar boyunca kayar, takılmaz.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class OyuncuHareketi : MonoBehaviour
    {
        [Tooltip("Saniyede döşeme")] public float hiz = 5f;
        [Tooltip("Hızlanma ve durma yumuşaklığı")] public float ivme = 45f;

        public bool Acik { get; set; }
        public Vector2 Yon { get; private set; } = Vector2.down;
        public bool Yuruyor { get; private set; }

        public float GercekHiz => govde.linearVelocity.magnitude;

        Rigidbody2D govde; Vector2? otomatikHedef; Vector2 istek; bool dayandi; float sonCarpma = -1; static readonly ContactPoint2D[] temas = new ContactPoint2D[8];

        void Awake() => govde = GetComponent<Rigidbody2D>();

        /// <summary>Geçiş sahnelerinde Nora'yı bir noktaya yürütür.</summary>
        public void HedefeYuru(Vector2 hedef) => otomatikHedef = hedef;

        void Update()
        {
            istek = Acik ? Girdi.Hareket : Vector2.zero;
            if (otomatikHedef is Vector2 h)
            {
                var f = h - govde.position;
                if (f.magnitude < .08f) otomatikHedef = null; else istek = f.normalized * Mathf.Clamp(f.magnitude * 3, .25f, .55f);
            }
            Yuruyor = istek.sqrMagnitude > .01f;
            if (!Yuruyor) return;
            // Çapraz yürürken bakış yönü titremesin: yalnızca belirgin eksen değişince dön.
            bool yatay = Mathf.Abs(istek.x) > Mathf.Abs(istek.y) + .05f, dikey = Mathf.Abs(istek.y) > Mathf.Abs(istek.x) + .05f;
            if (yatay || (!dikey && Yon.x != 0)) Yon = new Vector2(Mathf.Sign(istek.x), 0);
            else Yon = new Vector2(0, Mathf.Sign(istek.y));
        }

        void FixedUpdate()
        {
            CarpmaBak(); govde.linearVelocity = Vector2.MoveTowards(govde.linearVelocity, istek * hiz, ivme * Time.fixedDeltaTime);
        }

        /// <summary>Duvara ya da bir nesneye doğrudan yürününce bir kez ses çıkar; duvar boyunca kayarken çıkmaz.</summary>
        void CarpmaBak()
        {
            bool simdi = false; var y = istek.normalized;
            if (istek.sqrMagnitude > .1f) for (int i = govde.GetContacts(temas) - 1; i >= 0; i--) simdi |= Vector2.Dot(temas[i].normal, y) < -.8f;
            if (simdi && !dayandi && Time.time - sonCarpma > .3f) { sonCarpma = Time.time; SesYoneticisi.Ornek.Carpma(); }
            dayandi = simdi;
        }
    }
}
