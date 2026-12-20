using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>Pencere kadrajı (1920x1080, 100 px = 1 birim) her ekran oranında tamamen görünsün diye ortografik boyutu ayarlar.</summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class HospitalCameraFit : MonoBehaviour
    {
        public Vector2 imageSize = new Vector2(19.2f, 10.8f);
        Camera cam;

        void LateUpdate()
        {
            if (!cam) cam = GetComponent<Camera>();
            float aspect = Mathf.Max(0.1f, cam.aspect);
            cam.orthographicSize = Mathf.Max(imageSize.y * 0.5f, imageSize.x * 0.5f / aspect);
        }
    }
}
