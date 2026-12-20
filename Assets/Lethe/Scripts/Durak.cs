using UnityEngine;

namespace LetheGolu
{
    /// <summary>Nora'nın basabileceği bir nokta: kıyı, taş ya da geçit basamağı. Yalnız komşu duraklara gidilebilir.</summary>
    public class Durak : MonoBehaviour
    {
        public Durak[] komsular; public Tas tas;
        [Tooltip("İki kara durağı arasında yürünür, taşlara atlanır")] public bool kara;
        public Vector2 Nokta => transform.position;

        /// <summary>Basılan yöne en uygun komşu; uygun komşu yoksa null.</summary>
        public Durak Sec(Vector2 yon)
        {
            Durak iyi = null; float puan = .5f;
            foreach (var k in komsular) { float p = Vector2.Dot((k.Nokta - Nokta).normalized, yon); if (p > puan) { puan = p; iyi = k; } }
            return iyi;
        }
    }
}
