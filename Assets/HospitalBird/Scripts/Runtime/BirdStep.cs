using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>
    /// Kuşun bağımsız, tekrar kullanılabilir bir davranış durumu (uçuş, konma, kanat kapama, gagalama, bekleme).
    /// Evaluate deterministiktir: t durumun başından beri geçen saniye; from bir önceki durumun bitiş pozu.
    /// Böylece kayıt, test ve sahne bağlantıları aynı kodla çalışır; durumlar sırası değiştirilebilir.
    /// </summary>
    public abstract class BirdStep : MonoBehaviour
    {
        [Min(0.05f)] public float duration = 1f;
        public abstract BirdPose Evaluate(float t, BirdPose from);
        /// <summary>Durumun "konmuş" sayılıp sayılmadığı (ayaklar pervazda olmalı mı).</summary>
        public virtual bool Grounded(float t) => false;
    }
}
