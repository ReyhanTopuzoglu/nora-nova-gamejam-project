using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NoraVN.EditorTools
{
    /// <summary>
    /// Hareketli karakter kartlarını kurar: her karaktere ayrı Animator ve prefab. Ortak olan yalnızca sistem (CharacterCardStage), hareketler ve dünya karaktere özeldir.
    /// Görseller: Tools/VNArt/kart. Bir kartı geri almak için karakter dosyasındaki 'Card Stage' alanını boşaltmak yeter.
    /// </summary>
    public static class VNKartKurucu
    {
        const string Sanat = "Assets/NoraVN/Art/Kartlar", Hedef = "Assets/NoraVN/Prefabs/Kartlar"; const float PPU = 100;   // 1 piksel (1080'lik ekranda) = 0,01 birim; vitrin 440x708

        public static void RunKur()
        {
            AssetDatabase.Refresh(); Directory.CreateDirectory(Hedef); AssetDatabase.Refresh(); Nora(); Nova(); Tempus(); Cin(); Anne(); Baba(); Lumi(); Kus(); AssetDatabase.SaveAssets(); VNSahneKurucu.KartVeDilKur(); Debug.Log("[NoraVN] Hareketli kartlar kuruldu: Nora, Nova, Lumi, Tempus, Köprü Cini, Mektupçu Kuş, Anne, Baba"); EditorApplication.Exit(0);
        }

        // ------------------------------------------------------------------ Nora: "Anıların arasında"
        static void Nora()
        {
            var k = new Kart("Nora", new Color(.62f, .52f, .76f));
            k.Katman("Uzak", k.Resim(null, "Nora_Uzak", 0, new Vector2(0, 0), 500, Color.white), .12f, 0);
            k.Katman("OrtaPus", k.Resim(null, "Kart_Pus", 3, new Vector2(.5f, -1.15f), 900, new Color(.93f, .84f, .98f, .42f)), .5f, .3f);
            var hale = k.Resim(null, "Kart_Hale", 7, new Vector2(0, 1.15f), 440, new Color(1, .93f, .98f, .16f)); k.Katman("Hale", hale, .2f, 0);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(1, .90f, .92f, .70f)), .7f, .16f);
            k.Figur("Nora_Figur", "Nora_Maske", "Nora_Kapak", 2023, 48, new Vector4(.3177843f, .8050967f, .3994169f, .0613497f), new Vector4(345, 518, 1028, 608), new Vector4(6, 5, 9, 5), 655, -3.33f);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(1, .91f, .93f, .62f)), 1.5f, .22f);

            // uzak anı ışıkları: arkada, büyük ve soluk
            k.Parcacik("AniIsiklari", "Kart_Bokeh", true, 5, p => { p.Alan(new Vector3(0, .6f), new Vector3(4.2f, 5.4f)); p.Omur(9, 13); p.Boy(.16f, .52f); p.Hiz(0, 0, .03f, .09f); p.Oran(.9f, 5); p.Renk(new Color(1, .84f, .66f, .20f), new Color(.98f, .72f, .88f, .16f)); p.Belir(.3f); });
            // sabun baloncukları: çoğu arkada, seyrek biri önde
            k.Parcacik("Baloncuklar", "Kart_Baloncuk", false, 6, p => { p.Alan(new Vector3(0, -2.6f), new Vector3(4.2f, 1.6f)); p.Omur(13, 18); p.Boy(.24f, .48f); p.Hiz(-.02f, .02f, .24f, .38f); p.Oran(.55f, 3); p.Renk(new Color(1, 1, 1, .85f), new Color(1, 1, 1, .6f)); p.Belir(.1f); p.Suzul(.10f, .22f); });
            k.Parcacik("OnBaloncuk", "Kart_Baloncuk", false, 40, p => { p.Alan(new Vector3(1.6f, -3.2f), new Vector3(.8f, .6f)); p.Omur(15, 19); p.Boy(.42f, .58f); p.Hiz(-.015f, .02f, .34f, .44f); p.Oran(.085f, 0); p.Renk(new Color(1, 1, 1, .8f), new Color(1, 1, 1, .8f)); p.Belir(.08f); p.Suzul(.06f, .16f); });
            // altın ışık zerreleri
            k.Parcacik("AltinZerreler", "Kart_Isik", true, 30, p => { p.Alan(new Vector3(0, -.4f), new Vector3(4.2f, 6.2f)); p.Omur(5, 8); p.Boy(.11f, .24f); p.Hiz(-.03f, .05f, .05f, .15f); p.Oran(2.4f, 6); p.Renk(new Color(1, .70f, .24f, .95f), new Color(1, .80f, .44f, .75f)); p.Belir(.3f); p.Suzul(.12f, .3f); });
            // ara sıra bir anı parıltısı, karakterin arkasında
            k.Parcacik("AniPariltisi", "Kart_Pirilti", true, 8, p => { p.Alan(new Vector3(0, 1), new Vector3(3.6f, 4.2f)); p.Omur(1.3f, 1.9f); p.Boy(.34f, .60f); p.Hiz(0, 0, 0, .02f); p.Oran(.42f, 0); p.Renk(new Color(1, .93f, .78f, .9f), new Color(.98f, .84f, 1, .8f)); p.Parla(); });

            string F = "FigurKok/Figur"; var tip = typeof(CardFigure);
            k.Dongu("Durus", 9.2f, (F, tip, "bas", new[] { 0, 0, 2.1f, .75f, 4.4f, .15f, 6.6f, -.8f, 9.2f, 0 }), (F, tip, "egim", new[] { 0, 0, 2.4f, .55f, 4.9f, -.1f, 7, -.6f, 9.2f, 0 }),
                ("Hale/Hale", typeof(Transform), "m_LocalScale.x", Olcek(hale, 1, 1.035f, 9.2f)), ("Hale/Hale", typeof(Transform), "m_LocalScale.y", Olcek(hale, 1, 1.035f, 9.2f)), ("Hale/Hale", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .10f, 3.6f, .22f, 9.2f, .10f }));
            k.Dongu("Nefes", 4.3f, (F, tip, "nefes", new[] { 0, 0, 1.75f, 1, 2.1f, .97f, 4.3f, 0 }));
            k.Dongu("AniEsintisi", 11.7f, (F, tip, "ruzgar", new[] { 0, .5f, 1.9f, 1, 3.8f, .62f, 6.3f, .42f, 8.1f, .85f, 11.7f, .5f }));   // karaktere özel: saçta ve kıyafette dolaşan yumuşak esinti
            k.Kirp(F, .05f, .15f, .2f); k.Kaydet();
        }

        // ------------------------------------------------------------------ ortak: yalnızca ön çizimi olan karakterler (göz kapağı katmanı yok, göz kırpmaz)
        static readonly System.Type CF = typeof(CardFigure); const string F = "FigurKok/Figur";
        static void Hareket(Kart k, float bas, float egim, float nefesSure, float ruzgarSure, float ruzgarUst)
        {
            k.Dongu("Durus", 9.7f, (F, CF, "bas", new[] { 0, 0, 2.3f, .7f * bas, 4.8f, .1f * bas, 7.1f, -.75f * bas, 9.7f, 0 }), (F, CF, "egim", new[] { 0, 0, 2.6f, .5f * egim, 5.1f, -.1f * egim, 7.4f, -.55f * egim, 9.7f, 0 }));
            k.Dongu("Nefes", nefesSure, (F, CF, "nefes", new[] { 0, 0, nefesSure * .41f, 1, nefesSure * .49f, .97f, nefesSure, 0 }));
            k.Dongu("Esinti", ruzgarSure, (F, CF, "ruzgar", new[] { 0, .5f, ruzgarSure * .17f, ruzgarUst, ruzgarSure * .33f, .62f, ruzgarSure * .55f, .42f, ruzgarSure * .7f, ruzgarUst * .85f, ruzgarSure, .5f }));
        }

        // Nova: nar ağacının altında, sıcak öğleden sonra; nar yaprakları düşer
        static void Nova()
        {
            var k = new Kart("Nova", new Color(.92f, .72f, .50f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Nova_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            var hale = k.Resim(null, "Kart_Hale", 7, new Vector2(0, 1.2f), 440, new Color(1, .86f, .62f, .14f)); k.Katman("Hale", hale, .2f, 0);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(1, .88f, .74f, .62f)), .7f, .16f);
            k.Figur("Nova_Figur", "Nova_Maske", null, 1679, 48, Vector4.zero, new Vector4(329, 401, 753, 468), new Vector4(5, 3, 8, 3), 640, -3.33f);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(1, .90f, .80f, .55f)), 1.5f, .22f);
            k.Parcacik("GunIsigi", "Kart_Bokeh", true, 5, p => { p.Alan(new Vector3(0, 1.4f), new Vector3(4.2f, 3.6f)); p.Omur(8, 12); p.Boy(.18f, .5f); p.Hiz(-.01f, .01f, -.02f, .03f); p.Oran(.8f, 4); p.Renk(new Color(1, .86f, .52f, .22f), new Color(1, .7f, .5f, .16f)); p.Belir(.3f); });
            k.Parcacik("NarYapraklari", "Kart_Yaprak", false, 24, p => { p.Alan(new Vector3(0, 3.9f), new Vector3(4.6f, .3f)); p.Omur(10, 14); p.Boy(.10f, .17f); p.Hiz(.03f, .12f, -.38f, -.55f); p.Oran(.5f, 2); p.Renk(new Color(.62f, .66f, .26f, .95f), new Color(.80f, .58f, .22f, .9f)); p.Belir(.08f); p.Suzul(.22f, .35f); p.Don(); });
            k.Parcacik("SicakZerreler", "Kart_Isik", true, 30, p => { p.Alan(new Vector3(0, -.4f), new Vector3(4.2f, 6.2f)); p.Omur(5, 8); p.Boy(.09f, .2f); p.Hiz(-.03f, .05f, .04f, .12f); p.Oran(1.8f, 5); p.Renk(new Color(1, .72f, .30f, .9f), new Color(1, .55f, .35f, .7f)); p.Belir(.3f); p.Suzul(.12f, .3f); });
            Hareket(k, 1, 1, 4.1f, 10.9f, 1); k.Dongu("Hale", 8.3f, ("Hale/Hale", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .09f, 3.4f, .2f, 8.3f, .09f })); k.Kaydet();
        }

        // Tempus: Fanuslar Ülkesi; arkada ağır ağır dönen çarklar, kadran ve altın kum
        static void Tempus()
        {
            var k = new Kart("Isimsiz", new Color(.20f, .26f, .34f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Tempus_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            var c1 = k.Resim(null, "Kart_Cark", 3, new Vector2(-1.25f, 1.9f), 260, new Color(1, .82f, .48f, .20f)); k.Katman("Cark1", c1, .3f, 0);
            var c2 = k.Resim(null, "Kart_Cark", 3, new Vector2(1.35f, .9f), 170, new Color(.7f, .95f, .95f, .16f)); k.Katman("Cark2", c2, .35f, 0);
            var kd = k.Resim(null, "Kart_Kadran", 4, new Vector2(.15f, 1.3f), 420, new Color(1, .86f, .55f, .16f)); k.Katman("Kadran", kd, .2f, 0);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(.55f, .62f, .72f, .55f)), .7f, .16f);
            k.Figur("Tempus_Figur", "Tempus_Maske", null, 948, 48, Vector4.zero, new Vector4(285, 173, 448, 208), new Vector4(3, 0, 6, 3), 610, -3.33f);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(.6f, .66f, .78f, .45f)), 1.5f, .22f);
            k.Parcacik("AltinKum", "Kart_Isik", true, 30, p => { p.Alan(new Vector3(0, 3.6f), new Vector3(4.2f, .4f)); p.Omur(9, 13); p.Boy(.05f, .12f); p.Hiz(-.02f, .02f, -.45f, -.6f); p.Oran(2.9f, 8); p.Renk(new Color(1, .80f, .36f, .95f), new Color(1, .9f, .6f, .7f)); p.Belir(.15f); p.Suzul(.05f, .3f); });
            k.Parcacik("FanusIsiklari", "Kart_Bokeh", true, 5, p => { p.Alan(new Vector3(0, .6f), new Vector3(4.2f, 5.4f)); p.Omur(9, 13); p.Boy(.16f, .44f); p.Hiz(0, 0, .02f, .06f); p.Oran(.7f, 4); p.Renk(new Color(.55f, .95f, .95f, .16f), new Color(.85f, .6f, 1, .14f)); p.Belir(.3f); });
            k.Dongu("Nefes", 5.2f, (F, CF, "nefes", new[] { 0, 0, 2.1f, 1, 2.6f, .97f, 5.2f, 0 }));
            k.Dongu("Esinti", 12.3f, (F, CF, "ruzgar", new[] { 0, .5f, 2.2f, .95f, 4.4f, .6f, 7, .4f, 9, .85f, 12.3f, .5f }));
            k.Dongu("Carklar", 60, ("Cark1/Cark1", typeof(Transform), "localEulerAnglesRaw.z", new[] { 0, 0, 60, 36f }), ("Cark2/Cark2", typeof(Transform), "localEulerAnglesRaw.z", new[] { 0, 0, 60, -54f }), ("Kadran/Kadran", typeof(Transform), "localEulerAnglesRaw.z", new[] { 0, 0, 60, 6f }));
            k.Dongu("Kadran", 7.7f, ("Kadran/Kadran", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .10f, 3.2f, .22f, 7.7f, .10f })); k.Kaydet();
        }

        // Köprü Cini: yıkık köprünün mavi göğü; alev saçından mavi kıvılcımlar yükselir
        static void Cin()
        {
            var k = new Kart("KopruBekcisi", new Color(.52f, .52f, .80f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Cin_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            var hale = k.Resim(null, "Kart_Hale", 7, new Vector2(0, 1.4f), 420, new Color(.8f, .85f, 1, .14f)); k.Katman("Hale", hale, .2f, 0);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(.86f, .84f, 1, .6f)), .7f, .16f);
            k.Figur("Cin_Figur", "Cin_Maske", null, 1354, 48, Vector4.zero, new Vector4(204, 386, 688, 435), new Vector4(4, 3, 10, 4), 640, -3.33f);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(.88f, .86f, 1, .5f)), 1.5f, .22f);
            k.Parcacik("MaviKivilcim", "Kart_Isik", true, 24, p => { p.Alan(new Vector3(-.35f, 2.35f), new Vector3(.9f, .5f)); p.Omur(2.5f, 4); p.Boy(.05f, .13f); p.Hiz(-.06f, .06f, .25f, .45f); p.Oran(3.5f, 4); p.Renk(new Color(.55f, .72f, 1, .95f), new Color(.85f, .9f, 1, .8f)); p.Belir(.2f); p.Suzul(.2f, .5f); });
            k.Parcacik("Yildizlar", "Kart_Pirilti", true, 6, p => { p.Alan(new Vector3(0, 1.4f), new Vector3(4.2f, 4)); p.Omur(1.4f, 2.2f); p.Boy(.18f, .36f); p.Hiz(0, 0, 0, .01f); p.Oran(.6f, 1); p.Renk(new Color(.9f, .92f, 1, .9f), new Color(1, .9f, .7f, .8f)); p.Parla(); });
            k.Parcacik("Baloncuklar", "Kart_Baloncuk", false, 6, p => { p.Alan(new Vector3(0, -2.6f), new Vector3(4.2f, 1.6f)); p.Omur(13, 18); p.Boy(.2f, .4f); p.Hiz(-.02f, .02f, .2f, .32f); p.Oran(.35f, 2); p.Renk(new Color(1, 1, 1, .7f), new Color(.9f, .9f, 1, .5f)); p.Belir(.1f); p.Suzul(.1f, .22f); });
            Hareket(k, 1, 1, 4.6f, 7.9f, 1.4f); k.Dongu("Hale", 6.1f, ("Hale/Hale", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .08f, 2.5f, .2f, 6.1f, .08f })); k.Kaydet();
        }

        // Anne: evin sıcak koridoru; pencereden gelen ışıkta toz zerreleri
        static void Anne()
        {
            var k = new Kart("Anne", new Color(.86f, .66f, .46f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Anne_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            var isik = k.Resim(null, "Kart_Hale", 7, new Vector2(.6f, 1.6f), 520, new Color(1, .9f, .66f, .12f)); k.Katman("Isik", isik, .2f, 0);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(1, .9f, .78f, .6f)), .7f, .16f);
            k.Figur("Anne_Figur", "Anne_Maske", null, 1451, 48, Vector4.zero, new Vector4(280, 280, 628, 324), new Vector4(4, 3, 5, 4), 640, -3.33f);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(1, .92f, .82f, .5f)), 1.5f, .22f);
            k.Parcacik("Toz", "Kart_Isik", true, 30, p => { p.Alan(new Vector3(.5f, .8f), new Vector3(3.4f, 5)); p.Omur(7, 11); p.Boy(.04f, .1f); p.Hiz(-.03f, .03f, -.03f, .04f); p.Oran(3, 12); p.Renk(new Color(1, .9f, .7f, .85f), new Color(1, .8f, .55f, .6f)); p.Belir(.3f); p.Suzul(.08f, .25f); });
            k.Parcacik("SicakIsik", "Kart_Bokeh", true, 5, p => { p.Alan(new Vector3(0, .6f), new Vector3(4.2f, 5.4f)); p.Omur(9, 13); p.Boy(.16f, .44f); p.Hiz(0, 0, .02f, .06f); p.Oran(.6f, 4); p.Renk(new Color(1, .82f, .55f, .18f), new Color(1, .7f, .6f, .14f)); p.Belir(.3f); });
            Hareket(k, 1, 1, 4.4f, 11.3f, .95f); k.Dongu("Isik", 9.1f, ("Isik/Isik", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .08f, 4, .18f, 9.1f, .08f })); k.Kaydet();
        }

        // Baba: sakin liman; durgun suyun ışıltısı
        static void Baba()
        {
            var k = new Kart("Baba", new Color(.66f, .74f, .80f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Baba_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            var su = k.Resim(null, "Kart_Pus", 9, new Vector2(0, -2.2f), 900, new Color(.9f, .97f, 1, .35f)); k.Katman("Su", su, .4f, .25f);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(.9f, .94f, .96f, .6f)), .7f, .16f);
            k.Figur("Baba_Figur", "Baba_Maske", null, 1266, 48, Vector4.zero, new Vector4(250, 238, 580, 289), new Vector4(4, 3, 4, 2), 640, -3.33f);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(.92f, .95f, .97f, .5f)), 1.5f, .22f);
            k.Parcacik("SuIsiltisi", "Kart_Pirilti", true, 12, p => { p.Alan(new Vector3(0, -2.4f), new Vector3(4.2f, 1.4f)); p.Omur(.9f, 1.6f); p.Boy(.1f, .22f); p.Hiz(0, 0, 0, 0); p.Oran(2.2f, 2); p.Renk(new Color(1, 1, .95f, .8f), new Color(.85f, .95f, 1, .7f)); p.Parla(); });
            k.Parcacik("Isiklar", "Kart_Bokeh", true, 5, p => { p.Alan(new Vector3(0, .8f), new Vector3(4.2f, 5)); p.Omur(9, 13); p.Boy(.16f, .44f); p.Hiz(0, 0, .02f, .05f); p.Oran(.5f, 3); p.Renk(new Color(.85f, .95f, 1, .16f), new Color(1, .92f, .8f, .14f)); p.Belir(.3f); });
            Hareket(k, .8f, .8f, 4.8f, 12.1f, .9f); k.Dongu("Su", 6.7f, ("Su/Su", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .25f, 3.1f, .42f, 6.7f, .25f })); k.Kaydet();
        }

        // Lumi: soluk çiçekler arasında; gözünden bir damla yaş süzülür, taçtan solgun yapraklar düşer
        static void Lumi()
        {
            var k = new Kart("Tavsan", new Color(.72f, .62f, .84f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Lumi_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            k.Katman("ArkaPus", k.Resim(null, "Kart_Pus", 10, new Vector2(-.3f, -2.75f), 820, new Color(.95f, .9f, 1, .6f)), .7f, .16f);
            const float boy = 512, ekran = 420, ayak = -1.6f; k.Figur("Lumi_Figur", "Lumi_Maske", null, boy, 48, Vector4.zero, new Vector4(328, 428, 560, 470), new Vector4(3, 2, 6, 0), ekran, ayak);
            Vector2 N(float px, float py) => new Vector2((px - 256) * ekran / boy / PPU, (boy - py) * ekran / boy / PPU);
            var d = k.Resim(k.FigurKok, "Kart_Damla", 21, N(246, 322), 13, new Color(.92f, .9f, 1, 0)); d.name = "Gozyasi";
            Vector2 a = N(246, 322), b = N(245, 345), c = N(244, 450);
            k.Dongu("Gozyasi", 7.4f, ("FigurKok/Gozyasi", typeof(Transform), "m_LocalPosition.y", new[] { 0, a.y, 1.6f, a.y, 3.4f, b.y, 3.9f, b.y, 4.6f, c.y, 7.4f, c.y }),
                ("FigurKok/Gozyasi", typeof(SpriteRenderer), "m_Color.a", new[] { 0, 0, 1.0f, 0, 1.8f, .85f, 3.9f, .9f, 4.5f, 0, 7.4f, 0 }));
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(.95f, .9f, 1, .5f)), 1.5f, .22f);
            k.Parcacik("SolgunTaclar", "Kart_Tac", false, 24, p => { p.Alan(new Vector3(0, 3.9f), new Vector3(4.6f, .3f)); p.Omur(11, 15); p.Boy(.08f, .15f); p.Hiz(.02f, .08f, -.30f, -.45f); p.Oran(.6f, 3); p.Renk(new Color(.92f, .80f, .92f, .8f), new Color(.80f, .72f, .86f, .55f)); p.Belir(.1f); p.Suzul(.2f, .3f); p.Don(); });
            k.Parcacik("Baloncuklar", "Kart_Baloncuk", false, 6, p => { p.Alan(new Vector3(0, -2.6f), new Vector3(4.2f, 1.6f)); p.Omur(13, 18); p.Boy(.2f, .4f); p.Hiz(-.02f, .02f, .2f, .32f); p.Oran(.4f, 2); p.Renk(new Color(1, 1, 1, .7f), new Color(1, .9f, 1, .5f)); p.Belir(.1f); p.Suzul(.1f, .22f); });
            k.Parcacik("LilaIsik", "Kart_Bokeh", true, 5, p => { p.Alan(new Vector3(0, .6f), new Vector3(4.2f, 5.4f)); p.Omur(9, 13); p.Boy(.16f, .44f); p.Hiz(0, 0, .02f, .06f); p.Oran(.6f, 4); p.Renk(new Color(.9f, .75f, 1, .16f), new Color(1, .8f, .9f, .14f)); p.Belir(.3f); });
            Hareket(k, .7f, .7f, 4.9f, 9.3f, 1); k.Kaydet();
        }

        // Mektupçu Kuş: parşömen tonlu karanlık; tüyler süzülür, altın süslerde ışık parlar
        static void Kus()
        {
            var k = new Kart("Kus", new Color(.30f, .22f, .24f)); k.Kirpmaz();
            k.Katman("Uzak", k.Resim(null, "Kus_Uzak", 0, Vector2.zero, 500, Color.white), .12f, 0);
            var hale = k.Resim(null, "Kart_Hale", 7, new Vector2(0, .7f), 480, new Color(1, .82f, .52f, .12f)); k.Katman("Hale", hale, .2f, 0);
            const float boy = 512, ekran = 420, ayak = -1.6f; k.Figur("Kus_Figur", "Kus_Maske", null, boy, 48, Vector4.zero, new Vector4(300, 448, 560, 480), new Vector4(3, 2, 6, 0), ekran, ayak);
            k.Katman("OnPus", k.Resim(null, "Kart_Pus", 28, new Vector2(.2f, -3.3f), 760, new Color(.75f, .6f, .5f, .45f)), 1.5f, .22f);
            k.Parcacik("Tuyler", "Kart_Tuy", false, 24, p => { p.Alan(new Vector3(0, 3.9f), new Vector3(4.6f, .3f)); p.Omur(12, 16); p.Boy(.16f, .26f); p.Hiz(-.04f, .06f, -.22f, -.34f); p.Oran(.35f, 2); p.Renk(new Color(.55f, .42f, .62f, .9f), new Color(.92f, .82f, .66f, .8f)); p.Belir(.1f); p.Suzul(.25f, .3f); p.Don(); });
            k.Parcacik("AltinParilti", "Kart_Pirilti", true, 25, p => { p.Alan(new Vector3(.2f, .2f), new Vector3(3, 3)); p.Omur(1.2f, 1.8f); p.Boy(.16f, .3f); p.Hiz(0, 0, 0, 0); p.Oran(.5f, 0); p.Renk(new Color(1, .86f, .5f, .9f), new Color(1, .95f, .75f, .8f)); p.Parla(); });
            k.Parcacik("Toz", "Kart_Isik", true, 30, p => { p.Alan(new Vector3(0, -.4f), new Vector3(4.2f, 6.2f)); p.Omur(5, 8); p.Boy(.06f, .14f); p.Hiz(-.03f, .05f, .03f, .1f); p.Oran(1.6f, 5); p.Renk(new Color(1, .76f, .4f, .8f), new Color(1, .86f, .6f, .6f)); p.Belir(.3f); p.Suzul(.12f, .3f); });
            Hareket(k, .7f, .6f, 3.9f, 8.7f, 1.2f); k.Dongu("Hale", 8.9f, ("Hale/Hale", typeof(SpriteRenderer), "m_Color.a", new[] { 0, .07f, 3.5f, .16f, 8.9f, .07f })); k.Kaydet();
        }
        static float[] Olcek(SpriteRenderer r, float a, float b, float sure) { float s = r.transform.localScale.x; return new[] { 0, s * a, sure * .4f, s * b, sure, s * a }; }

        // Büşra 2026-12-21: "biraz daha hareket". Bütün kartların hareketi buradan artar; ekrandaki en büyük salınım sınırlıdır ki çizim bozulmasın.
        const float NefesKat = 1.7f, BasKat = 1.7f, SacKat = 2.4f, KumasKat = 2.3f, EgimKat = 1.6f, ParcaKat = 1.5f, EnCokSac = 7.5f, EnCokKumas = 5f;
        // ------------------------------------------------------------------ ortak yapı taşları
        static Sprite Doku(string ad, float ppu = PPU, Vector2? pivot = null)
        {
            string yol = $"{Sanat}/{ad}.png"; var t = (TextureImporter)AssetImporter.GetAtPath(yol); if (!t) throw new System.Exception("Kart görseli yok: " + yol);
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.textureType = TextureImporterType.Sprite; s.spriteMode = 1; s.spriteMeshType = SpriteMeshType.FullRect; s.spritePixelsPerUnit = ppu; s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot ?? new Vector2(.5f, .5f);
            s.alphaIsTransparency = true; s.mipmapEnabled = true; s.filterMode = FilterMode.Trilinear; s.wrapMode = TextureWrapMode.Clamp; s.npotScale = TextureImporterNPOTScale.None; t.SetTextureSettings(s); t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(yol);
        }
        static T Varlik<T>(string yol, System.Func<T> yeni) where T : Object { var o = AssetDatabase.LoadAssetAtPath<T>(yol); if (!o) { o = yeni(); AssetDatabase.CreateAsset(o, yol); } return o; }
        static Material Isik(string doku)
        {
            var m = Varlik($"{Hedef}/M_Isik_{doku}.mat", () => new Material(AssetDatabase.LoadAssetAtPath<Shader>(Sanat + "/KartIsik.shader"))); m.mainTexture = Doku(doku).texture; EditorUtility.SetDirty(m); return m;
        }
        static Material Duz(string doku) { var m = Varlik($"{Hedef}/M_Duz_{doku}.mat", () => new Material(Shader.Find("Sprites/Default"))); m.mainTexture = Doku(doku).texture; EditorUtility.SetDirty(m); return m; }

        public class Parca
        {
            public ParticleSystem p;
            public void Alan(Vector3 yer, Vector3 boy) { p.transform.localPosition = yer; var s = p.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(boy.x, boy.y, .01f); }
            public void Omur(float a, float b) { var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(a, b); m.duration = 10; }
            public void Boy(float a, float b) { var m = p.main; m.startSize = new ParticleSystem.MinMaxCurve(a, b); }
            public void Hiz(float xa, float xb, float ya, float yb) { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = new ParticleSystem.MinMaxCurve(xa, xb); v.y = new ParticleSystem.MinMaxCurve(ya, yb); v.z = new ParticleSystem.MinMaxCurve(0, 0); }
            public void Oran(float saniyede, short basta) { saniyede *= ParcaKat; var e = p.emission; e.rateOverTime = saniyede; if (basta > 0) e.SetBursts(new[] { new ParticleSystem.Burst(0, basta, basta, 1, .01f) }); var m = p.main; m.maxParticles = Mathf.CeilToInt(saniyede * m.startLifetime.constantMax) + basta + 2; m.loop = true; }
            public void Renk(Color a, Color b) { var m = p.main; m.startColor = new ParticleSystem.MinMaxGradient(a, b); }
            /// <summary>Ömrünün başında ve sonunda yumuşakça belirir, söner.</summary>
            public void Belir(float pay) { var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, pay), new GradientAlphaKey(1, 1 - pay), new GradientAlphaKey(0, 1) }); c.color = g; }
            public void Suzul(float guc, float siklik) { var n = p.noise; n.enabled = true; n.strength = guc; n.frequency = siklik; n.scrollSpeed = .1f; n.quality = ParticleSystemNoiseQuality.Low; n.octaveCount = 1; }
            /// <summary>Düşen yaprak ya da tüy gibi kendi ekseninde yavaşça döner.</summary>
            public void Don() { var m = p.main; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-.8f, .8f); }
            public void Parla() { var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(.45f, 1), new Keyframe(1, 0))); var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-.2f, .2f); }
        }

        class Kart
        {
            readonly string ad; readonly GameObject kok; readonly CharacterCardStage sahne; readonly Camera kam; readonly Animator an; readonly List<(Transform t, float par, float dr)> katmanlar = new List<(Transform, float, float)>(); readonly List<ParticleSystem> parcalar = new List<ParticleSystem>();
            readonly AnimatorController ac; CardFigure fig; Transform figKok; bool ilk = true, kirpmaz;
            public Transform FigurKok => figKok; public void Kirpmaz() => kirpmaz = true;
            public Kart(string ad, Color zemin)
            {
                this.ad = ad; kok = new GameObject("KartSahnesi_" + ad); sahne = kok.AddComponent<CharacterCardStage>(); an = kok.AddComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                kam = new GameObject("Kamera").AddComponent<Camera>(); kam.transform.SetParent(kok.transform, false); kam.transform.localPosition = new Vector3(0, 0, -10); kam.orthographic = true; kam.orthographicSize = 3.54f; kam.nearClipPlane = .1f; kam.farClipPlane = 20; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = zemin; kam.allowHDR = false; kam.allowMSAA = false; kam.depth = -50;
                string y = $"{Hedef}/AC_Kart_{ad}.controller"; AssetDatabase.DeleteAsset(y); ac = AnimatorController.CreateAnimatorControllerAtPath(y); ac.AddParameter("Kirp", AnimatorControllerParameterType.Trigger); an.runtimeAnimatorController = ac;
            }
            public SpriteRenderer Resim(Transform ust, string doku, int sira, Vector2 yer, float en, Color renk, bool isik = false)
            {
                var r = new GameObject(doku).AddComponent<SpriteRenderer>(); r.transform.SetParent(ust ? ust : kok.transform, false); r.sprite = Doku(doku); r.sortingOrder = sira; r.color = renk; r.transform.localPosition = yer; r.transform.localScale = Vector3.one * (en / r.sprite.rect.width); if (isik) r.sharedMaterial = Isik(doku); return r;
            }
            /// <summary>Katman: kamera süzülmesine göre kayan boş nesne; görseli içinde durur ki animasyon klipleriyle çakışmasın.</summary>
            public void Katman(string isim, SpriteRenderer r, float paralaks, float suruklenme) { var g = new GameObject(isim).transform; g.SetParent(kok.transform, false); r.name = isim; r.transform.SetParent(g, false); katmanlar.Add((g, paralaks, suruklenme)); }
            public void Figur(string doku, string maske, string kapak, float boyPx, float pay, Vector4 kapakAlan, Vector4 yerler, Vector4 miktar, float ekranBoyu, float ayak)
            {
                var s0 = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Sanat}/{doku}.png"); float toplam = boyPx + 2 * pay; var s = Doku(doku, PPU * boyPx / ekranBoyu, new Vector2(.5f, pay / toplam)); Doku(maske); if (kapak != null) Doku(kapak);
                figKok = new GameObject("FigurKok").transform; figKok.SetParent(kok.transform, false); figKok.localPosition = new Vector3(0, ayak); var r = new GameObject("Figur").AddComponent<SpriteRenderer>(); r.transform.SetParent(figKok, false); r.sprite = s; r.sortingOrder = 20; fig = r.gameObject.AddComponent<CardFigure>();
                var m = Varlik($"{Hedef}/M_Figur_{ad}.mat", () => new Material(AssetDatabase.LoadAssetAtPath<Shader>(Sanat + "/KartFigur.shader"))); m.SetTexture("_Maske", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Sanat}/{maske}.png")); if (kapak != null) m.SetTexture("_Kapak", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Sanat}/{kapak}.png")); m.SetVector("_KapakAlan", kapakAlan); m.SetVector("_Yerler", yerler); float ek = ekranBoyu / boyPx; bool cin = ad == "KopruBekcisi"; miktar = new Vector4(miktar.x * NefesKat, miktar.y * BasKat, Mathf.Min(miktar.z * SacKat, (cin ? 11 : EnCokSac) / ek), Mathf.Min(miktar.w * KumasKat, EnCokKumas / ek)); m.SetVector("_Miktar", miktar); EditorUtility.SetDirty(m); r.sharedMaterial = m;
            }
            public void Parcacik(string isim, string doku, bool isik, int sira, System.Action<Parca> ayar)
            {
                var g = new GameObject(isim); g.transform.SetParent(kok.transform, false); var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.playOnAwake = false; m.startSpeed = 0; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.gravityModifier = 0; ayar(new Parca { p = p });
                var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = isik ? Isik(doku) : Duz(doku); r.sortingOrder = sira; r.renderMode = ParticleSystemRenderMode.Billboard; r.maxParticleSize = 1; parcalar.Add(p);
            }
            AnimationClip Klip(string isim, bool dongu, bool basamak, (string yol, System.Type tip, string alan, float[] k)[] e)
            {
                var c = new AnimationClip { name = isim, frameRate = 60 };
                foreach (var x in e)
                {
                    var a = new AnimationCurve(); float kat = x.alan == "egim" ? EgimKat : 1; for (int i = 0; i < x.k.Length; i += 2) a.AddKey(new Keyframe(x.k[i], x.k[i + 1] * kat, 0, 0)); if (basamak) for (int i = 0; i < a.length; i++) { AnimationUtility.SetKeyLeftTangentMode(a, i, AnimationUtility.TangentMode.Constant); AnimationUtility.SetKeyRightTangentMode(a, i, AnimationUtility.TangentMode.Constant); }
                    AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(x.yol, x.tip, x.alan), a);
                }
                if (dongu) { var s = AnimationUtility.GetAnimationClipSettings(c); s.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, s); } AssetDatabase.AddObjectToAsset(c, ac); return c;
            }
            AnimatorStateMachine KatmanEkle(string isim)
            {
                if (ilk) { ilk = false; var l = ac.layers; l[0].name = isim; ac.layers = l; return ac.layers[0].stateMachine; }
                var m = new AnimatorStateMachine { name = isim, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(m, ac); ac.AddLayer(new AnimatorControllerLayer { name = isim, defaultWeight = 1, stateMachine = m }); return m;
            }
            /// <summary>Kendi uzunluğunda dönen ayrı bir Animator katmanı. Uzunluklar birbirinin katı olmadığı için hareket mekanik görünmez.</summary>
            public void Dongu(string isim, float sure, params (string yol, System.Type tip, string alan, float[] k)[] e) { var s = KatmanEkle(isim).AddState(isim); s.motion = Klip(isim, true, false, e); }
            public void Kirp(string f, float yarim, float acil, float bitis)
            {
                var m = KatmanEkle("GozKirpma"); var a = m.AddState("Acik"); a.motion = Klip("Acik", true, true, new[] { (f, typeof(CardFigure), "kapak", new float[] { 0, 0, 1, 0 }) }); m.defaultState = a;
                var k = m.AddState("Kirp"); k.motion = Klip("Kirp", false, true, new[] { (f, typeof(CardFigure), "kapak", new[] { 0, 1, yarim, 2, acil, 1, bitis, 0 }) });
                var t = a.AddTransition(k); t.AddCondition(AnimatorConditionMode.If, 0, "Kirp"); t.hasExitTime = false; t.duration = 0; var d = k.AddTransition(a); d.hasExitTime = true; d.exitTime = 1; d.duration = 0;
            }
            public void Kaydet()
            {
                // karakter ayaklarının üstünde hafifçe salınır, arka plan ağır ağır yaklaşıp uzaklaşır
                Dongu("Salinim", 6.8f, ("FigurKok", typeof(Transform), "localEulerAnglesRaw.z", new[] { 0, -.55f, 3.3f, .6f, 6.8f, -.55f }));
                var uz = kok.transform.Find("Uzak/Uzak"); if (uz) { float o = uz.localScale.x; Dongu("ArkaPlan", 15.1f, ("Uzak/Uzak", typeof(Transform), "m_LocalScale.x", new[] { 0, o, 7.3f, o * 1.06f, 15.1f, o }), ("Uzak/Uzak", typeof(Transform), "m_LocalScale.y", new[] { 0, o, 7.3f, o * 1.06f, 15.1f, o })); }
                UI.Bagla(sahne, "cam", kam, "animator", an, "figure", fig, "figureRoot", figKok); var so = new SerializedObject(sahne);
                var pl = so.FindProperty("particles"); pl.arraySize = parcalar.Count; for (int i = 0; i < parcalar.Count; i++) pl.GetArrayElementAtIndex(i).objectReferenceValue = parcalar[i];
                var kl = so.FindProperty("layers"); kl.arraySize = katmanlar.Count; for (int i = 0; i < katmanlar.Count; i++) { var e = kl.GetArrayElementAtIndex(i); e.FindPropertyRelative("transform").objectReferenceValue = katmanlar[i].t; e.FindPropertyRelative("parallax").floatValue = katmanlar[i].par; e.FindPropertyRelative("drift").floatValue = katmanlar[i].dr; }
                so.FindProperty("blinks").boolValue = !kirpmaz; so.FindProperty("sway").vector2Value = new Vector2(.2f, .1f); so.FindProperty("swaySeconds").floatValue = 13; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(ac); var pre = PrefabUtility.SaveAsPrefabAsset(kok, $"{Hedef}/KartSahnesi_{ad}.prefab"); Object.DestroyImmediate(kok);
                var c = AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"{VNYol.Veri}/Karakterler/{ad}.asset"); c.cardStage = pre.GetComponent<CharacterCardStage>(); EditorUtility.SetDirty(c);
            }
        }
    }
}
