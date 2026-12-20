using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Reyhan'ın 2026-12-20 kararları: ev kimsenin evi değil, Nova yalnızca çeşmede, pelerin pırıltıyla giyilir, yol ayrımında göçen yollar, Lethe Fanuslar Ülkesi'nden önce,
    /// yangında üç seçenek ve 3B ev, mektup son seçimden sonra, final mezarlık. Bir kez çalıştırılır: "16_Mezarlik" düğümü varsa metinlere dokunmaz.
    /// </summary>
    public static class VNKararlar
    {
        static T Yukle<T>(string yol) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(yol); if (!a) throw new Exception("Bulunamadı: " + yol); return a; }
        static T V<T>(string yol) where T : Object => Yukle<T>($"{VNYol.Veri}/{yol}.asset");
        static StoryNode Dugum(string id) => V<StoryNode>("Hikaye/" + id);
        static Sprite Kart(string ad) => Yukle<Sprite>($"{VNYol.Sanat}/{ad}.png");
        static CharacterDefinition Kar(string id) => V<CharacterDefinition>("Karakterler/" + id);
        static BackgroundDefinition Arka(string id) => V<BackgroundDefinition>("ArkaPlanlar/" + id);
        static StoryLine A(string m, float sus = 0) => new StoryLine { text = m, pause = sus };
        static StoryLine K(CharacterDefinition k, string ifade, string m, float sus = 0) => new StoryLine { speaker = k, expression = ifade, text = m, pause = sus };
        static StoryLine Satir(StoryNode n, string bas) => n.lines.Single(l => l.text.StartsWith(bas));
        static void Degis(StoryNode n, string eski, string yeni) { var l = n.lines.Single(x => x.text.Contains(eski)); l.text = l.text.Replace(eski, yeni); }
        static void Sil(StoryNode n, params string[] adlar) { if (n.inspectSpots.RemoveAll(s => adlar.Contains(s.name)) != adlar.Length) throw new Exception(n.id + ": incelenecek nesne bulunamadı"); }
        static StageChange Pelerinli => new StageChange { character = Kar("Nora"), slot = StageSlot.Sol, pose = "Pelerin_On" };

        static StoryNode Yeni(string id, string ad, string arka, string not, StoryNode sonra, params StoryLine[] l)
        {
            var n = ScriptableObject.CreateInstance<StoryNode>(); n.id = id; n.title = ad; n.authorNote = not; n.background = Arka(arka); n.next = sonra; n.lines.AddRange(l); AssetDatabase.CreateAsset(n, $"{VNYol.Veri}/Hikaye/{id}.asset"); return n;
        }

        public static void RunCommandLine()
        {
            AssetDatabase.Refresh(); SahneListesi(); if (AssetDatabase.LoadAssetAtPath<StoryNode>($"{VNYol.Veri}/Hikaye/16_Mezarlik.asset")) Debug.Log("[NoraVN] Kararlar zaten işlenmiş, metinlere dokunulmadı"); else Isle(); KagitGemiler(); Sesler();
            AssetDatabase.SaveAssets(); var h = VNDenetim.Hatalar(); foreach (var s in h) Debug.LogError("[NoraVN] " + s); VNDenetim.YerTutucular(); AssetDatabase.SaveAssets(); Debug.Log($"[NoraVN] Kararlar işlendi, denetimde {h.Count} sorun"); EditorApplication.Exit(h.Count == 0 ? 0 : 1);
        }
        static void SahneListesi()
        {
            foreach (var y in new[] { "Assets/Lethe/Scenes/LetheGolu.unity", "Assets/YananEv/Scenes/YananEv_BirinciKat.unity", "Assets/Mezarlik/Scenes/Mezarlik.unity" })
            { Yukle<SceneAsset>(y); if (!EditorBuildSettings.scenes.Any(s => s.path == y)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(y, true)).ToArray(); }
        }

        /// <summary>"Bir anı hatırla" seçeneği: Reyhan'ın kâğıt gemi videosu (2026-12-20). Ardından gelen satır videonun son karesi üzerinde okunur.</summary>
        static void KagitGemiler()
        {
            var video = Yukle<UnityEngine.Video.VideoClip>(VNYol.Kok + "/Video/ANI_KagitGemiler.mp4"); var n = Dugum("13b_GuzelAni"); if (n.memoryVideo == video) return;
            var b = ScriptableObject.CreateInstance<BackgroundDefinition>(); b.id = "KagitGemiler"; b.title = "Kâğıt gemiler"; b.note = "Anı videosunun son karesi."; b.sprite = Kart("Backgrounds/BG_KagitGemiler"); b.paintedCharacters = new List<CharacterDefinition> { Kar("Nora"), Kar("Nova") }; AssetDatabase.CreateAsset(b, VNYol.Veri + "/ArkaPlanlar/KagitGemiler.asset");
            n.title = "Kâğıt gemiler"; n.authorNote = "Seçim: bir anı hatırla. Kâğıt gemi videosu oynar, sonra kuş mektubu getirir."; n.memoryVideo = video; n.background = b; n.lines = new List<StoryLine> { A("Kâğıt gemiler suyun üzerinde yan yana uzaklaştı. Nora bu kez gözlerini kaçırmadı.") };
            var k = Dugum("13_GercegiKabul"); k.choices[0].text = "Bir anı hatırla."; EditorUtility.SetDirty(n); EditorUtility.SetDirty(k);
        }

        /// <summary>Fanusların sesleri ve kısa açıklamaları, Lethe'nin suyu (2026-12-20). Dosyası henüz olmayan sesin fanusu olduğu gibi kalır; dosya gelince yeniden çalıştırılır.</summary>
        static void Sesler()
        {
            var su = Yukle<AudioClip>(VNYol.Kok + "/Audio/Lethe_Su.wav"); foreach (var id in new[] { "10_LetheNehri", "10b_LetheOyunu" }) { var g = Dugum(id); g.ambience = su; EditorUtility.SetDirty(g); }
            var n = Dugum("09_FanuslarinUlkesi"); EditorUtility.SetDirty(n); var m = Dugum("11a_SakliAni"); EditorUtility.SetDirty(m);
            AudioClip Ses(string ad) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{VNYol.Kok}/Audio/Fanus/{ad}.wav"); if (!c) Debug.Log("[NoraVN] Bekleyen ses: " + ad); return c; }
            void F(string ad, Rect yer, string metin, string ses, bool birKez = false)
            {
                var c = Ses(ses); if (!c) return; var s = n.inspectSpots.Find(x => x.name == ad); if (s == null) n.inspectSpots.Add(s = new InspectSpot { name = ad, area = yer }); s.text = metin; s.sound = c; s.once = birKez;
            }
            F("Gölge fanusu", default, "Ağacın altında yan yana oturan iki çocuk. Yüzleri seçilmiyor ama tatlı kahkahaları duyuluyor.", "Fanus_Kahkaha");
            F("Ayakkabı fanusu", default, "Bağcıkları bağlı küçük bir çift ayakkabı. İki bebeğin gülüşü birbirine karışıyor. Kaybolmuş bir bebeklik anısı.", "Fanus_Bebek");
            F("Işıklı ağaç", default, "En büyük fanus bu. Dalları ışıktan yapılmış gibi. İçinde bir kutlama hiç bitmemiş: alkışlar, havai fişekler...", "Fanus_Kutlama");
            // kötü anılar az yer tutar: kavga ve kaza bir kez, kırılan cam iki kez (biri konuşmanın arasında, biri fanusta)
            F("Fincan fanusu", new Rect(1560, 260, 120, 170), "Soğumuş bir fincan. Masada başlayan bir kavganın sesi içinde kalmış.", "Ani_Kavga", true);
            F("Pencere fanusu", new Rect(1400, 735, 160, 190), "Camsız pencereler. Kırıldıkları an hâlâ burada saklı.", "Ani_Cam", true);
            F("Çark fanusu", new Rect(1590, 640, 290, 330), "Dönmeyi bırakmış bir çark. Bir kaza anının gürültüsü içinde kapalı kalmış.", "Ani_Kaza", true);
            // konuşmanın aralarına serpiştirilen 3-4 saniyelik sesler
            foreach (var (d, bas, ses) in new[] { (n, "Fanuslar Ülkesi'ne hoş", "Ani_Kahkaha"), (n, "Her fanus bir zamanlar", "Ani_Bebek"), (n, "Burada hiçbir anı", "Ani_Kutlama"), (n, "Anımı mı?", "Ani_Cam"), (n, "Bazen insan geride", "Ani_Kahkaha"), (m, "Nora, Fanuslar", "Ani_Kutlama"), (m, "Nora'nın aradığı", "Ani_Bebek") }) Satir(d, bas).sound = Ses(ses);
        }

        static void Isle()
        {
            var nora = Kar("Nora"); var nova = Kar("Nova"); var lumi = Kar("Tavsan"); var bolum = V<StoryChapter>("Bolum01"); var degisen = new List<Object>();
            StoryNode D(string id) { var x = Dugum(id); degisen.Add(x); return x; }

            // ---------- ev: Nora ile Nova'nın evi değil, Nora'nın merak edip girdiği rastgele bir ev
            var n = D("0a_Koy"); n.inspectSpots.Single(s => s.name == "Ev").text = "Sarmaşıkların sardığı eski bir taş ev. Nora burada kimin yaşadığını merak ediyor.";
            n = D("00a_EvKoridor"); Degis(n, "Burası Nora ile Nova'nın eviydi.", "Nora bu evin kime ait olduğunu bilmiyordu.");
            var kor = V<SearchRoomSettings>("MiniOyunlar/Ayar_EvKoridoru"); degisen.Add(kor); kor.hotspots.Single(x => x.name == "Saat").message = "Koridorun eski duvar saati."; kor.hotspots.Single(x => x.name == "Şifonyer").message = "Üzerine dantel bir örtü serilmiş.";
            n = D("00c_CatiKati"); Sil(n, "Sandık", "Balkon kapısı"); n = D("00c1_SaatiAlma"); Sil(n, "Sandık", "Balkon kapısı", "Çatlak tahtalar");

            // ---------- ikinci evren: saat Nora'da, köprüde ve Dilek Ağacı'nda Nova yok
            n = D("01_IkinciEvreneGecis"); Degis(n, "Az önce evdeydim...", "Az önce o evdeydim..."); Degis(n, "Ne evi, ne köyü, ne de az önce elinde tuttuğu saat... Nora artık başka bir yerdeydi.", "Ne evi ne de köyü... Yalnızca çatı katında bulduğu saat hâlâ avucundaydı. Nora artık başka bir yerdeydi.");
            n = D("02_KirikKopru"); n.cast.Clear(); Degis(n, "Nora ve Nova, Kairos Köprüsü'ne ulaştı.", "Nora, Kairos Köprüsü'ne ulaştı."); Degis(n, "Buradan karşıya geçemeyiz.", "Buradan karşıya geçemem."); var y = Satir(n, "Köprünün yarısı"); y.speaker = nora; y.expression = "Saskin";
            n.choices[1].text = "Yerdeki yırtık sayfayı usulca düzeltsin."; Sil(n, "Yerdeki sayfalar", "Köpük");
            n = D("03_KopruBekcisi"); n.cast.Clear(); Degis(n, "Buraya ait değilsiniz, değil mi?", "Buraya ait değilsin, değil mi?"); Degis(n, "Biz... Nerede olduğumuzu bile bilmiyoruz.", "Ben... Nerede olduğumu bile bilmiyorum.");
            Degis(n, "dolaşmanız iyi fikir değil. Geri dönmek istiyorsanız Fanuslar Ülkesi'ni bulmanız gerekiyor.", "dolaşman iyi fikir değil. Geri dönmek istiyorsan Fanuslar Ülkesi'ni bulman gerekiyor."); n.inspectSpots.Clear();
            n = D("04_FanuslaraGitmeIstegi"); n.cast.RemoveAll(s => s.character == nova); n.inspectSpots.Clear(); var p = Satir(n, "Cin elini havada"); p.cardFrom = Kart("Characters/CH_Nora_On"); p.cardSparkle = Kart("Cards/DUSUS_Parilti"); p.sound = Yukle<AudioClip>(VNYol.Kok + "/Audio/Pelerin_Parilti.wav");
            n = D("04b_IkinciEvrenTanitim"); Sil(n, "Açık kitaplar");
            n = D("05a_DilekAgacinaVaris"); n.cast.RemoveAll(s => s.character == nova); Degis(n, "Nora ve Nova, dallarından", "Nora, dallarından"); y = Satir(n, "Ne çok kurdele"); y.speaker = nora;
            n = D("05_DilekAgaci"); n.cast.RemoveAll(s => s.character == nova);

            // ---------- Lumi ve çeşme
            n = D("06_YolcuHayvan"); n.lines.Insert(n.lines.IndexOf(Satir(n, "Evimden çok uzaklaştım")) + 1, K(lumi, "Normal", "Artık evimde beni bekleyen kimse de yok."));
            n = D("06a_TavsaninEvi"); n.lines.Remove(Satir(n, "Çeşme mi?")); n.lines.Insert(n.lines.IndexOf(Satir(n, "Ben de kayboldum")), K(nora, "Normal", "Çok susadım."));
            n = D("08_Cesme"); n.authorNote = "Nova ikinci evrende ilk ve tek kez burada görünür; su içtikten sonra kaybolur."; n.lines.Remove(Satir(n, "Çok susadım"));
            var gelir = A("Çeşmenin öbür yanında tanıdık bir ses duyuldu. Nova orada duruyordu.", 1); gelir.stage.Add(new StageChange { character = nova, slot = StageSlot.Sag }); var gider = A("Nora başını kaldırdığında çeşmenin başında yalnızdı. Suda yalnızca kendi yansıması kalmıştı.", 2); gider.stage.Add(new StageChange { character = nova, hide = true });
            n.lines.AddRange(new[] { gelir, K(nova, "Normal", "Sen de mi susadın?"), K(nora, "Saskin", "Nova! Sen buradaydın."), K(nova, "Mutlu", "Bu çeşmenin sesini duydum. Bana evi hatırlattı."), K(nora, "Endiseli", "Taşta senin adın yazıyor. Neden?"), K(nova, "Dusunceli", "Bilmiyorum. Belki biri beni unutmasın istemiştir."),
                K(nova, "Normal", "Çeşmeler çok anlamlı ve sembolik şeyler, değil mi Nora?"), K(nova, "Dusunceli", "Belki onu yaptıran kişi bu dünyadan göçtü ve artık yok. Ama iyiliği yürüyor, adı anılıyor..."), K(nova, "Mutlu", "Hadi, sen de iç. Suyu buz gibi."),
                A("İkisi avuçlarını doldurup yan yana su içti. Bir an için her şey eskisi gibiydi.", 1), gider });

            // ---------- yol ayrımı
            n = D("09a_YolAyrimi"); Degis(n, "Taş tabelanın okları başka başka yönleri gösteriyor, hiçbirinin üzerinde bir yer adı yazmıyordu.", "Taş tabelanın bir okunda 08.59, ötekinde 23.12 yazıyordu."); n.lines.Add(K(nora, "Saskin", "Tabeladaki bir adres mi?"));
            n.inspectSpots.Single(s => s.name == "Tabela").text = "Oklar iki ayrı yöne bakıyor. Yer adı yok, yalnızca sayılar var.";
            var yon = V<DirectionSettings>("MiniOyunlar/Ayar_YonSecimi"); degisen.Add(yon); yon.options.Single(o => o.title == "Anahtar").wrongText = "Nora: Yolun göçtüğünü fark ettim ve geri döndüm."; yon.options.Single(o => o.title == "Kurdele").wrongText = "Nora: İlerideki taşlar boşluğa düşmüş. Geri döndüm.";

            // ---------- Lethe Gölü, Fanuslar Ülkesi'nden önce
            var fanus = D("09_FanuslarinUlkesi"); var lethe = D("10_LetheNehri"); var sakli = D("11a_SakliAni"); var yangin = D("11_NovaninAnisi"); var mektup = D("12_MektubunKalani"); var kabul = D("13_GercegiKabul"); var kopru = D("14_KopruyeDonus"); var hastane = D("15_HastanedeUyanis");
            lethe.authorNote = "Gölün anlatımı. Ardından hafıza eşleştirme ve taşlardan atlama oyunu (10b) gelir.";
            var golOyun = Yeni("10b_LetheOyunu", "Lethe Gölü", "LetheNehri", "Oyun sahnesi (Assets/Lethe): altı çift sembol eşleştirilir, sonra taşlardan karşıya geçilir.", fanus); golOyun.cutsceneScene = "LetheGolu"; golOyun.cutsceneMinSeconds = 0; golOyun.cast.Add(Pelerinli);
            D("09c_CepSaati").next = lethe; lethe.next = golOyun; fanus.next = sakli; sakli.inspectSpots.Clear();

            // ---------- Nova'nın ölüm anısı: ev dışarıdan yanar, üç seçenek, sonra evin içi (3B)
            var atesSesi = Yukle<AudioClip>("Assets/Fire/Audio/Ambience/Fire_Bed.wav"); var hatirla = Satir(yangin, "Nora artık o günü"); yangin.lines.Remove(hatirla); yangin.authorNote = "Nova'nın ölüm anısı: ev dışarıdan yanar, sonra üç seçenek gelir. Üç yol da yanan evin içinde (11e) birleşir."; yangin.cutsceneMinSeconds = 0; yangin.ambience = atesSesi;
            var ev = Yeni("11e_YananEv", "Nova'nın anısı", "Yangin", "3B sahne (Assets/YananEv): Nora merdivene varınca kirişler düşer, yol kapanır.", kabul, hatirla); ev.cutsceneScene = "YananEv_BirinciKat"; ev.cutsceneMinSeconds = 0; ev.cast.Add(Pelerinli);
            StoryNode Yol(string id, string not, params StoryLine[] l) { var x = Yeni(id, "Nova'nın anısı", "Yangin", not, ev, l); x.cast.Add(Pelerinli); x.ambience = atesSesi; return x; }
            var dal = Yol("11b_IceriDal", "Seçim: içeri dal.", A("Nora bir an bile düşünmedi. Dumanın içine, kapıya doğru koştu."), K(nora, "Endiseli", "Nova! Geliyorum!"));
            var agla = Yol("11c_Agla", "Seçim: ağlamaya başla.", A("Nora dizlerinin üzerine çöktü. Gözyaşları alevlerin ışığını bulanıklaştırdı."), K(nora, "Uzgun", "Nova hâlâ içeride..."), A("Ağlamak yangını söndürmedi. Nora gözlerini silip kapıya yürüdü.", 1));
            var inkar = Yol("11d_InkarEt", "Seçim: inkâr et, kaç.", K(nora, "Kizgin", "Hayır. Bu olmadı. Bu gerçek değil."), A("Arkasını dönüp koştu. Ama nereye kaçsa yanan ev yeniden karşısına çıktı."), A("Sonunda durdu. Kapı açıktı.", 1));
            yangin.choicePrompt = "Nora ne yapsın?"; yangin.choices = new List<StoryChoice> { new StoryChoice { text = "İçeri dal.", decisionKey = "yangin_karari", next = dal }, new StoryChoice { text = "Ağlamaya başla.", decisionKey = "yangin_karari", next = agla }, new StoryChoice { text = "İnkâr et, kaç.", decisionKey = "yangin_karari", next = inkar } }; yangin.next = ev;

            // ---------- son seçim: anı ya da kuş ve mektup
            var ani = Yeni("13b_GuzelAni", "Güzel bir anı", "NarAnisi", "Seçim: birlikte güldükleri anı. Nar videosu yeniden oynar, sonra kuş mektubu getirir.", mektup, A("Nova'nın gülüşü hâlâ oradaydı. Nora bu kez gözlerini kaçırmadı.")); ani.memoryVideo = Yukle<UnityEngine.Video.VideoClip>(VNYol.Kok + "/Video/ANI_NarYeme.mp4");
            kabul.choices[0].text = "Birlikte güldükleri anıyı gör."; kabul.choices[0].next = ani; kabul.choices[1].text = "Derin bir nefes al, yola devam et."; kabul.choices[1].next = mektup; kabul.next = mektup; mektup.next = kopru;

            // ---------- hastane ve mezarlık
            Degis(hastane, "Nora artık neredeyse her şeyi hatırlıyordu. Bazı şeyler", "Bazı şeyler"); int s0 = hastane.lines.FindIndex(l => l.text.StartsWith("Bazı şeyler")); hastane.lines[s0].pause = 1;
            hastane.lines.Insert(s0, A("Nora her şeyi hatırlıyordu. Aslında hep hatırlıyordu. Sadece bu büyük acıyı kabul etmek çok zordu. Nora inkâr etmeyi kolay sandı, ama değildi.", 2.5f));
            var mb = ScriptableObject.CreateInstance<BackgroundDefinition>(); mb.id = "Mezarlik"; mb.title = "Mezarlık"; mb.note = "3B mezarlık sahnesinden görüntü."; mb.sprite = Kart("Backgrounds/BG_Mezarlik"); AssetDatabase.CreateAsset(mb, VNYol.Veri + "/ArkaPlanlar/Mezarlik.asset");
            var mezar = Yeni("16_Mezarlik", "Mezarlık", "Mezarlik", "Final. 3B sahne (Assets/Mezarlik): Nora çiçeği Nova'nın mezarına bırakır, sonra bölüm biter.", null); mezar.cutsceneScene = "Mezarlik"; mezar.cutsceneMinSeconds = 0; hastane.next = mezar;

            // ---------- sıra
            foreach (var x in new[] { lethe, kabul }) bolum.nodes.Remove(x); bolum.nodes.Insert(bolum.nodes.IndexOf(fanus), lethe); bolum.nodes.Insert(bolum.nodes.IndexOf(fanus), golOyun); bolum.nodes.Insert(bolum.nodes.IndexOf(mektup), kabul); bolum.nodes.InsertRange(bolum.nodes.IndexOf(yangin) + 1, new[] { dal, agla, inkar, ev }); bolum.nodes.Insert(bolum.nodes.IndexOf(mektup), ani); bolum.nodes.Add(mezar);
            degisen.AddRange(bolum.nodes); degisen.Add(bolum); foreach (var o in degisen) EditorUtility.SetDirty(o); Debug.Log("[NoraVN] Sıra: " + string.Join(" ", bolum.nodes.Select(x => x.id.Split('_')[0])));
        }
    }
}
