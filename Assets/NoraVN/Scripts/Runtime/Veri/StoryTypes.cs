using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Sahnedeki konum. "Varsayılan", karakterin kendi tanımındaki konumu kullanır.</summary>
    public enum StageSlot { [InspectorName("Varsayılan")] Varsayilan, Sol, Orta, [InspectorName("Sağ")] Sag }

    [Serializable] public class CharacterPose
    {
        public string id; public Sprite sprite;
        [Tooltip("Diğer pozlara göre boy oranı. 0 bırakılırsa 1 sayılır.")] public float scale = 1f;
    }
    [Serializable] public class CharacterExpression { public string id; public Sprite portrait; }

    /// <summary>Bir karakteri sahneye getirir, yerini/pozunu değiştirir ya da sahneden çıkarır.</summary>
    [Serializable] public class StageChange
    {
        public CharacterDefinition character;
        [Tooltip("İşaretliyse karakter sahneden çıkar.")] public bool hide;
        public StageSlot slot;
        [Tooltip("Karakter tanımındaki poz adı. Boş: ilk poz.")] public string pose;
        [Tooltip("Konuma eklenen kayma (1920x1080 pikselinde).")] public Vector2 offset;
        [Tooltip("Boy çarpanı. 0 bırakılırsa 1 sayılır.")] public float scale = 1f;
        [Tooltip("Görseli yatay çevirir.")] public bool flip;
    }

    [Serializable] public class StatChange { public StatDefinition stat; public int amount; }

    [Serializable] public class StoryLine
    {
        [TextArea(2, 5)] public string text;
        [Tooltip("Boş bırakılırsa anlatıcı metnidir.")] public CharacterDefinition speaker;
        [Tooltip("Karakter tanımındaki ifade adı (Normal, Mutlu, Saskin...).")] public string expression;
        [Tooltip("Bu satırda sahnede değişen karakterler.")] public List<StageChange> stage = new List<StageChange>();
        [Tooltip("Yalnızca bu satırdan itibaren arka plan değişecekse doldur.")] public BackgroundDefinition background;
        [Tooltip("Ortada gösterilecek nesne görseli (mektup gibi). Yalnızca bu satırda görünür.")] public Sprite card;
        [Tooltip("Doluysa önce bu görsel görünür, pırıltılar arasında 'card' görseline dönüşür (pelerin giyme).")] public Sprite cardFrom;
        [Tooltip("Dönüşüm sırasında uçuşan pırıltının görseli.")] public Sprite cardSparkle;
        public AudioClip sound;
        [Tooltip("Satırın seslendirmesi. Satır görününce başlar, satır geçilince susar.")] public AudioClip voice;
        [Tooltip("Bu satırdan önce kutu kapanır ve bu kadar saniye sessizlik olur.")] public float pause;
    }

    /// <summary>Büyüteç modunda tıklanabilen nesne.</summary>
    [Serializable] public class InspectSpot
    {
        public string name;
        [Tooltip("Görseldeki yeri, 1920x1080'e göre: sol, üst, genişlik, yükseklik.")] public Rect area;
        [TextArea(2, 5)] public string text;
        [Tooltip("İmleç yaklaştıkça yükselen, uzaklaştıkça kısılan ses. Boş olabilir.")] public AudioClip sound;
        [Tooltip("Ses döngüye girmez, yaklaşınca yalnızca bir kez duyulur (kötü anılar).")] public bool once;
        [Tooltip("Nesne güncel görselde yok: oyunda gösterilmez, metni ve sesi burada saklanır.")] public bool hidden;
    }

    [Serializable] public class StoryChoice
    {
        public string text;
        [Tooltip("Önemli kararsa kayda yazılacak ad. Boş: kaydedilmez.")] public string decisionKey;
        public List<StatChange> stats = new List<StatChange>();
        [Tooltip("Boş: düğümün kendi 'next' alanı kullanılır. (Şimdilik tek rota.)")] public StoryNode next;
    }
}
