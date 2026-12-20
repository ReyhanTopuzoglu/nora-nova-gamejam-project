using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nora.TerkEv
{
    /// <summary>Oyuncunun taşıdığı eşyaların adları. Şimdilik yalnızca anahtar için.</summary>
    public class Envanter : MonoBehaviour
    {
        readonly HashSet<string> esyalar = new HashSet<string>();
        public event Action<string> Eklendi;
        public bool Var(string kimlik) => !string.IsNullOrEmpty(kimlik) && esyalar.Contains(kimlik);
        public void Ekle(string kimlik) { if (esyalar.Add(kimlik)) Eklendi?.Invoke(kimlik); }
    }
}
