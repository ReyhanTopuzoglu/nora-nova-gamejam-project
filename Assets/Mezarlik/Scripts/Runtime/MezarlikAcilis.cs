using System.Collections;
using Nora.TerkEv;
using UnityEngine;

namespace Nora.Mezarlik
{
    /// <summary>Sahne karanlıktan yavaşça açılır; hastane sahnesinin kararmasına bağlanabilsin diye siyahla başlar.</summary>
    public class MezarlikAcilis : MonoBehaviour
    {
        public OyuncuEtkilesimi oyuncu; public float bekleme = 0.6f, sure = 2.6f;
        IEnumerator Start()
        {
            oyuncu.KontroluKapat(); oyuncu.arayuz.Perde(1f); yield return new WaitForSeconds(bekleme);
            for (float t = 0f; t < sure; t += Time.deltaTime) { oyuncu.arayuz.Perde(1f - Mathf.SmoothStep(0f, 1f, t / sure)); if (t > sure * 0.6f) oyuncu.KontroluAc(); yield return null; }
            oyuncu.arayuz.Perde(0f); oyuncu.KontroluAc();
        }
    }
}
