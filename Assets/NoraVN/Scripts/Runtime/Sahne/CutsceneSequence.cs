using UnityEngine;

namespace NoraVN
{
    /// <summary>Kendi süresi olan hazır sahne. CutscenePlayer bunu bulursa bitmesini bekler; Devam düğmesini yalnızca WaitForPlayer açıksa gösterir.</summary>
    public abstract class CutsceneSequence : MonoBehaviour
    {
        public bool Finished { get; protected set; }
        /// <summary>Bitince kendiliğinden kapanmaz, Devam düğmesini bekler (mektup okunsun diye).</summary>
        public virtual bool WaitForPlayer => false;
        /// <summary>Sahne şu anda oyuncunun bir hareketini bekliyor. Testler ActForPlayer ile o hareketi yapar.</summary>
        public virtual bool NeedsPlayer => false;
        public virtual void ActForPlayer() { }
        bool started;
        public void Begin() { if (started) return; started = true; OnBegin(); }
        protected abstract void OnBegin();
    }
}
