using UnityEngine;

namespace NarAgaci
{
    /// <summary>
    /// Uzaktan, seyrek kuş cıvıltıları. Kısa ses öbeklerinden rastgele birini, rastgele aralıklarla ve
    /// sağ-sol konumlarda çalar; aynı öbek art arda gelmez. Diğer seslere ve animasyonlara dokunmaz.
    /// </summary>
    [DisallowMultipleComponent]
    public class NarBirdAudio : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip[] clips;

        [Header("Ses")]
        [Tooltip("Kuş seslerinin seviyesi.")]
        [Range(0f, 1f)] public float volume = 0.22f;
        [Tooltip("Her cıvıltıda seviyenin rastgele ne kadar düşebileceği.")]
        [Range(0f, 0.8f)] public float volumeVariation = 0.4f;
        [Tooltip("Ses perdesinin rastgele değişimi (0.06 = ±%6).")]
        [Range(0f, 0.2f)] public float pitchVariation = 0.06f;
        [Tooltip("Kuşların sağa-sola dağılımı.")]
        [Range(0f, 1f)] public float stereoSpread = 0.6f;

        [Header("Zamanlama")]
        public bool birdsEnabled = true;
        [Tooltip("Sahne başladıktan kaç saniye sonra ilk kuş ötsün.")]
        [Min(0f)] public float firstDelay = 4f;
        [Tooltip("İki cıvıltı arasındaki en kısa ve en uzun süre (sn).")]
        public Vector2 interval = new Vector2(9f, 20f);
        [Tooltip("Bir kuşun ardından kısa süre içinde ikinci bir kuşun cevap verme olasılığı.")]
        [Range(0f, 1f)] public float answerChance = 0.3f;

        /// <summary>Test için: çalınan öbek ve zamanı.</summary>
        public event System.Action<int, float> Played;

        float next;
        int last = -1;
        bool answering;

        void Start()
        {
            if (source) { source.playOnAwake = false; source.loop = false; }
            next = Time.time + firstDelay;
        }

        void Update()
        {
            if (!birdsEnabled || !source || clips == null || clips.Length == 0) { next = Mathf.Max(next, Time.time + 1f); return; }
            if (Time.time < next) return;
            int i = Random.Range(0, clips.Length);
            if (clips.Length > 1 && i == last) i = (i + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
            last = i;
            source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            source.panStereo = Random.Range(-stereoSpread, stereoSpread);
            source.PlayOneShot(clips[i], volume * (1f - Random.Range(0f, volumeVariation)));
            Played?.Invoke(i, Time.time);
            bool answer = !answering && Random.value < answerChance;
            answering = answer;
            next = Time.time + (answer ? Random.Range(0.9f, 1.8f) : Random.Range(interval.x, Mathf.Max(interval.x, interval.y)));
        }
    }
}
