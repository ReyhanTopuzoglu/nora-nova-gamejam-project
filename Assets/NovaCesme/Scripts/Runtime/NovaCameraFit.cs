using UnityEngine;

namespace NovaCesme
{
    /// <summary>
    /// Görselin tamamı her ekran oranında kadrajda kalsın diye ortografik boyutu ayarlar.
    /// 16:9'da görselin iki yanı, görselin aynalanmış ve yumuşatılmış devamıyla (SideFill) dolar.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class NovaCameraFit : MonoBehaviour
    {
        [Tooltip("Görselin dünya birimindeki boyutu (1536x1404 piksel, 100 piksel = 1 birim).")]
        public Vector2 imageSize = new Vector2(15.36f, 14.04f);
        Camera cam;

        void LateUpdate()
        {
            if (!cam) cam = GetComponent<Camera>();
            float aspect = Mathf.Max(0.1f, cam.aspect);
            cam.orthographicSize = Mathf.Max(imageSize.y * 0.5f, imageSize.x * 0.5f / aspect);
        }
    }
}
