using UnityEngine;

namespace NarAgaci
{
    /// <summary>
    /// Düşen narın sesleri: daldan ayrılma hışırtısı, yere çarpma ve (sekerse) tek bir hafif ikinci temas.
    /// PomegranateDrop'a hiçbir şey yazmaz; yalnızca onun olaylarını dinler. Her ses bir düşüşte en fazla bir kez çalar,
    /// nar düşmeden önce ve durduktan sonra çalmaz. Nar sıfırlanınca (Narı sıfırla) yeniden hazır olur.
    /// </summary>
    [RequireComponent(typeof(PomegranateDrop))]
    [DisallowMultipleComponent]
    public class NarFruitAudio : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip detachClip, impactClip, bounceClip;

        [Header("Ses seviyeleri")]
        [Range(0f, 1f)] public float masterVolume = 0.9f;
        [Tooltip("Daldan ayrılırken yaprak ve dal hışırtısı.")]
        [Range(0f, 1f)] public float detachVolume = 0.35f;
        [Tooltip("Yere çarpma sesi.")]
        [Range(0f, 1f)] public float impactVolume = 0.75f;
        [Tooltip("Sekip ikinci kez yere değme sesi.")]
        [Range(0f, 1f)] public float bounceVolume = 0.3f;

        [Header("Davranış")]
        [Tooltip("İkinci temas sesinin çalması için gereken en düşük çarpma hızı (birim/sn).")]
        public float bounceMinSpeed = 0.8f;
        [Tooltip("Çarpma hızının sesi ne kadar etkileyeceği (bu hızda tam ses).")]
        public float fullImpactSpeed = 8f;
        [Tooltip("Narın yatay konumuna göre sesin sağa-sola kayması.")]
        [Range(0f, 1f)] public float stereoPan = 0.25f;

        /// <summary>Test ve hata ayıklama için: hangi ses ne zaman çaldı.</summary>
        public event System.Action<string, float> Played;

        PomegranateDrop drop;
        bool detachPlayed, impactPlayed, bouncePlayed;

        void Awake()
        {
            drop = GetComponent<PomegranateDrop>();
            if (source) { source.playOnAwake = false; source.loop = false; }
            drop.onDetached.AddListener(OnDetached);
        }

        void OnDestroy() { if (drop) drop.onDetached.RemoveListener(OnDetached); }

        void Update()
        {
            // "Narı sıfırla" sonrası tekrar oynatılabilsin.
            var st = drop.CurrentState;
            if ((st == PomegranateDrop.State.Hanging || st == PomegranateDrop.State.Wobbling) && (detachPlayed || impactPlayed))
            {
                detachPlayed = impactPlayed = bouncePlayed = false;
                if (source) source.Stop();
            }
        }

        void OnDetached()
        {
            if (detachPlayed) return;
            detachPlayed = true;
            Play(detachClip, detachVolume, "ayrılma");
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            // Yalnızca daldan koptuktan sonra ve nar durmadan önce.
            if (!detachPlayed || drop.CurrentState == PomegranateDrop.State.Resting) return;
            float speed = c.relativeVelocity.magnitude;
            if (!impactPlayed)
            {
                impactPlayed = true;
                Play(impactClip, impactVolume * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(speed / fullImpactSpeed)), "çarpma");
            }
            else if (!bouncePlayed && speed >= bounceMinSpeed)
            {
                bouncePlayed = true;
                Play(bounceClip, bounceVolume * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(speed / 3f)), "sekme");
            }
        }

        void Play(AudioClip clip, float vol, string name)
        {
            if (!source || !clip) return;
            source.panStereo = Mathf.Clamp(transform.position.x / 7.68f, -1f, 1f) * stereoPan;
            source.PlayOneShot(clip, vol * masterVolume);
            Played?.Invoke(name, Time.time);
        }
    }
}
