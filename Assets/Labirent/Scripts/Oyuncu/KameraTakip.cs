using UnityEngine;

namespace LumiLabirent
{
    /// <summary>Yumuşak takip. Konum ekran pikseline yuvarlanır, harita dışına çıkmaz; kamera sarsıntısı yoktur.</summary>
    [RequireComponent(typeof(Camera))]
    public class KameraTakip : MonoBehaviour
    {
        public Transform hedef; public float yumusaklik = .16f; public Vector2 kaydirma = new Vector2(0, 1f); public Rect sinir;
        Camera kam; Vector2 konum, hiz;

        void Awake() => kam = GetComponent<Camera>();
        void Start() { konum = Sikistir(Istenen); Uygula(); }
        Vector2 Istenen => (Vector2)hedef.position + kaydirma;

        void LateUpdate()
        {
            if (Time.deltaTime > 0) konum = Vector2.SmoothDamp(konum, Sikistir(Istenen), ref hiz, yumusaklik);
            konum = Sikistir(konum); Uygula();
        }

        Vector2 Sikistir(Vector2 p)
        {
            float y = kam.orthographicSize, x = y * kam.aspect;
            p.x = sinir.width < 2 * x ? sinir.center.x : Mathf.Clamp(p.x, sinir.xMin + x, sinir.xMax - x);
            p.y = sinir.height < 2 * y ? sinir.center.y : Mathf.Clamp(p.y, sinir.yMin + y, sinir.yMax - y);
            return p;
        }

        void Uygula()
        {
            float b = kam.pixelHeight / (2 * kam.orthographicSize);   // birim başına ekran pikseli
            transform.position = new Vector3(Mathf.Round(konum.x * b) / b, Mathf.Round(konum.y * b) / b, -10);
        }
    }
}
