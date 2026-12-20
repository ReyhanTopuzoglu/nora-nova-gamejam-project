using UnityEngine;

namespace NarAgaci
{
    /// <summary>Resmin tamamı (ağacın tamamı) her ekran oranında kadrajda kalsın diye ortografik boyutu ayarlar.</summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class NarCameraFit : MonoBehaviour
    {
        [Tooltip("Resmin dünya birimindeki boyutu (1536x1024 piksel, 100 piksel = 1 birim).")]
        public Vector2 imageSize = new Vector2(15.36f, 10.24f);
        Camera cam;

        void LateUpdate()
        {
            if (!cam) cam = GetComponent<Camera>();
            float aspect = Mathf.Max(0.1f, cam.aspect);
            cam.orthographicSize = Mathf.Max(imageSize.y * 0.5f, imageSize.x * 0.5f / aspect);
        }
    }
}
