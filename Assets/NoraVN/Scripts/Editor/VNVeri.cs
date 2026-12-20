using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Veri dosyalarını ilk kez oluşturur. Var olan bir dosyaya ASLA dokunmaz; yazdığın diyaloglar güvendedir.
    /// Bütün metinler yer tutucudur.
    /// </summary>
    public static class VNVeri
    {
        static readonly Color Altin = new Color(.93f, .79f, .56f), Lila = new Color(.82f, .74f, 1f), Pembe = new Color(1f, .78f, .84f), Mavi = new Color(.7f, .82f, 1f), Krem = new Color(.95f, .88f, .78f);
        static Sprite S(string yol) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(yol.StartsWith("Assets") ? yol : VNYol.Sanat + "/" + yol + ".png"); if (!s) throw new FileNotFoundException("Görsel yok: " + yol); return s; }
        static AudioClip Ses(string yol) { var s = AssetDatabase.LoadAssetAtPath<AudioClip>(yol); if (!s) throw new FileNotFoundException("Ses yok: " + yol); return s; }

        static T Al<T>(string yol, Action<T> doldur) where T : ScriptableObject
        {
            string p = $"{VNYol.Veri}/{yol}.asset"; var a = AssetDatabase.LoadAssetAtPath<T>(p); if (a) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(p)); AssetDatabase.Refresh(); a = ScriptableObject.CreateInstance<T>(); doldur(a); AssetDatabase.CreateAsset(a, p); return a;
        }
        static CharacterDefinition Kar(string id, string ad, Color renk, StageSlot yer, float boy, string[] pozlar, string[] ifadeler, string aciklama, bool gecici = false, string[] notlar = null, bool profil = true) => Al<CharacterDefinition>("Karakterler/" + id, c =>
        {
            c.id = id; c.displayName = ad; c.nameColor = renk; c.defaultSlot = yer; c.stageHeight = boy; c.placeholder = gecici; c.description = aciklama; c.showInProfile = profil; if (notlar != null) c.traits.AddRange(notlar);
            foreach (var p in pozlar) c.poses.Add(new CharacterPose { id = p, sprite = S(gecici ? $"Placeholder/PH_CH_{id}" : $"Characters/CH_{id}_{p}") });
            foreach (var e in ifadeler) c.expressions.Add(new CharacterExpression { id = e, portrait = S($"Portraits/PR_{id}_{e}") });
        });
        static BackgroundDefinition Arka(string id, string ad, string not = "", bool gecici = false) => Al<BackgroundDefinition>("ArkaPlanlar/" + id, b => { b.id = id; b.title = ad; b.note = not; b.placeholder = gecici; b.sprite = S(gecici ? "Placeholder/PH_BG_" + id : "Backgrounds/BG_" + id); });

        static StoryLine Satir(CharacterDefinition k, string ifade, string metin, Sprite kart = null) => new StoryLine { speaker = k, expression = ifade, text = "[Yer tutucu] " + metin, card = kart };
        static StageChange Sahne(CharacterDefinition k, StageSlot yer = StageSlot.Varsayilan, string poz = "", float kay = 0, bool cevir = false) => new StageChange { character = k, slot = yer, pose = poz, offset = new Vector2(kay, 0), flip = cevir };

        /// <summary>Yol ayrımındaki "Hangi yöne gideceksin?" seçimi. Yalnızca saat doğru.</summary>
        public static void YonSecenekleri(DirectionSettings a)
        {
            const string yanlis = "Bu doğru yolu göstermiyor. Yeniden seç."; a.background = UI.Sp("Backgrounds/BG_YolAyrimi"); a.options.Clear();
            a.options.Add(new DirectionOption { title = "Anahtar", image = UI.Sp("Cards/SECIM_Anahtar"), wrongText = yanlis }); a.options.Add(new DirectionOption { title = "Saat", image = UI.Sp("Cards/SECIM_Saat"), correct = true }); a.options.Add(new DirectionOption { title = "Kurdele", image = UI.Sp("Cards/SECIM_Kurdele"), wrongText = yanlis });
        }
        public static GameConfig Kur()
        {
            // --- karakterler
            const string Bekle = "[Yer tutucu] Karakter tanıtımı buraya gelecek.";
            string[] boy = { "On", "Yan", "Pelerin_On", "Pelerin_Yan" };
            var nora = Kar("Nora", "Nora", Pembe, StageSlot.Sol, 900, boy, new[] { "Normal", "Mutlu", "Uzgun", "Saskin", "Kizgin", "Endiseli" }, Bekle);
            var nova = Kar("Nova", "Nova", Mavi, StageSlot.Sag, 900, new[] { "On", "Yan" }, new[] { "Normal", "Yan", "Mutlu", "Saskin", "Dusunceli", "Kizgin" }, Bekle);
            var anne = Kar("Anne", "Anne", Krem, StageSlot.Sag, 1040, new[] { "On" }, new[] { "Normal" }, Bekle);
            var baba = Kar("Baba", "Baba", Krem, StageSlot.Sag, 1060, new[] { "On" }, new[] { "Normal" }, Bekle, false, new[] { "Sakin ve anlayışlı", "Sevecen", "Çocuklarına düşkün", "Güvenilir" });
            var tavsan = Kar("Tavsan", "Lumi", Lila, StageSlot.Sag, 700, new string[0], new[] { "Normal" }, Bekle);
            var kus = Kar("Kus", "Mektup Kuşu", Lila, StageSlot.Sag, 700, new string[0], new[] { "Normal" }, Bekle);
            var bekci = Kar("KopruBekcisi", "Köprü Cini", Mavi, StageSlot.Sag, 1080, new[] { "On" }, new[] { "Normal", "Mutlu", "Saskin", "Uzgun" }, Bekle);
            var sincap = Kar("Sincap", "Sincap", Altin, StageSlot.Sag, 460, new[] { "On" }, new string[0], Bekle + " Görseli bekleniyor.", true);

            var isimsiz = Kar("Isimsiz", "İsimsiz (yer tutucu)", Altin, StageSlot.Sag, 1090, new[] { "On", "Yan", "Arka" }, new[] { "Normal" }, Bekle + " Adı henüz belirlenmedi.");

            // --- arka planlar
            var kopru = Arka("Kopru", "Kırık Köprü", "Görselin içinde Nora sırtı dönük çizili. Karaktersiz sürüm gelince yalnızca 'sprite' alanını değiştir."); Arka("IkinciEvren", "İkinci Evren"); var agac = Arka("AniAgaci", "Dilek Ağacı", "Anı Ağacı, Dilek Ağacı olarak kullanılıyor. Kurdeleler anıları temsil eder.");
            var tavsanBg = Arka("Tavsan", "Yolcu Tavşan"); var cesme = Arka("Cesme", "Nova Çeşmesi"); Arka("Hastane", "Hastane Penceresi"); var hastane = Arka("HastaneOda", "Hastane odası"); var nar = Arka("NarAgaci", "Nar Ağacı"); var koy = Arka("Koy", "Nar ağaçlı köy"); var narAni = Arka("NarAnisi", "Nar yeme anısı", "Nora ile Nova'nın birlikte nar yediği anı. Buraya video gelecek.", true);
            var fanus = Arka("FanuslarUlkesi", "Fanusların Ülkesi"); var lethe = Arka("LetheNehri", "Lethe Gölü", "", true); var ani = Arka("NovaAnisi", "Nova'nın anısı", "", true); var kabul = Arka("Kabul", "Gerçeği kabul etme", "", true); Arka("Orman", "Sincabın ormanı", "", true); var dilek = Arka("DilekAgaci", "Dilek Ağacı"); var yangin = Arka("Yangin", "Ev yangını", "HouseFire sahnesinin karartılmış son karesi."); var ayrim = Arka("YolAyrimi", "Yol Ayrımı", "", true);
            if (kopru.paintedCharacters.Count == 0 && !kopru.sprite.name.EndsWith("Karaktersiz")) { kopru.paintedCharacters.Add(nora); EditorUtility.SetDirty(kopru); }

            var cati = Arka("CatiKati", "Çatı katı"); var koridor = Arka("EvKoridor", "Evin koridoru"); var oda = Arka("TabloOdasi", "Tablo odası");

            // --- özellikler
            // id kayıt anahtarıdır; eski kayıtlardaki puanlar kaybolmasın diye değişmedi
            StatDefinition Oz(int n, string dosya, string ad, Color r) => Al<StatDefinition>("Ozellikler/" + dosya, s => { s.id = "ozellik" + n; s.displayName = ad; s.description = "Yer tutucu: açıklaması sonra yazılacak."; s.color = r; s.maxValue = 20; });
            var cesaret = Oz(1, "Cesaret", "Cesaret", Pembe); var sefkat = Oz(2, "Sefkat", "Şefkat", Mavi); var hafiza = Oz(3, "Hafiza", "Hafıza", Altin);
            List<StatChange> P(StatDefinition s, int n) => new List<StatChange> { new StatChange { stat = s, amount = n } };

            // --- mini oyunlar (prefab bağlantısını sahne kurucu yapar)
            var puzzleAyar = Al<MemoryPuzzleSettings>("MiniOyunlar/Ayar_AniPuzzle", a => { a.placeholderImage = true; a.columns = 4; a.rows = 3; });
            var yolAyar = Al<RouteMapSettings>("MiniOyunlar/Ayar_SincapYolu", a =>
            {
                void D(string ad, float x, float y, string m, bool yanlis, params int[] c) => a.stops.Add(new RouteStop { name = ad, position = new Vector2(x, y), message = m, wrong = yanlis, exits = new List<int>(c) });
                D("Başlangıç", .08f, .5f, "[Yer tutucu] İlk ipucu. Işıklı bir yol seç.", false, 1, 2, 3); D("Yol A", .27f, .84f, "[Yer tutucu] Bu yol kapalı, geri dönüyorsun.", true); D("Yol B", .29f, .5f, "[Yer tutucu] İkinci ipucu.", false, 0, 4, 5); D("Yol C", .27f, .15f, "[Yer tutucu] Bu yol kapalı, geri dönüyorsun.", true);
                D("Yol D", .52f, .74f, "[Yer tutucu] Üçüncü ipucu.", false, 2, 6, 7); D("Yol E", .5f, .24f, "[Yer tutucu] Bu yol kapalı, geri dönüyorsun.", true); D("Yol F", .74f, .86f, "[Yer tutucu] Bu yol kapalı, geri dönüyorsun.", true); D("Sincabın evi", .88f, .5f, "", false);
                a.startStop = 0; a.goalStop = 7; a.goalMessage = "[Yer tutucu] Sincabın evine ulaştın.";
            });
            var saatAyar = Al<ClockCodeSettings>("MiniOyunlar/Ayar_YolAyrimi0859", a =>
            {
                a.background = UI.Sp("Backgrounds/BG_YolAyrimi"); a.wrongMessage = "Şifre yanlış. Saate bir daha bak."; a.rightMessage = "Şifre doğru, yol açıldı."; a.extraHint = "Saatin gösterdiği zamanı dört rakamla yaz.";
            });
            var koridorAyar = Al<SearchRoomSettings>("MiniOyunlar/Ayar_EvKoridoru", a =>
            {
                void N(string ad, HotspotKind t, float x, float y, float w, float h, string m) => a.hotspots.Add(new Hotspot { name = ad, kind = t, area = new Rect(x, y, w, h), message = m });
                const HotspotKind I = HotspotKind.Inceleme; a.background = S("Backgrounds/BG_EvKoridor"); a.keyIcon = S("Cards/CARD_Anahtar"); a.keyTakenPatch = S("Cards/CARD_EvKoridor_Anahtarsiz"); a.patchArea = new Rect(103, 365, 89, 163);
                a.startMessage = "[Yer tutucu] Koridora ilk bakış metni."; a.hintMessage = "Duvardaki askıya bir daha bak."; a.openMessage = "Kapı açıldı.";
                N("Soldaki kapı", HotspotKind.Kapi, 284, 130, 136, 940, "Kapı kilitli. Bir anahtar gerekiyor."); N("Anahtar", HotspotKind.Anahtar, 104, 372, 88, 136, "Anahtarı aldın.");
                N("Saat", I, 940, 28, 208, 220, "[Yer tutucu] Saat hakkında metin."); N("Şifonyer", I, 520, 690, 206, 290, "[Yer tutucu] Şifonyer hakkında metin."); N("Vazo", I, 520, 470, 160, 205, "[Yer tutucu] Vazo hakkında metin.");
                N("Arka kapı", I, 846, 458, 126, 276, "Bu kapı açılmıyor."); N("Merdiven", I, 1230, 400, 240, 440, "[Yer tutucu] Merdiven hakkında metin."); N("Sağdaki kapı", I, 1634, 180, 134, 690, "Bu kapı açılmıyor."); N("Çiçekli küp", I, 1084, 556, 120, 252, "[Yer tutucu] Küp hakkında metin."); N("Çerçeve", I, 1786, 236, 106, 286, "[Yer tutucu] Çerçeve hakkında metin.");
            });
            var yapbozAyar = Al<JigsawSettings>("MiniOyunlar/Ayar_TabloYapboz", a => { a.image = S("Cards/CARD_Tablo"); a.background = S("Backgrounds/BG_TabloOdasi"); a.solvedMessage = "[Yer tutucu] Tablo tamamlanınca görünecek metin."; });
            Al<SlidingPuzzleSettings>("MiniOyunlar/Ayar_Tablo", a => { a.image = S("Cards/CARD_Tablo"); a.background = S("Backgrounds/BG_TabloOdasi"); a.solvedMessage = "[Yer tutucu] Tablo tamamlanınca görünecek metin."; });
            MinigameDefinition Mini(string id, string ad, string nasil, ScriptableObject ayar, StatDefinition oz) => Al<MinigameDefinition>("MiniOyunlar/" + id, m => { m.id = id; m.title = ad; m.instructions = nasil; m.settings = ayar; if (oz) m.rewards = P(oz, 2); m.placeholder = true; });
            Mini("LetheAniPuzzle", "Lethe Gölü", "İki parçaya tıklayarak yerlerini değiştir, anıyı tamamla.", puzzleAyar, hafiza);
            var yol = Mini("SincabinEvi", "Sincabın Evi", "Bulunduğun yerden çıkan yollardan birini seç.", yolAyar, sefkat);
            var yonAyar = Al<DirectionSettings>("MiniOyunlar/Ayar_YonSecimi", YonSecenekleri); var yon = Mini("YonSecimi", "Hangi yöne gideceksin?", "", yonAyar, null);
            var saat = Mini("YolAyrimi0859", "Yol Ayrımı", "Saati incele, dört rakamlı şifreyi gir.", saatAyar, cesaret);

            const string KopruNotu = "Köprü görselinde Nora çizili, bu yüzden karakter katmanına Nora eklenmez. Karaktersiz köprü gelirse Nora eklenebilir.";
            var koridorOyun = Mini("EvKoridoru", "Evin Koridoru", "Çevreyi incele, anahtarı bul ve kapıyı aç.", koridorAyar, null);
            var tabloOyun = Mini("TabloBulmacasi", "Tablo", "Parçaları sürükleyip çerçevedeki yerine bırak.", yapbozAyar, hafiza);

            // --- hikâye düğümleri (olay sırası Büşra'nın listesi; metinler yer tutucu)
            var dugumler = new List<StoryNode>(); bool yeni = false;
            StoryNode D2(string id, string ad, BackgroundDefinition bg, Action<StoryNode> doldur) { var n = Al<StoryNode>("Hikaye/" + id, x => { x.id = id; x.title = ad; x.background = bg; doldur(x); yeni = true; }); dugumler.Add(n); return n; }
            void Ekle(StoryNode n, params StoryLine[] l) => n.lines.AddRange(l);
            StoryLine A(int olay, string m) => Satir(null, "", $"Olay {olay}: {m}");
            StoryChoice Sec(string t, string key, StatDefinition s) => new StoryChoice { text = t, decisionKey = key, stats = P(s, 1) };

            D2("0a_Koy", "Nar ağaçlı köy", koy, n => { n.authorNote = "Hikâye burada başlar."; Ekle(n, Satir(null, "", "Hikâyenin açılış metni buraya gelecek."), Satir(null, "", "Nar ağacına yaklaşma anlatımı.")); });
            D2("0b_NarAgaci", "Nar ağacı", nar, n => { n.cutsceneScene = "NarAgaci"; n.cutsceneMinSeconds = 10; n.authorNote = "Hazır sahne: rüzgârda nar sallanır ve düşer."; Ekle(n, Satir(null, "", "Narın düşmesinden sonraki anlatım.")); });
            D2("0c_NarAnisi", "Nar ağacındaki anı", narAni, n => { n.authorNote = "Nora ile Nova'nın birlikte nar yediği anı. Video gelince burada oynayacak."; Ekle(n, Satir(null, "", "Nora ve Nova'nın birlikte nar yediği anı. Buraya video gelecek.")); });
            D2("00a_EvKoridor", "Evin içi", koridor, n => { n.authorNote = "Girişin ev bölümü. Nar ağacı anısından sonra gelir."; Ekle(n, Satir(null, "", "Eve giriş anlatımı buraya gelecek."), Satir(null, "", "Koridor anlatımı buraya gelecek.")); n.minigame = koridorOyun; });
            D2("00b_TabloOdasi", "Tablo odası", oda, n => { Ekle(n, Satir(null, "", "Odaya giriş anlatımı buraya gelecek."), Satir(null, "", "Duvardaki tabloyu fark etme anlatımı.")); n.minigame = tabloOyun; });
            D2("00c_CatiKati", "Çatı katı", cati, n => { n.authorNote = "Yerdeki saat görülür ve alınır, ardından düşüş sahnesi gelir."; Ekle(n, Satir(null, "", "Çatı katına çıkış anlatımı buraya gelecek."), Satir(null, "", "Yerdeki saati fark etme anlatımı.", S("Cards/CARD_CatiKatiSaat")), Satir(null, "", "Saati almak için uzanma anlatımı.")); });
            D2("00d_Dusus", "Düşüş", cati, n => { n.cutsceneScene = "VN_Dusus"; n.cutsceneMinSeconds = 0; n.authorNote = "Hazır sahne: saat alınır, tahta kırılır, düşülür. Süresi bitince kendiliğinden köprüye geçer."; });
            D2("01_IkinciEvreneGecis", "İkinci evrene geçiş", kopru, n => { n.authorNote = "Köprü görselindeki çizili Nora kullanılıyor, karakter katmanı boş."; Ekle(n, A(1, "ikinci evrene geçiş anlatımı buraya gelecek."), A(1, "ikinci anlatıcı metni.")); });
            D2("02_KirikKopru", "Kırık köprü", kopru, n => { n.authorNote = KopruNotu; n.cast.Add(Sahne(nova, StageSlot.Sol)); Ekle(n, A(2, "kırık köprüye varış."), Satir(nora, "Saskin", "Nora'nın repliği."), Satir(nova, "Normal", "Nova'nın repliği.")); n.choicePrompt = "[Yer tutucu] Seçim sorusu"; n.choices.Add(Sec("[Yer tutucu] 1. seçenek", "kopru_karari", cesaret)); n.choices.Add(Sec("[Yer tutucu] 2. seçenek", "kopru_karari", sefkat)); });
            D2("03_KopruBekcisi", "Köprü cini", kopru, n => { n.authorNote = KopruNotu; n.cast.Add(Sahne(nova, StageSlot.Sol)); Ekle(n, A(3, "köprü cini belirir.")); var l = Satir(bekci, "Normal", "Köprü cininin repliği."); l.stage.Add(Sahne(bekci)); Ekle(n, l, Satir(nora, "Endiseli", "Nora'nın repliği."), Satir(nova, "Dusunceli", "Nova'nın repliği.")); });
            D2("04_FanuslaraGitmeIstegi", "Köprü cininin isteği", kopru, n => { n.authorNote = KopruNotu; n.cast.Add(Sahne(nova, StageSlot.Sol)); n.cast.Add(Sahne(bekci)); Ekle(n, Satir(bekci, "Normal", "Fanusların ülkesine gitmelerini ister."), Satir(nora, "Normal", "Nora'nın repliği.")); });
            D2("04b_IkinciEvrenTanitim", "İkinci evren", kopru, n => { n.cutsceneScene = "IkinciEvrenTanitim"; n.cutsceneMinSeconds = 0; n.authorNote = "Köprü ciniyle konuşma bitince ikinci evren tanıtımı oynar, sonra Dilek Ağacı'na geçilir."; });
            D2("05_DilekAgaci", "Dilek ağacı", dilek, n => { n.authorNote = "Kurdeleler anıları temsil eder. Kurdele kameraya gelince anı videosu oynar: anne ile babanın tanışması."; n.cutsceneScene = "DilekAgaci"; n.cutsceneMinSeconds = 11.6f; n.memoryVideo = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(VNYol.Kok + "/Video/ANI_DilekAgaci.mp4"); n.cast.Add(Sahne(nora)); n.cast.Add(Sahne(nova)); Ekle(n, A(5, "dilek ağacını görürler."), Satir(nova, "Mutlu", "Nova'nın repliği."), Satir(nora, "Mutlu", "Nora'nın repliği.")); });
            D2("06_YolcuHayvan", "Yolcu hayvan", tavsanBg, n => { n.authorNote = "Ardından labirent açılır: Nora, Lumi'yi kucağında evine götürür."; Ekle(n, A(6, "yolcu hayvanla karşılaşma."), Satir(tavsan, "Normal", "Tavşanın repliği."), Satir(nora, "Uzgun", "Nora'nın repliği."), A(6, "tavşanın evini arama başlar.")); });
            D2("06a_TavsaninEvi", "Tavşanın evi", tavsanBg, TavsaninEvi); void TavsaninEvi(StoryNode n)
            {
                n.cutsceneScene = "LumiLabirent"; n.cutsceneMinSeconds = 0; n.rewards = P(sefkat, 2); n.authorNote = "Önce labirent oynanır (Assets/Labirent). Eve varınca Lumi çeşmenin yolunu tarif eder, sonra çeşmeye geçilir.";
                void L(string m) => n.lines.Add(new StoryLine { speaker = tavsan, expression = "Normal", text = m });
                L("Evimi buldunuz... Teşekkür ederim."); L("Susadıysanız yakında bir çeşme var. Kemerli yıkıntılara doğru yürüyün, su sesini izleyin."); L("Mor çiçekli, taş bir çeşme. Baloncukları görünce gelmişsiniz demektir.");
            }
            LabirentiBagla(dugumler.Find(n => n.id == "06_YolcuHayvan"), dugumler.Find(n => n.id == "06a_TavsaninEvi"));
            D2("08_Cesme", "Çeşme", cesme, n => { n.cutsceneScene = "NovaCesmesi"; n.cutsceneMinSeconds = 4; n.ambience = Ses("Assets/NovaCesme/Audio/Nova_Water_Stream_Loop.wav"); n.cast.Add(Sahne(nora)); n.cast.Add(Sahne(nova)); Ekle(n, A(8, "çeşmeyi bulur ve su içerler."), Satir(nova, "Saskin", "Nova'nın repliği."), Satir(nora, "Normal", "Nora'nın repliği.")); });
            D2("07a_KusGelir", "Kuş", cesme, n => { n.cutsceneScene = "VN_KusMektup"; n.cutsceneMinSeconds = 0; n.authorNote = "Çeşmeden sonra kuş gelir, sesi duyulur. Ardından mektup sahnesi açılır."; });
            D2("07_IlkMektup", "İlk mektup", cesme, n => { n.cutsceneScene = "LetterIntroduction"; n.cutsceneMinSeconds = 0; n.authorNote = "Mektup sahnesi: oyuncu mühre tıklar, mektup açılır."; n.cast.Add(Sahne(nora)); n.cast.Add(Sahne(nova)); Ekle(n, Satir(nora, "Saskin", "Nora'nın repliği.")); });
            D2("09a_YolAyrimi", "Yol ayrımı", ayrim, n => { n.authorNote = "Fanusların ülkesine varmadan önceki yol ayrımı. Yön seçimi burada; yalnızca saat doğru."; n.cast.Add(Sahne(nora)); n.cast.Add(Sahne(nova)); Ekle(n, A(9, "Fanusların ülkesine giderken yol ayrımına gelirler."), Satir(nora, "Normal", "Nora'nın repliği.")); n.minigame = yon; });
            D2("09b_SaatiHatirlama", "Yol ayrımı", ayrim, n => { n.cast.Add(Sahne(nora)); n.cast.Add(Sahne(nova)); Ekle(n, new StoryLine { speaker = nora, expression = "Saskin", text = "Aklıma aldığım saat geldi ve cebime baktım." }); });
            D2("09c_CepSaati", "Cep saati", ayrim, n => { n.cutsceneScene = "PocketWatchPrototype"; n.cutsceneMinSeconds = 0; n.authorNote = "Cep saati sahnesi, hemen ardından 08:59 mini oyunu."; n.minigame = saat; });
            D2("09_FanuslarinUlkesi", "Fanusların ülkesi", fanus, n => { n.authorNote = "Adı henüz belirlenmeyen karakterle burada karşılaşılır."; n.cast.Add(Sahne(nora, StageSlot.Sol, "Pelerin_On")); n.cast.Add(Sahne(nova)); Ekle(n, A(9, "Fanusların ülkesine ulaşırlar."), Satir(nora, "Normal", "Nora'nın repliği.")); var l = Satir(isimsiz, "Normal", "Bu kişinin repliği."); l.stage.Add(Sahne(nova, StageSlot.Orta)); l.stage.Add(Sahne(isimsiz, StageSlot.Sag, "Yan")); Ekle(n, l); });
            D2("10_LetheNehri", "Lethe Gölü", lethe, n => { n.cast.Add(Sahne(nora)); n.cast.Add(Sahne(nova)); Ekle(n, A(10, "Lethe Gölü ile karşılaşma."), Satir(nora, "Endiseli", "Nora'nın repliği.")); n.authorNote = "Buradaki anı bilerek boş: farklı bir şey olacak. Yapboz (LetheAniPuzzle) hazır, görseli gelince Minigame alanına yeniden bağlanır."; });
            D2("11_NovaninAnisi", "Nova'nın anısı", yangin, n => { n.cutsceneScene = "HouseFire"; n.cutsceneMinSeconds = 26; n.authorNote = "Nova'nın ölüm anısı: hazır ev yangını sahnesi oynar."; n.cast.Add(Sahne(nora)); Ekle(n, A(11, "Nova'nın ölümüne ilişkin anıyı bulurlar."), Satir(nora, "Uzgun", "Nora'nın repliği.")); });
            D2("12_MektubunKalani", "Mektubun kalanı", ani, n => { n.cast.Add(Sahne(nora)); Ekle(n, A(12, "kuş mektubun kalanını getirir."), Satir(null, "", "Mektubun kalan bölümü burada okunacak.", S("Cards/CARD_KusMektup"))); });
            D2("13_GercegiKabul", "Gerçeği kabul etme", kabul, n => { n.cast.Add(Sahne(nora)); Ekle(n, A(13, "Nora gerçeği kabul eder."), Satir(nora, "Uzgun", "Nora'nın repliği.")); n.choicePrompt = "[Yer tutucu] Seçim sorusu"; n.choices.Add(Sec("[Yer tutucu] 1. seçenek", "kabul_karari", hafiza)); n.choices.Add(Sec("[Yer tutucu] 2. seçenek", "kabul_karari", cesaret)); });
            D2("14_KopruyeDonus", "Köprüye dönüş", kopru, n => { n.authorNote = "Köprü görselindeki çizili Nora kullanılıyor."; Ekle(n, A(14, "köprüye döner."), Satir(nora, "Normal", "Nora'nın repliği."), A(14, "karşıya geçer.")); });
            D2("15_HastanedeUyanis", "Hastanede uyanış", hastane, n => { n.cutsceneScene = "HospitalWindowBird"; n.cutsceneMinSeconds = 4; n.ambience = Ses("Assets/HospitalBird/Audio/HB_Amb_Room.wav"); n.authorNote = "Önce kuşlu pencere sahnesi oynar, sonra hastane odasında anne konuşur. Nora yatakta, bu yüzden yalnızca portresi görünür."; Ekle(n, A(15, "Nora hastanede uyanır.")); var l = Satir(anne, "Normal", "Annenin söyleyecekleri buraya gelecek."); l.stage.Add(Sahne(anne, StageSlot.Sol)); Ekle(n, l, Satir(nora, "Normal", "Nora'nın repliği."), A(15, "bölümün son metni.")); });
            if (yeni) for (int i = 0; i + 1 < dugumler.Count; i++) if (!dugumler[i].next) { dugumler[i].next = dugumler[i + 1]; EditorUtility.SetDirty(dugumler[i]); }

            var bolum = Al<StoryChapter>("Bolum01", b => { b.id = "bolum01"; b.title = "Bölüm 1"; b.nodes = new List<StoryNode>(dugumler); });
            for (int i = 0; i < dugumler.Count; i++) if (!bolum.nodes.Contains(dugumler[i])) { bolum.nodes.Insert(Mathf.Min(i, bolum.nodes.Count), dugumler[i]); EditorUtility.SetDirty(bolum); }   // sonradan eklenen olay sırasına girer
            var config = Al<GameConfig>("GameConfig", c => { c.chapters.Add(bolum); c.stats.AddRange(new[] { cesaret, sefkat, hafiza }); c.characters.AddRange(new[] { nora, nova, anne, baba, tavsan, kus, bekci, sincap, isimsiz }); });
            AssetDatabase.SaveAssets(); return config;
        }
        /// <summary>Eski sincap haritasının yerine labirent: yalnızca bağlantıyı ve yer tutucu satırı değiştirir.</summary>
        static void LabirentiBagla(StoryNode once, StoryNode ev)
        {
            if (once.minigame && once.minigame.id == "SincabinEvi") { once.minigame = null; once.authorNote = "Ardından labirent açılır: Nora, Lumi'yi kucağında evine götürür."; }
            foreach (var l in once.lines) if (l.text == "[Yer tutucu] Olay 6: sincabın evini arama başlar.") l.text = "[Yer tutucu] Olay 6: tavşanın evini arama başlar.";
            if (once.next && once.next != ev) { if (!ev.next) ev.next = once.next; once.next = ev; } EditorUtility.SetDirty(once); EditorUtility.SetDirty(ev);
        }
        public static MinigameDefinition Mini(string id) => AssetDatabase.LoadAssetAtPath<MinigameDefinition>($"{VNYol.Veri}/MiniOyunlar/{id}.asset");
    }
}
