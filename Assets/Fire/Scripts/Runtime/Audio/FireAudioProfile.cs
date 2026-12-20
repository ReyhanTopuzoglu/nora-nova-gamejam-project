using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nora.Fire.Audio
{
    public enum FireSoundGroup { Ambience = 0, Pops = 1, Wood = 2, Glass = 3 }

    /// <summary>
    /// Yangın sahnesinin ses ayarları tek dosyada (LetterAudioProfile ile aynı düzen): gruplar, döngüler ve tek seferlik sesler.
    /// Ses değiştirmek için yalnızca bu asset'i düzenlemek yeterli; koda dokunmak gerekmez.
    /// </summary>
    [CreateAssetMenu(menuName = "Nora/Fire/Audio Profile", fileName = "FireAudioProfile")]
    public class FireAudioProfile : ScriptableObject
    {
        [Serializable]
        public class GroupSettings
        {
            public FireSoundGroup group;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Bu gruptan aynı anda çalabilecek en fazla tek seferlik ses. Sınır doluysa yeni ses çalınmaz.")]
            [Min(1)] public int maxVoices = 2;
            [Tooltip("Ahşap sesi çalarken bu grubun ineceği seviye (1 = bastırma yok).")]
            [Range(0f, 1f)] public float duckLevel = 1f;
        }

        [Serializable]
        public class Loop
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Yangın yeni başlarken ve en büyükken seviye çarpanı.")]
            public Vector2 byIntensity = new Vector2(0.2f, 1f);
        }

        [Serializable]
        public class Sound
        {
            public string id;
            public FireSoundGroup group;
            [Tooltip("Birden fazla dosya varsa her seferinde biri seçilir (arka arkaya aynısı gelmez).")]
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1.5f)] public float volume = 1f;
            [Range(0f, 0.5f)] public float volumeJitter = 0.1f;
            public Vector2 pitch = new Vector2(1f, 1f);
            [Range(0f, 1f)] public float panSpread = 0f;
        }

        [Range(0f, 1f)] public float masterVolume = 1f;
        public List<GroupSettings> groups = new List<GroupSettings>();
        public List<Loop> loops = new List<Loop>();
        public List<Sound> sounds = new List<Sound>();

        public Sound Find(string id) => sounds.Find(s => s != null && s.id == id);
        public GroupSettings Group(FireSoundGroup g) => groups.Find(x => x != null && x.group == g);
    }
}
