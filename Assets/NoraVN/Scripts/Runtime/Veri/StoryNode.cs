using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace NoraVN
{
    /// <summary>Tek bir hikâye olayı. Oynatma sırası: hazır sahne (varsa), anı videosu (varsa), diyaloglar, mini oyun, seçenekler, sonraki düğüm.</summary>
    [CreateAssetMenu(menuName = "Nora VN/Hikâye Düğümü", fileName = "Dugum")]
    public class StoryNode : ScriptableObject
    {
        [Tooltip("Kayıtta kullanılan ad. Benzersiz olmalı.")] public string id;
        public string title;
        [TextArea] public string authorNote;
        [Header("Sahne")]
        public BackgroundDefinition background;
        [Tooltip("Düğüm başında sahnede olacak karakterler. Listede olmayanlar sahneden çıkar.")] public List<StageChange> cast = new List<StageChange>();
        [Header("Ses")]
        [Tooltip("Boş ve 'keepMusic' kapalıysa müzik susar.")] public AudioClip music;
        [Tooltip("Müzik boşken önceki müzik devam etsin.")] public bool keepMusic = true;
        public AudioClip ambience; [Range(0, 1), Tooltip("Ortam sesinin bu düğümdeki düzeyi.")] public float ambienceVolume = 1;
        [Header("Hazır Unity sahnesi (isteğe bağlı)")]
        [Tooltip("Build Settings'teki sahne adı. Diyaloglardan önce oynatılır, sonra geri dönülür.")] public string cutsceneScene;
        [Tooltip("'Devam' düğmesi kaç saniye sonra çıksın.")] public float cutsceneMinSeconds = 3;
        [Tooltip("Hazır sahnenin içinde okunan ses (mektup). Ne zaman başlayacağını sahnenin köprüsü bilir.")] public AudioClip cutsceneVoice;
        [Tooltip("Bu düğümlerin satırları, sesleri ve mini oyun puanları hazır sahnenin içinde oynanır (3B ev). Sahnenin köprüsü okur.")] public List<StoryNode> playedInScene = new List<StoryNode>();
        [Header("Anı videosu (isteğe bağlı)")]
        [Tooltip("Hazır sahneden sonra, diyaloglardan önce oynar; bitince hikâye kendiliğinden devam eder.")] public VideoClip memoryVideo;
        [Header("Diyaloglar")]
        public List<StoryLine> lines = new List<StoryLine>();
        [Header("Büyüteçle incelenen nesneler (isteğe bağlı)")]
        public List<InspectSpot> inspectSpots = new List<InspectSpot>();
        [Header("Mini oyun (isteğe bağlı)")]
        public MinigameDefinition minigame;
        [Header("Seçenekler (isteğe bağlı)")]
        public string choicePrompt;
        public List<StoryChoice> choices = new List<StoryChoice>();
        [Header("Düğüm bitince")]
        public List<StatChange> rewards = new List<StatChange>();
        [Tooltip("Boş: bölüm burada biter.")] public StoryNode next;
    }
}
