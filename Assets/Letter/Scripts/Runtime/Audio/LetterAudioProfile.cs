using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nora.Letter.Audio
{
    public enum LetterSoundGroup { Seal = 0, Paper = 1, Pen = 2, Pixel = 3 }

    /// <summary>
    /// Mektup sahnesinin bütün ses ayarları tek dosyada: gruplar, sesler, seviye, perde, bekleme ve ses sınırı.
    /// Ses değiştirmek için yalnızca bu asset'i düzenlemek yeterli; koda dokunmak gerekmez.
    /// </summary>
    [CreateAssetMenu(menuName = "Nora/Letter/Audio Profile", fileName = "LetterAudioProfile")]
    public class LetterAudioProfile : ScriptableObject
    {
        [Serializable]
        public class GroupSettings
        {
            public LetterSoundGroup group;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Bu gruptan aynı anda çalabilecek en fazla ses. Aşılınca en eski ses yumuşakça kısılır.")]
            [Min(1)] public int maxVoices = 3;
            [Tooltip("Daha yüksek öncelikli grup çalarken bu grubun düşeceği seviye (1 = bastırma yok).")]
            [Range(0f, 1f)] public float duckLevel = 1f;
            [Tooltip("Bu grubu bastıran gruplar.")]
            public List<LetterSoundGroup> duckedBy = new List<LetterSoundGroup>();
        }

        [Serializable]
        public class Sound
        {
            [Tooltip("Kodda ve cue'larda kullanılan ad, ör. Seal_Snap.")]
            public string id;
            public LetterSoundGroup group;
            [Tooltip("Birden fazla dosya varsa her seferinde biri seçilir (arka arkaya aynısı gelmez).")]
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1.5f)] public float volume = 1f;
            [Range(0f, 0.5f)] public float volumeJitter = 0.1f;
            public Vector2 pitch = new Vector2(1f, 1f);
            [Range(-1f, 1f)] public float panSpread = 0f;
            [Tooltip("Aynı sesin tekrar çalabilmesi için en az bekleme (saniye).")]
            public float cooldown = 0.05f;
            [Tooltip("Yeni çalınınca aynı gruptaki eski seslerin ineceği seviye (1 = etkisiz). Üst üste binen kâğıt sesleri için.")]
            [Range(0f, 1f)] public float softenOthersTo = 1f;
        }

        [Range(0f, 1f)] public float masterVolume = 1f;
        public List<GroupSettings> groups = new List<GroupSettings>();
        public List<Sound> sounds = new List<Sound>();

        public Sound Find(string id)
        {
            for (int i = 0; i < sounds.Count; i++) if (sounds[i] != null && sounds[i].id == id) return sounds[i];
            return null;
        }

        public GroupSettings Group(LetterSoundGroup g)
        {
            for (int i = 0; i < groups.Count; i++) if (groups[i] != null && groups[i].group == g) return groups[i];
            return null;
        }
    }
}
