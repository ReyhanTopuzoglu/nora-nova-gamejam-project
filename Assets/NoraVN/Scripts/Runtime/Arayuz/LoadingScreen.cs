using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>
    /// Oyun sahnesini arka planda yükler. Çubuk gerçek yükleme ilerlemesini gösterir; gözle izlenebilsin diye
    /// en fazla "maxSpeed" hızıyla ilerler ve gerçek değerin önüne hiç geçmez.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] Image bar; [SerializeField] TMP_Text percent; [SerializeField, Tooltip("Saniyede en fazla ne kadar dolsun (1 = %100).")] float maxSpeed = .8f;
        public float Shown { get; private set; }
        public float Real { get; private set; }

        IEnumerator Start()
        {
            Draw(); yield return null;
            string scene = string.IsNullOrEmpty(GameManager.PendingScene) ? GameManager.Instance.Config.gameScene : GameManager.PendingScene;
            var op = SceneManager.LoadSceneAsync(scene); op.allowSceneActivation = false;
            while (Shown < 1)
            {
                Real = Mathf.Clamp01(op.progress / .9f);   // Unity, sahne etkinleşmeyi beklerken 0.9'da durur
                Shown = Mathf.MoveTowards(Shown, Real, maxSpeed * Mathf.Min(Time.unscaledDeltaTime, .05f)); Draw(); yield return null;
            }
            yield return new WaitForSecondsRealtime(.25f); op.allowSceneActivation = true;
        }
        void Draw() { bar.fillAmount = Shown; percent.text = "%" + Mathf.FloorToInt(Shown * 100 + .001f); }
    }
}
