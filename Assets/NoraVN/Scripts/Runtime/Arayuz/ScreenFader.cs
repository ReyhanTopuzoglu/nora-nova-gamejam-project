using System.Collections;
using UnityEngine;

namespace NoraVN
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] float seconds = .6f; CanvasGroup g; CanvasGroup G => g ? g : g = GetComponent<CanvasGroup>();
        public void Set(float a) { G.alpha = a; G.blocksRaycasts = a > .01f; }
        public IEnumerator To(float a) { while (!Mathf.Approximately(G.alpha, a)) { Set(Mathf.MoveTowards(G.alpha, a, Time.unscaledDeltaTime / seconds)); yield return null; } }
    }
}
