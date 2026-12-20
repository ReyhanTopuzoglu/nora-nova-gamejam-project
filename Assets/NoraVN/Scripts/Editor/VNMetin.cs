using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// "Hikâye anlatımı, diyaloglar ve evren tanıtımları" metnini (2026-12-19) düğümlere yerleştirir.
    /// Yalnızca içinde "[Yer tutucu]" kalan düğümlere ve metinde adı geçen dört düğüme yazar. Sonradan elle düzenlenen metni ezmemek için yeniden çalıştırılınca dokunmaz; "-zorla" hepsini baştan yazar.
    /// </summary>
    public static class VNMetin
    {
        const string YT = "[Yer tutucu]"; static bool zorla; static readonly List<string> yazilan = new List<string>();
        static T Yukle<T>(string yol) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(yol); if (!a) throw new Exception("Bulunamadı: " + yol); return a; }
        static T V<T>(string yol) where T : Object => Yukle<T>($"{VNYol.Veri}/{yol}.asset");
        static StoryNode Dugum(string id) => V<StoryNode>("Hikaye/" + id);
        static Sprite Kart(string ad) => Yukle<Sprite>($"{VNYol.Sanat}/{ad}.png");
        static AudioClip Ses(string ad) => Yukle<AudioClip>($"{VNYol.Kok}/Audio/Fanus/{ad}.wav");

        public static void RunCommandLine()
        {
            zorla = Environment.GetCommandLineArgs().Contains("-zorla"); if (zorla) throw new Exception("Metinler 2026-12-20 kararlarıyla değişti (VNKararlar). -zorla eski metinleri geri getirirdi, bu yüzden kapatıldı."); AssetDatabase.Refresh(); Yaz(); Mektup(); AssetDatabase.SaveAssets(); VNInceleme.SahneyeEkle();
            var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); VNDenetim.YerTutucular(); AssetDatabase.SaveAssets(); Debug.Log($"[NoraVN] Metinler yerleşti: {yazilan.Count} düğüm ({string.Join(", ", yazilan)}). Denetimde {h.Count} sorun"); EditorApplication.Exit(h.Count == 0 ? 0 : 1);
        }

        static CharacterDefinition nora, nova, anne, lumi, cin, tempus;
        static StoryLine A(string m, float sus = 0, Sprite kart = null) => new StoryLine { text = m, pause = sus, card = kart };
        static StoryLine K(CharacterDefinition k, string ifade, string m, float sus = 0, Sprite kart = null) => new StoryLine { speaker = k, expression = ifade, text = m, pause = sus, card = kart };
        static StoryLine Gelir(StoryLine l, params StageChange[] s) { l.stage.AddRange(s); return l; }
        static StageChange Sahnede(CharacterDefinition k, StageSlot yer = StageSlot.Varsayilan, string poz = "") => new StageChange { character = k, slot = yer, pose = poz };
        static StageChange Pelerinli => Sahnede(nora, StageSlot.Sol, "Pelerin_On");
        static InspectSpot N(string ad, float x, float y, float w, float h, string m, AudioClip ses = null) => new InspectSpot { name = ad, area = new Rect(x, y, w, h), text = m, sound = ses };

        /// <summary>Düğüm yazılabilir durumdaysa satırlarını değiştirir.</summary>
        static void Satirlar(StoryNode n, bool izinli, params StoryLine[] l)
        {
            if (!zorla && !izinli && !n.lines.Any(x => x.text.Contains(YT))) return; n.lines = l.ToList(); yazilan.Add(n.id); EditorUtility.SetDirty(n);
        }
        static void Kadro(StoryNode n, params StageChange[] s) { if (!yazilan.Contains(n.id)) return; n.cast = s.ToList(); }
        static void Incele(StoryNode n, params InspectSpot[] s) { if (n.inspectSpots.Count > 0 && !zorla) return; n.inspectSpots = s.ToList(); EditorUtility.SetDirty(n); }
        static StoryNode Yeni(string id, string ad, string arka, StoryNode once, StoryNode sonra, string not)
        {
            string p = $"{VNYol.Veri}/Hikaye/{id}.asset"; var n = AssetDatabase.LoadAssetAtPath<StoryNode>(p);
            if (!n) { n = ScriptableObject.CreateInstance<StoryNode>(); n.id = id; n.title = ad; n.authorNote = not; n.background = V<BackgroundDefinition>("ArkaPlanlar/" + arka); n.lines.Add(A(YT)); n.next = sonra; AssetDatabase.CreateAsset(n, p); once.next = n; EditorUtility.SetDirty(once); }
            var b = V<StoryChapter>("Bolum01"); if (!b.nodes.Contains(n)) { b.nodes.Insert(b.nodes.IndexOf(sonra), n); EditorUtility.SetDirty(b); } return n;
        }
        static void ArkaYeni(string id, string baslik)
        {
            string p = $"{VNYol.Veri}/ArkaPlanlar/{id}.asset"; if (AssetDatabase.LoadAssetAtPath<BackgroundDefinition>(p)) return;
            var b = ScriptableObject.CreateInstance<BackgroundDefinition>(); b.id = id; b.title = baslik; b.sprite = Kart("Backgrounds/BG_" + id); AssetDatabase.CreateAsset(b, p);
        }
        static void Baslik(StoryNode n, string ad) { n.title = ad; EditorUtility.SetDirty(n); }

        static void Yaz()
        {
            CharacterDefinition Kar(string id, string tanitim, string ad = null) { var k = V<CharacterDefinition>("Karakterler/" + id); if (zorla || k.description.Contains(YT)) k.description = tanitim; if (ad != null) k.displayName = ad; EditorUtility.SetDirty(k); return k; }
            nora = Kar("Nora", "Küçük bir köyde yaşayan meraklı bir kız. Karşılaştığı dünyayı oyuncuyla birlikte keşfediyor."); nova = Kar("Nova", "Nora'nın ikiz kardeşi."); anne = Kar("Anne", "Nora ile Nova'nın annesi."); Kar("Baba", "Nora ile Nova'nın babası.");
            lumi = Kar("Tavsan", "Evinin yolunu bulamayan, sevimli ama hüzünlü bir tavşan. Boynunda yıpranmış bir atkı var, elinde solmuş bir çiçek taşıyor."); Kar("Kus", "Nora'ya mektup getiren kuş. Mektubun nereden geldiği bilinmiyor.");
            cin = Kar("KopruBekcisi", "Kairos Köprüsü'nde yaşayan cin. Bu dünyaya ait olmayanları hemen fark ediyor."); tempus = Kar("Isimsiz", "Fanuslar Ülkesi'nin gizemli rehberi. Bu dünyanın kurallarını biliyor.", "Tempus");
            foreach (var (id, ad) in new[] { ("Kopru", "Kairos Köprüsü"), ("FanuslarUlkesi", "Fanuslar Ülkesi") }) { var b = V<BackgroundDefinition>("ArkaPlanlar/" + id); b.title = ad; EditorUtility.SetDirty(b); }

            // ---------- BÖLÜM 1: GERÇEK DÜNYA
            var n = Dugum("0a_Koy");
            Satirlar(n, false, A("Uzakta, nar ağaçlarının birbirine gölge ettiği küçük bir köy vardı. Burada günler çoğu zaman birbirine benzer, mevsimler usulca değişirdi."),
                A("Fakat bazı anlar vardır ki insan onları sıradan bir gün sanır. Yıllar sonra bile hatırlayacağı bir an olduğunu bilmeden yaşar."));
            Incele(n, N("Ev", 520, 180, 340, 520, "Sarmaşıkların sardığı eski bir taş ev. Nora ile Nova'nın evi."), N("Nar ağacı", 1130, 80, 660, 700, "Dalları narlarla dolu. Olgunlaşanların birkaçı çoktan çimlere düşmüş."));
            n = Dugum("0b_NarAgaci"); Satirlar(n, false, A("Olgun bir nar dalından koptu, otların arasına yuvarlandı. Onu görünce Nora'nın aklına eski bir gün geldi."));
            n = Dugum("0c_NarAnisi");
            Satirlar(n, false, A("Nova narı büyük bir heyecanla yiyordu. Taneler dört bir yana saçılmıştı."), A("Nora gülümseyerek kardeşinin yanağındaki nar suyunu sildi. Nova da ona avucundaki tanelerden uzattı."),
                A("Bazı anılar büyük olaylardan doğmaz. Birlikte yenilen bir meyve, paylaşılan bir gülümseme, dalından düşen bir nar..."), A("İnsan bazen en kıymetli anılarını yaşarken onların ne kadar değerli olduğunu bilmez."));
            // Nar yeme anısı: Reyhan'ın videosu (2026-12-20); ardından gelen anlatım videonun son karesi üzerinde okunur.
            var narVideo = Yukle<UnityEngine.Video.VideoClip>(VNYol.Kok + "/Video/ANI_NarYeme.mp4");
            if (n.memoryVideo != narVideo) { n.memoryVideo = narVideo; n.authorNote = "Nora ile Nova'nın birlikte nar yediği anı. Önce video oynar, sonra anlatım gelir."; EditorUtility.SetDirty(n); }
            var narArka = n.background; narArka.sprite = Kart("Backgrounds/BG_NarAnisi"); narArka.placeholder = false; narArka.note = "Anı videosunun son karesi."; narArka.paintedCharacters = new List<CharacterDefinition> { nora, nova }; EditorUtility.SetDirty(narArka);
            n = Dugum("00a_EvKoridor"); Satirlar(n, false, A("İçerisi sıcacıktı. Halıya güneş vuruyor, eski ahşap her adımda hafifçe gıcırdıyordu. Burası Nora ile Nova'nın eviydi."), K(nora, "Normal", "Sanırım anahtar bir yerlerde olmalı."));
            n = Dugum("00b_TabloOdasi"); Satirlar(n, false, A("Kapının ardında güneşli, sessiz bir oda vardı. Duvarda tek bir tablo asılıydı."), K(nora, "Saskin", "Bu tablo neden böyle dağılmış?"), K(nora, "Normal", "Belki parçaları birleştirirsem ne olduğunu anlayabilirim."));
            Incele(n, N("Tablo", 820, 270, 320, 380, "Resmin parçaları birbirine karışmış. Ne anlattığı seçilmiyor."), N("Pencere", 60, 130, 270, 630, "Işık camdan geçip yere kareler çizmiş."));
            // Saat 08:59'da durmuş (ibreler görselde: Tools/VNArt/saat0859.py). Nora saati alınca söyledikleri Reyhan'ın metni (2026-12-20).
            n = Dugum("00c_CatiKati"); bool eskiSaat = n.lines.Any(l => l.text.StartsWith("Üstelik akrebi"));
            Satirlar(n, eskiSaat, A("Merdivenin sonunda çatı katı vardı. Perde rüzgârla kıpırdıyor, tahtaların arasında bir şey parlıyordu."));
            Incele(n, N("Cep saati", 790, 800, 340, 280, "Kapağı açık, zinciri yere uzanmış. Akreple yelkovan hiç kıpırdamıyor."), N("Çatlak tahtalar", 1150, 880, 420, 180, "Tahtaların birkaçı çatlamış. Üzerine basmak pek güvenli görünmüyor."), N("Sandık", 1270, 530, 230, 210, "Kapağı kapalı, eski bir sandık."), N("Balkon kapısı", 840, 220, 230, 370, "Dışarıdan köyün çatıları ve uzaktaki tepeler görünüyor."));
            if (eskiSaat) n.inspectSpots.First(x => x.name == "Cep saati").text = "Kapağı açık, zinciri yere uzanmış. Akreple yelkovan hiç kıpırdamıyor.";
            ArkaYeni("CatiKatiSaatsiz", "Çatı katı"); var elde = Kart("Cards/CARD_SaatElde"); n = Yeni("00c1_SaatiAlma", "Çatı katı", "CatiKatiSaatsiz", n, Dugum("00d_Dusus"), "Nora saati yerden alır; saat 08:59'da durmuştur. Ardından düşüş gelir.");
            Satirlar(n, false, A("Nora eğilip saati yerden aldı.", 0, elde), K(nora, "Mutlu", "Ne kadar güzel bir saat! Kimin acaba?", 0, elde), K(nora, "Normal", "Burada mı düşürdü, yoksa bıraktı mı?", 0, elde), K(nora, "Saskin", "Peki durmuş mu? Saat 08.59.", 0, elde),
                A("Zamanı göstermesi gereken bir saat, sanki zamanın kendisini kaybetmişti.", 0, elde)); if (!n.lines[0].sound) n.lines[0].sound = Yukle<AudioClip>("Assets/Audio/SFX/PH_SFX_Tick.wav");
            Incele(n, N("Çatlak tahtalar", 1150, 880, 420, 180, "Tahtaların birkaçı çatlamış. Üzerine basmak pek güvenli görünmüyor."), N("Sandık", 1270, 530, 230, 210, "Kapağı kapalı, eski bir sandık."), N("Balkon kapısı", 840, 220, 230, 370, "Dışarıdan köyün çatıları ve uzaktaki tepeler görünüyor."));

            // ---------- BÖLÜM 2: İKİNCİ EVREN
            n = Dugum("01_IkinciEvreneGecis"); Baslik(n, "Yabancı bir dünya");
            Satirlar(n, false, K(nora, "Saskin", "Ben neredeyim?"), K(nora, "Endiseli", "Az önce evdeydim... Burası da ne?"), A("Tanıdığı hiçbir şey yoktu. Ne evi, ne köyü, ne de az önce elinde tuttuğu saat... Nora artık başka bir yerdeydi."),
                A("Bu dünyanın toprağı kitap sayfalarından oluşuyor. Çünkü burada hiçbir hikâye tamamen yok olmuyor. Bazıları okunmayı bekliyor, bazılarıysa çoktan unutulmuş satırların arasında saklanıyor."),
                A("Buradaki köpükler sıradan kabarcıklar değil. Bir zamanlar yaşanmış, fakat zamanla silikleşmiş anıları temsil ediyorlar. Bazıları ışığı hâlâ içinde saklıyor, bazılarıysa dokunulmayı bekliyor."));
            InspectSpot[] Kopru() => new[] { N("Köprü", 780, 260, 460, 420, "Taşların arası açılmış, kenarları boşluğa dökülmüş. Karşı taraf sisin içinde."), N("Yerdeki sayfalar", 1060, 840, 420, 200, "Kenarları kıvrılmış bir sayfa. Birkaç satırı okunuyor, gerisi silinmiş."), N("Köpük", 1590, 10, 180, 180, "İçinde belli belirsiz bir ışık dönüyor. Bakınca bir şey seçilecek gibi oluyor, sonra kayboluyor.") };
            Incele(n, Kopru());
            n = Dugum("02_KirikKopru"); Baslik(n, "Kairos Köprüsü");
            Satirlar(n, false, A("Nora ve Nova, Kairos Köprüsü'ne ulaştı. Büyük ve çok eski bir köprüydü. Bir yerden sonra taşlar bitiyor, yol boşlukta kalıyordu."), K(nora, "Endiseli", "Buradan karşıya geçemeyiz."), K(nova, "Dusunceli", "Köprünün yarısı yok ki..."),
                A("Bu köprüler yalnızca iki kıyıyı birbirine bağlamaz. Bazen geçmişten geleceğe geçmenin de tek yoludur. Ancak bazı geçişler, insan hazır olmadan tamamlanamaz."));
            Incele(n, Kopru()); Secenek(n, "Nora ne yapsın?", "Köprünün kenarına yaklaşsın.", "Nova'nın elini tutsun.");
            n = Dugum("03_KopruBekcisi");
            Satirlar(n, false, A("Köprünün başındaki sis kıpırdadı. İçinden, saçları duman gibi dalgalanan bir cin çıktı."), Gelir(K(cin, "Normal", "Buraya ait değilsiniz, değil mi?"), Sahnede(cin)), K(nora, "Endiseli", "Biz... Nerede olduğumuzu bile bilmiyoruz."),
                K(cin, "Uzgun", "Burada kaybolmuş gibi dolaşmanız iyi fikir değil. Geri dönmek istiyorsanız Fanuslar Ülkesi'ni bulmanız gerekiyor."), K(nora, "Saskin", "Fanuslar Ülkesi mi? Orası neresi?"), K(cin, "Normal", "Kaybolmuş anıların ve unutulmuş zamanların son durağı. Orada seni bekleyen bir şey var."));
            Incele(n, Kopru());
            n = Dugum("04_FanuslaraGitmeIstegi"); Baslik(n, "Cinin pelerini");
            Satirlar(n, false, K(cin, "Normal", "Bu pelerini giy. Burada yabancı olduğun hemen anlaşılmasın."), A("Cin elini havada çevirdi. Koyu renkli, altın kenarlı bir pelerin usulca Nora'nın omuzlarına kondu.", 0, Kart("Characters/CH_Nora_Pelerin_On")), K(cin, "Mutlu", "Püf! Böyle daha iyi. Dikkatli ol. Herkese güvenme."));
            Incele(n, Kopru());

            n = Dugum("04b_IkinciEvrenTanitim"); var evren = V<BackgroundDefinition>("ArkaPlanlar/IkinciEvren"); if (n.background != evren) { n.background = evren; n.authorNote += " Tanıtımdan sonra evrenin genel anlatımı gelir; erimiş mumlar, duman bulutları ve diğer semboller büyüteçle incelenir."; }
            Satirlar(n, n.lines.Count == 0, A("Bu dünya unutulmuş anıların, kaybolmuş zamanların ve yarım kalmış dileklerin biriktiği yerdi."),
                A("Bu dünyanın dağları taştan yapılmamış. Hepsi bir zamanlar yanmış mumların birikmesiyle oluşmuş. Her mum, yaşanmış bir zamanın izini taşıyor. Bazıları çoktan sönmüş, bazılarıysa eriyerek geriye yalnızca izlerini bırakmış."),
                A("Bu dünyadaki çiçekler bir zamanlar birinin dileğini, umudunu ya da sevgisini taşırdı. Zaman geçtikçe unutulan dileklerle birlikte renklerini kaybettiler. Ama solmuş olmaları, bir zamanlar hiç açmadıkları anlamına gelmiyor."));
            Incele(n, N("Erimiş mumlar", 1080, 225, 270, 190, "Erimiş mumlar, bu dünyada geçen zamanın izleri. Bir kez eriyen mum eski hâline dönemiyor. Tıpkı yaşanan anların yeniden yaşanamaması gibi."),
                N("Duman bulutları", 890, 0, 450, 180, "Yanan mumların dumanları gökyüzünde toplanıp bulutlara dönüşür. Bir zamanlar burada yaşananlar da böyledir. Olaylar sona erer, fakat geride bıraktıkları izler kaybolmaz."),
                N("Solmuş çiçek", 1650, 765, 160, 190, "Başını eğmiş, yaprakları kurumuş. Yine de sapından kopmamış."), N("Açık kitaplar", 380, 730, 480, 170, "Bazı satırlar hâlâ okunuyor. Bazılarının yerinde yalnızca mürekkep izi var."), N("Kopuk kemer", 1100, 380, 320, 190, "Köprünün kopan taşları yere düşmemiş, havada asılı kalmış."));

            var dilek = Dugum("05_DilekAgaci"); Baslik(dilek, "Dilek Ağacı"); n = Yeni("05a_DilekAgacinaVaris", "Dilek Ağacı", "DilekAgaci", Dugum("04b_IkinciEvrenTanitim"), dilek, "Ağacın tanıtımı. Nora kurdeleye dokununca hazır sahne ve anı videosu (05_DilekAgaci) başlar.");
            Satirlar(n, false, A("Nora ve Nova, dallarından kurdeleler sarkan büyük bir ağacın önünde durdu."), K(nova, "Mutlu", "Ne çok kurdele var!"),
                A("Bu ağacın dallarındaki her kurdele, bir zamanlar birinin kalbinden geçen bir dileği taşıyor. Bazıları gerçekleşmiş, bazıları yarım kalmış, bazılarıysa dileği dileyen kişi tarafından bile unutulmuş."),
                A("Yine de kurdeleler burada duruyor. Çünkü unutulan bir dilek bile bir zamanlar gerçekten istenmiştir."), A("Nora elini uzattı ve kurdelelerden birine dokundu."));
            Kadro(n, Pelerinli, Sahnede(nova)); Incele(n, N("Kurdele", 730, 330, 130, 270, "Kumaşı incecik. Üzerindeki işlemeler ışık vurdukça beliriyor."), N("Fenerler", 600, 600, 140, 260, "Yanlarında kimse yok ama ikisi de yanıyor."), N("Üst üste kitaplar", 700, 870, 230, 150, "Ağacın kökleri kitapların arasına sarılmış."));
            Satirlar(dilek, false, K(nora, "Saskin", "Bu... Annem ve babam."), K(nora, "Mutlu", "Bu anıyı hatırlıyorum."), A("Bazı dilekler gerçekleştiğinde bir anıya dönüşür. İnsan bazen sahip olduğu mutluluğun da bir zamanlar dilediği bir şey olduğunu unutur.", .8f)); Kadro(dilek, Pelerinli, Sahnede(nova));

            n = Dugum("06_YolcuHayvan"); Baslik(n, "Lumi");
            Satirlar(n, false, A("Yolun kenarında küçük bir tavşan oturuyordu. Boynunda yıpranmış bir atkı, elinde solmuş bir çiçek vardı."), K(nora, "Normal", "Merhaba. İyi misin?"), K(lumi, "Normal", "İyiyim demek isterdim..."), K(nora, "Endiseli", "Kayboldun mu?"),
                K(lumi, "Normal", "Evimden çok uzaklaştım. Bir türlü geri dönemiyorum."), K(nora, "Normal", "Evin nerede?"), K(lumi, "Normal", "Yolu artık bulamıyorum. Bana yardım eder misin?"), K(nora, "Mutlu", "Elbette. Birlikte bulabiliriz."));
            Incele(n, N("Atkı", 560, 640, 440, 400, "Yıpranmış, kirlenmiş, kenarları sökülmüş. Lumi yine de ona sıkıca sarınmış."), N("Solmuş çiçek", 1140, 550, 340, 340, "Lumi çiçeği iki eliyle, incitmekten korkar gibi tutuyor."));
            n = Dugum("06a_TavsaninEvi"); Baslik(n, "Lumi'nin eve dönüşü");
            Satirlar(n, n.lines.Any(l => l.text.StartsWith("Evimi buldunuz")), K(lumi, "Normal", "Yolumu bulmama yardım ettin. Sana teşekkür ederim."), K(nora, "Mutlu", "Önemli değil. Evine ulaşmana sevindim."), K(lumi, "Normal", "Ben de kayboldum. Ama çeşmenin yolunu biliyorum. İstersen sana gösterebilirim."),
                K(nora, "Saskin", "Çeşme mi? Çok susadım."), K(lumi, "Normal", "Kemerli yıkıntılara doğru yürü, su sesini izle. Baloncukları görünce gelmişsin demektir."));

            n = Dugum("08_Cesme");
            Satirlar(n, false, A("Yıkıntıların arasında eski, zarif bir çeşme duruyordu. Suyu hâlâ akıyor, çevresinde küçük kabarcıklar yükseliyordu."), K(nora, "Normal", "Çok susadım. Biraz su içsem iyi olacak."), A("Nora avuçlarını doldurup içti. Su durulunca yüzeyde bir yansıma belirdi. Başını kaldırdı ve taşa kazınmış yazıyı gördü."),
                K(nora, "Saskin", "Nova..."), K(nora, "Uzgun", "Bu isim neden burada?", 2)); Kadro(n, Pelerinli);
            Incele(n, N("Musluk", 890, 590, 140, 260, "Su ince ince akıyor. Ne zamandır aktığını kimse bilmiyor."), N("Taş oymalar", 790, 250, 330, 190, "Zaman kenarlarını aşındırmış. Sarmaşıklar kalanını tutuyor."));
            n = Dugum("07a_KusGelir"); Satirlar(n, n.lines.Count == 0, K(nora, "Saskin", "Bu da ne? Bana mı getirdin?")); Kadro(n, Pelerinli);
            n = Dugum("07_IlkMektup"); Satirlar(n, false, K(nora, "Endiseli", "Devamı neden silinmiş?"), A("Kuş kanatlarını açtı ve sisin içinde gözden kayboldu.")); Kadro(n, Pelerinli);

            n = Dugum("09a_YolAyrimi"); Satirlar(n, false, A("Yol burada ayrılıyordu. Taş tabelanın okları başka başka yönleri gösteriyor, hiçbirinin üzerinde bir yer adı yazmıyordu."), K(nora, "Endiseli", "Bu yolların hangisine gitmeliyim?")); Kadro(n, Pelerinli);
            Incele(n, N("Tabela", 730, 560, 560, 200, "Oklar iki ayrı yöne bakıyor. Üzerlerinde yalnızca birer yıldız var."), N("Pusula taşı", 880, 350, 190, 190, "Yuvarlak taşın ortasına bir yıldız kazınmış."));
            n = Dugum("09b_SaatiHatirlama"); if (n.lines.Count == 1 || zorla) { var eski = n.lines.First(l => l.text.StartsWith("Aklıma")); Satirlar(n, true, K(nora, "Saskin", "Bir dakika... Saat yine karşıma çıktı."), eski); Kadro(n, Pelerinli); }

            n = Dugum("09_FanuslarinUlkesi"); Baslik(n, "Fanuslar Ülkesi"); n.authorNote = "Tempus ile burada karşılaşılır. Büyüteç açıkken imleç bir fanusa yaklaştıkça sesi yükselir.";
            Satirlar(n, false, A("Fanuslar Ülkesi'ne hoş geldin. Burada kaybolmuş anılar, unutulmuş zamanlar ve geride bırakılmış hikâyeler saklanır."), A("Her fanus bir zamanlar yaşanmış bir şeyin izini taşır. Kimi bir çocuğun oyuncağını, kimi yarım kalmış bir mektubu, kimi de yıllardır hatırlanmayan bir günü saklar."),
                A("Burada hiçbir anı bütünüyle yok olmaz. Yalnızca onu hatırlayan kalmayabilir."), Gelir(K(nora, "Saskin", "Sen kimsin?", 1), Sahnede(tempus, StageSlot.Sag, "Yan")), K(tempus, "Normal", "Ben Tempus. Burası da Fanuslar Ülkesi."),
                K(nora, "Endiseli", "Buradan çıkmak istiyorum. Eve dönmem gerekiyor."), K(tempus, "Normal", "Burada çok vakit kaybettin Nora. Kalıp daha fazla zaman harcamak istiyorsan bana bir anını satmalısın."), K(nora, "Saskin", "Anımı mı?"), K(tempus, "Normal", "Elbette küçük hanım. Zaman hiçbir karşılık olmadan verilmez."),
                K(nora, "Kizgin", "Ben anılarımı satmak istemiyorum."), K(tempus, "Normal", "Bazen insan geride bıraktığı şeyin ne kadar değerli olduğunu ancak yoluna devam ettiğinde anlar. Yolun açık olsun.")); Kadro(n, Pelerinli);
            var fanuslar = new[] {
                N("Oyuncak fanusu", 80, 170, 345, 380, "Bir sallanan at ve bez bir tavşan. Cam ılık, içeriden hafif bir ezgi geliyor.", Ses("Fanus_MuzikKutusu")), N("Mektup fanusu", 430, 350, 205, 260, "Kurdeleyle bağlanmış mektuplar. Camın ardından görülebiliyor ama okunamıyor.", Ses("Fanus_Mektup")),
                N("Gemi fanusu", 920, 800, 115, 115, "Kâğıttan küçük bir gemi. Yaklaşınca dalga sesi duyuluyor.", Ses("Fanus_Gemi")), N("Bahçe fanusu", 1690, 100, 150, 210, "İçinde küçücük bir bahçe var. Dallar hiç rüzgâr yokken kıpırdıyor.", Ses("Fanus_Bahce")), N("Saat fanusu", 80, 570, 330, 330, "Kapağı açık bir cep saati. Camın içinde hâlâ işliyor.", Ses("Fanus_Saat")),
                N("Ayakkabı fanusu", 430, 680, 210, 210, "Bağcıkları bağlı küçük bir çift ayakkabı."), N("Gölge fanusu", 1660, 390, 215, 220, "Ağacın altında yan yana oturan iki çocuk. Yüzleri seçilmiyor."), N("Işıklı ağaç", 1060, 160, 350, 380, "En büyük fanus bu. İçindeki ağacın dalları ışıktan yapılmış gibi.") };
            Incele(n, fanuslar);

            n = Dugum("10_LetheNehri"); Satirlar(n, false, A("Lethe Gölü... Bu suyun adı unutmakla anılır. Buraya ulaşan anılar zamanla biçimlerini kaybeder. Bazıları silinir, bazıları birbirine karışır. Ama unutmak, yaşanmamış olmak demek değildir."), K(nora, "Endiseli", "Burada bir şey saklı.")); Kadro(n, Pelerinli);
            Incele(n, N("Taş yazıt", 1520, 770, 370, 250, "Yosunlu taşa tek bir sözcük kazınmış: LETHE."), N("Suda yüzen fanus", 1080, 590, 120, 110, "Suyun üzerinde küçük bir ışık yüzüyor. İçinde ne olduğu buradan seçilmiyor."), N("Kum saati", 255, 600, 110, 160, "Kumun yarısı aşağıda, yarısı yukarıda."), N("Sandal", 1560, 540, 330, 200, "Kıyıya bağlanmış boş bir sandal."));

            var yangin = Dugum("11_NovaninAnisi"); n = Yeni("11a_SakliAni", "Saklı anı", "FanuslarUlkesi", Dugum("10_LetheNehri"), yangin, "Yangın sahnesinden hemen önceki anlatım.");
            Satirlar(n, false, A("Nora, Fanuslar Ülkesi'ndeki anıların arasında yürümeyi sürdürdü."), A("Nora'nın aradığı anı sonunda karşısındaydı. Uzun zamandır zihninin derinliklerinde sakladığı, hatırlamaktan kaçındığı o gün...", 1.2f)); Kadro(n, Pelerinli); Incele(n, fanuslar);
            Satirlar(yangin, false, K(nora, "Uzgun", "Nova...", 2), A("Nora artık o günü hatırlıyordu.", 1.5f)); Kadro(yangin, Pelerinli);
            n = Dugum("12_MektubunKalani");
            Satirlar(n, false, A("İlk mektubu getiren kuş yeniden ortaya çıktı.", 0, Kart("Cards/CARD_KusMektup")), K(nora, "Uzgun", "Yine sen..."), A("Nora mektubu açtı. Bu kez silinen satırlar yerindeydi."), A("\"Hatırlamak bazen acıtır. Çünkü bazı şeyler ne kadar istersen iste geri gelmez.\"", .8f),
                A("\"Ama sevgi, birinin yanında olduğu zamanla sınırlı değildir. Yaşanan hiçbir güzel an boşa gitmez.\"")); Kadro(n, Pelerinli);
            n = Dugum("13_GercegiKabul");
            Satirlar(n, false, K(nora, "Uzgun", "Ben... Onu geri getirebileceğimi sanmıştım."), K(nora, "Uzgun", "Keşke...", 2.5f), K(nora, "Uzgun", "Keşke o gün hiç yaşanmasaydı."), K(nora, "Uzgun", "Onu kaybettim. Ama birlikte yaşadığımız hiçbir şey kaybolmadı.", 3),
                A("Kabullenmek, unutmak değildi. Nora bunu ilk kez anlayabiliyordu. Geçmiş değişmeyecekti. Ama geçmişte yaşanan sevgi, onunla birlikte yaşamaya devam edebilirdi.", 1.5f)); Kadro(n, Pelerinli);
            Secenek(n, "Nora şimdi ne yapsın?", "Birlikte güldükleri bir günü düşünsün.", "Derin bir nefes alıp yola baksın.");
            n = Dugum("14_KopruyeDonus"); Baslik(n, "Kairos Köprüsü'ne dönüş");
            Satirlar(n, false, A("Bir zamanlar geçişine izin vermeyen köprü artık önünde uzanıyordu. Nora'nın değiştiremediği geçmiş, ilk kez yoluna devam etmesine engel olmuyordu."), A("Nora ilk adımını attı. Taşlar bu kez yerinde durdu.", 1), A("Sonra bir adım daha. Geride kalanları unutmadan karşıya geçti."));

            // ---------- BÖLÜM 3: GERÇEK DÜNYAYA DÖNÜŞ
            n = Dugum("15_HastanedeUyanis"); Baslik(n, "Hastane");
            Satirlar(n, false, K(nora, "Normal", "Anne..."), Gelir(K(anne, "Normal", "Buradayım canım."), Sahnede(anne, StageSlot.Sol)), K(nora, "Uzgun", "Nova..."), A("Annesi Nora'nın elini tuttu.", 2.5f), K(anne, "Normal", "Onu kaybettik canım."),
                A("Nora artık neredeyse her şeyi hatırlıyordu. Bazı şeyler değişmemişti. Nova geri dönmeyecekti. Ama onunla paylaştığı anılar Nora'nın içinde yaşamaya devam edecekti.", 2.5f), K(nora, "Normal", "Anne... Saatimi tamir edebilir miyiz?", 1), A("Annesi saate baktı.", 1));

            // ---------- mini oyun metinleri
            var k = V<SearchRoomSettings>("MiniOyunlar/Ayar_EvKoridoru"); void M(string ad, string m) { var h = k.hotspots.First(x => x.name == ad); if (zorla || h.message.Contains(YT) || ad == "Anahtar") h.message = m; }
            if (zorla || k.startMessage.Contains(YT)) k.startMessage = "Evin içinde bir kapı kilitli. Çevrene bakarak anahtarı bul.";
            M("Anahtar", "Nora: İşte burada. Bakalım içeride ne var."); M("Saat", "Koridorun eski duvar saati. Bu evde günler hep onun altından geçmiş."); M("Şifonyer", "Üzerine dantel bir örtü serilmiş. Kenarları özenle düzeltilmiş."); M("Vazo", "İçindeki çiçekler evin içini hâlâ güzel kokutuyor.");
            M("Merdiven", "Basamakların ortası aşınmış. Buradan çok inilip çıkılmış."); M("Çiçekli küp", "Pembe çiçekler merdivenin dibini renklendiriyor."); M("Çerçeve", "Çerçevenin içinde tek bir çiçek dalı var."); EditorUtility.SetDirty(k);
            var y = V<JigsawSettings>("MiniOyunlar/Ayar_TabloYapboz"); if (zorla || y.solvedMessage.Contains(YT)) y.solvedMessage = "Nora: Demek ki burada saklanan bir şey varmış."; EditorUtility.SetDirty(y);
            var s = V<ClockCodeSettings>("MiniOyunlar/Ayar_YolAyrimi0859"); if (zorla || s.rightMessage == "Şifre doğru, yol açıldı.") s.rightMessage = "Yol açıldı. Nora: Demek aradığım cevap buradaymış."; EditorUtility.SetDirty(s);
        }
        static void Secenek(StoryNode n, string soru, params string[] m) { if (!zorla && !n.choicePrompt.Contains(YT)) return; n.choicePrompt = soru; for (int i = 0; i < m.Length; i++) n.choices[i].text = m[i]; EditorUtility.SetDirty(n); }

        /// <summary>Parşömendeki okunan bölümü ve altındaki okunamayan piksel yazıyı değiştirir. Okunamayan bölüm, kuşun sonradan getirdiği devamın ilk satırlarıdır.</summary>
        static void Mektup()
        {
            const string yol = "Assets/Letter/Prefabs/LetterParchment.prefab"; var kok = PrefabUtility.LoadPrefabContents(yol);
            try
            {
                var t = kok.GetComponentsInChildren<TMP_Text>(true).Single(); t.text = "Aradığın şey, kaybettiğini sandığın yerde değil. Unuttuğun anıların arasında seni bekliyor.";
                var p = new SerializedObject(kok.GetComponentsInChildren<MonoBehaviour>(true).Single(m => m.GetType().Name == "PixelGlyphText")); p.FindProperty("hiddenText").stringValue = "HATIRLAMAK BAZEN\nACITIR. ÇÜNKÜ BAZI\nŞEYLER NE KADAR\nİSTERSEN İSTE"; p.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(kok, yol);
            }
            finally { PrefabUtility.UnloadPrefabContents(kok); }
        }
    }
}
