using UnityEngine;
using UnityEngine.InputSystem;

namespace Nora.YananEv
{
    /// <summary>Birinci şahıs oyuncu: WASD yürüme, Shift koşma, fare ile bakış, ESC ile imleci bırakma (tıklayınca geri kilitlenir).</summary>
    [RequireComponent(typeof(CharacterController))]
    public class OyuncuKontrol : MonoBehaviour
    {
        [Header("Hız (m/sn)")]
        public float yurume = 2.1f;
        public float kosma = 4.3f;
        [Tooltip("Hızlanma ve durma yumuşaklığı (sn)")] public float ivme = 0.11f;
        public float yercekimi = 18f;

        [Header("Bakış")]
        public Transform kameraYuvasi;
        [Tooltip("Derece / fare sayımı")] public float hassasiyet = 0.09f;
        [Range(0f, 0.08f)] public float bakisYumusatma = 0.025f;
        public float enFazlaDikey = 82f;
        public bool baslangictaKilitle = true;

        public Vector3 Hiz { get; private set; }
        public float YatayHiz => new Vector2(Hiz.x, Hiz.z).magnitude;
        public bool Kosuyor { get; private set; }
        public bool Yerde => kontrol.isGrounded;
        /// <summary>1 serbest, 0 durgun. Kiriş düşerken oyuncuyu hafifçe yavaşlatmak için kullanılır.</summary>
        public float HareketCarpani { get; set; } = 1f;
        /// <summary>Açıkken klavye ve fare okunmaz; oyuncuyu sahne yürütür (nefes süresi dolunca evden çıkış).</summary>
        public bool Kilitli { get; set; }
        /// <summary>Kilitliyken kullanılan yürüme girdisi (x sağ, y ileri; -1..1).</summary>
        public Vector2 OtomatikGirdi { get; set; }
        /// <summary>Bakışı yönlendirir; o anki yumuşatmayla döner. Kilitliyken sahnenin kamerayı çevirmesi için.</summary>
        public void BakisAyarla(float yon, float egim) { bakisHedef = new Vector2(yon, Mathf.Clamp(egim, -enFazlaDikey, enFazlaDikey)); }
        public float Egim => bakis.y;

        Vector3 itme; float itmeSuresi, itmeZamani = 1f;
        /// <summary>Oyuncuyu verilen yöne kısa süre geriletir (kiriş koparken irkilip geri basma). Bakışa karışmaz, çarpışma geçerlidir.</summary>
        public void Sendele(Vector3 yol, float sure) { itme = yol; itmeSuresi = Mathf.Max(0.05f, sure); itmeZamani = 0f; }

        CharacterController kontrol;
        Vector3 yatay, yatayTurev;
        Vector2 bakisHedef, bakis, bakisTurev;
        float dikey;
        int kilitKaresi = -10;

        void Awake()
        {
            kontrol = GetComponent<CharacterController>();
            bakisHedef = bakis = new Vector2(transform.eulerAngles.y, 0f);
        }

        void OnEnable() { if (baslangictaKilitle) Kilitle(true); }
        void OnDisable() { Kilitle(false); }

        void Kilitle(bool k)
        {
            Cursor.lockState = k ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !k; imlecSerbest = !k; kilitKaresi = Time.frameCount;
        }
        bool imlecSerbest;
        public bool ImlecSerbest => imlecSerbest;

        void Update()
        {
            var k = Keyboard.current; var f = Mouse.current;
            if (Kilitli) { k = null; f = null; }
            if (k != null && k.escapeKey.wasPressedThisFrame) Kilitle(false);
            else if (imlecSerbest && f != null && f.leftButton.wasPressedThisFrame) Kilitle(true);

            // İmleç yeni kilitlendiğinde gelen sıçrama okunmaz
            if (!imlecSerbest && f != null && Time.frameCount > kilitKaresi + 2)
            {
                Vector2 d = f.delta.ReadValue() * hassasiyet;
                bakisHedef.x += d.x; bakisHedef.y = Mathf.Clamp(bakisHedef.y - d.y, -enFazlaDikey, enFazlaDikey);
            }
            bakis = Vector2.SmoothDamp(bakis, bakisHedef, ref bakisTurev, bakisYumusatma);
            transform.rotation = Quaternion.Euler(0f, bakis.x, 0f);
            if (kameraYuvasi) kameraYuvasi.localRotation = Quaternion.Euler(bakis.y, 0f, 0f);

            Vector2 g = Vector2.zero;
            if (k != null && !imlecSerbest)
            {
                g.x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
                g.y = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
            }
            if (Kilitli) g = OtomatikGirdi;
            g = Vector2.ClampMagnitude(g, 1f);
            Kosuyor = !Kilitli && k != null && k.shiftKey.isPressed && g.sqrMagnitude > 0.01f;
            Vector3 hedef = (transform.right * g.x + transform.forward * g.y) * ((Kosuyor ? kosma : yurume) * HareketCarpani);
            yatay = Vector3.SmoothDamp(yatay, hedef, ref yatayTurev, ivme);

            Vector3 it = Vector3.zero; if (itmeZamani < itmeSuresi) { it = itme / itmeSuresi * (Mathf.Sin(itmeZamani / itmeSuresi * Mathf.PI) * Mathf.PI * 0.5f); itmeZamani += Time.deltaTime; }
            dikey = kontrol.isGrounded ? -3f : dikey - yercekimi * Time.deltaTime;   // küçük aşağı itiş: basamakta ve zeminde temas kopmaz
            kontrol.Move((yatay + it + Vector3.up * dikey) * Time.deltaTime);
            Hiz = kontrol.velocity;
        }

        /// <summary>Oyuncuyu verilen yere ve yöne taşır (sahne başlangıcı, testler, ileride kayıt sistemi).</summary>
        public void Yerlestir(Vector3 konum, float yon, float egim = 0f)
        {
            if (!kontrol) kontrol = GetComponent<CharacterController>();
            kontrol.enabled = false; transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yon, 0f)); kontrol.enabled = true;
            bakisHedef = bakis = new Vector2(yon, egim); bakisTurev = Vector2.zero; yatay = yatayTurev = Vector3.zero; dikey = 0f;
            if (kameraYuvasi) kameraYuvasi.localRotation = Quaternion.Euler(egim, 0f, 0f);
        }
    }
}
