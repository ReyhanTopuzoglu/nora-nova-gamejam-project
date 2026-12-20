using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nora.TerkEv;
using Nora.YananEv;
using NoraVN;
using NoraVN.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>Oyun testinin 3B ev bölümü: gerçek klavye ve fare girdisiyle anahtar, yapboz, çatı katı, saat ve düşüş. Ev kodları Assembly-CSharp'ta olduğu için test burada durur, VNOyunTesti'ne bağlanır.</summary>
static class NoraEviTesti
{
    [InitializeOnLoadMethod] static void Kaydol() => (VNOyunTesti.EvSenaryosu, VNOyunTesti.MezarSenaryosu) = (Oyna, Mezar);

    static Keyboard kl; static Mouse fr; static OyuncuKontrol oy; static OyuncuEtkilesimi et; static EtkilesimArayuzu ar; static Camera kam; static RenderTexture rt;
    static Vector3 P => oy.transform.position;
    static void K(string ad, bool ok) => VNOyunTesti.Kontrol("3B ev: " + ad, ok);
    static IEnumerator Kare() { int k = Time.frameCount; while (Time.frameCount == k) yield return null; }
    static IEnumerator Bekle(float s) { float t = Time.time + s; while (Time.time < t) yield return null; }
    static IEnumerator Bekle(Func<bool> k, string ad, float s) { float t = Time.realtimeSinceStartup + s; while (!k()) { if (Time.realtimeSinceStartup > t) { K("beklendi: " + ad, false); yield break; } yield return null; } }
    static void Tus(params Key[] k) => InputSystem.QueueStateEvent(kl, new KeyboardState(k));
    static void Fare(Vector2 d) => InputSystem.QueueStateEvent(fr, new MouseState { delta = d });
    static void Imlec(Vector2 p, bool bas) { var s = new MouseState { position = p }; if (bas) s = s.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(fr, s); }
    static IEnumerator Vur(Key k) { Tus(k); yield return Kare(); yield return Kare(); Tus(); yield return Kare(); yield return Kare(); }
    static IEnumerator Git(float x, float z)
    {
        float son = Time.time + 7;
        while (Time.time < son)
        {
            var d = new Vector3(x - P.x, 0, z - P.z); if (d.magnitude < .12f) break; float a = Mathf.DeltaAngle(oy.transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            Fare(new Vector2(Mathf.Clamp(a, -50, 50) * Mathf.Min(1, Time.deltaTime * 9) / oy.hassasiyet, 0)); if (Mathf.Abs(a) > 25) Tus(); else Tus(Key.W); yield return Kare();
        }
        Tus(); Fare(Vector2.zero); yield return Bekle(.25f);
    }
    static IEnumerator Bak(Vector3 h)
    {
        float t = Time.time + 1.1f;
        while (Time.time < t)
        {
            var d = h - kam.transform.position; float yon = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, egim = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            float a = Mathf.DeltaAngle(oy.transform.eulerAngles.y, yon), b = Mathf.DeltaAngle(oy.kameraYuvasi.localEulerAngles.x, egim); Fare(new Vector2(a, -b) * Mathf.Min(1, Time.deltaTime * 7) / oy.hassasiyet); yield return Kare();
        }
        Fare(Vector2.zero); yield return Bekle(.15f);
    }
    static Vector3 Merkez(Component c) => c.GetComponentInChildren<Collider>().bounds.center;
    static T Bul<T>(string ad) where T : Component => GameObject.Find(ad).GetComponent<T>();
    static void Cek(string ad)
    {
        var l = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.gameObject.scene.name is "NoraEvi" or "Mezarlik").ToArray(); foreach (var c in l) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = kam; c.planeDistance = .1f; } Canvas.ForceUpdateCanvases();
        kam.Render(); var eski = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); RenderTexture.active = eski; File.WriteAllBytes(Path.Combine(Path.GetFullPath(Application.dataPath + "/../../Nora-vn-cikti"), "ev3b_" + ad + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(t);
        foreach (var c in l) c.renderMode = RenderMode.ScreenSpaceOverlay;
    }
    static Vector2 Ekran(TabloYapboz y, Vector2 p) => kam.WorldToScreenPoint(y.transform.TransformPoint(new Vector3(p.x, p.y, -.045f)));
    static IEnumerator Surukle(TabloYapboz y, TabloYapboz.Parca p, Vector2 hedef)
    {
        Vector2 a = Ekran(y, p.t.localPosition), b = Ekran(y, hedef); Imlec(a, false); yield return Kare(); yield return Kare(); Imlec(a, true); yield return Kare(); yield return Kare();
        for (int i = 1; i <= 6; i++) { Imlec(Vector2.Lerp(a, b, i / 6f), true); yield return Kare(); } yield return Kare(); Imlec(b, false); yield return Kare(); yield return Kare(); yield return Bekle(.05f);
    }

    /// <summary>Mezarlık: çiçek, oturma, (kayıt varsa gerçek, yoksa sessiz deneme kaydıyla) dua, kalkma. Bölüm bitişini çağıran test izler.</summary>
    static IEnumerator Mezar()
    {
        StoryNode st16() => UnityEngine.Object.FindFirstObjectByType<StoryManager>().Node; void M(string ad, bool ok) => VNOyunTesti.Kontrol("mezarlık: " + ad, ok); MezarlikKoprusu kp = null; yield return Bekle(() => kp = UnityEngine.Object.FindFirstObjectByType<MezarlikKoprusu>(), "mezarlığın açılması", 30); if (!kp) yield break; yield return Bekle(1.5f);
        var ayar = InputSystem.settings; var e1 = ayar.editorInputBehaviorInPlayMode; var e2 = ayar.backgroundBehavior; ayar.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; ayar.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kl = InputSystem.AddDevice<Keyboard>(); fr = InputSystem.AddDevice<Mouse>(); kl.MakeCurrent(); fr.MakeCurrent();
        oy = UnityEngine.Object.FindFirstObjectByType<OyuncuKontrol>(); et = oy.GetComponent<OyuncuEtkilesimi>(); ar = et.arayuz; kam = et.kamera; rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); kam.targetTexture = rt;
        var c = UnityEngine.Object.FindFirstObjectByType<Nora.Mezarlik.MezarCicek>(); var ot = UnityEngine.Object.FindFirstObjectByType<Nora.Mezarlik.MezarOturma>(); M("yeni sürüm: oturma var", ot); oy.Yerlestir(c.durmaYeri.position, c.durmaYeri.eulerAngles.y); yield return Bekle(.3f);
        yield return Bak(c.birakmaYeri.position); M("çiçek bırakma seçeneği görünüyor", ar.GorunenGosterge == "Çiçek bırak"); yield return Vur(Key.E); yield return Bekle(() => c.Bitti, "çiçek", 15); yield return Bekle(.6f); Cek("09_mezar_cicek"); M("çiçekten sonra oturma seçeneği görünüyor", ar.GorunenGosterge == "Mezar başına otur");
        yield return Vur(Key.E); yield return Bekle(() => ot.Oturuyor, "oturma", 5); yield return Bekle(.6f); bool gercek = ot.dua; M(gercek ? "dua seçeneği var" : "dua kaydı gelene kadar dua seçeneği gizli", (ar.GorunenGosterge == "Dua oku") == gercek); Cek("10_mezar_oturma");
        if (!gercek) ot.dua = AudioClip.Create("DenemeDua", 48000 * 4, 1, 48000, false); yield return Bekle(.3f); yield return Vur(Key.E); yield return Bekle(1.2f); M("E ile dua okunuyor", ot.DuaOkunuyor && ot.duaKaynagi.isPlaying); if (gercek) { VNOyunTesti.Duyuldu(ot.duaKaynagi.clip.name); M("duanın yazısı ekranda", ar.GorunenMesaj == st16().playedInScene[0].lines[0].text); } Cek("11_mezar_dua"); yield return Bekle(() => !ot.DuaOkunuyor, "duanın bitmesi", 40);
        yield return Bekle(6); M("otururken oyun bitmiyor", kp && !kp.Finished && ot.Oturuyor); yield return Vur(Key.F); yield return Bekle(2.6f); M("F ile ayağa kalkılıyor", !ot.Oturuyor && !et.KontrolKapali);
        InputSystem.RemoveDevice(kl); InputSystem.RemoveDevice(fr); ayar.editorInputBehaviorInPlayMode = e1; ayar.backgroundBehavior = e2; kam.targetTexture = null; yield return Bekle(() => !kp || kp.Finished, "kalkınca sahnenin bitmesi", 12);
    }

    static IEnumerator Oyna()
    {
        var gm = GameManager.Instance; var st = UnityEngine.Object.FindFirstObjectByType<StoryManager>(); var cp = UnityEngine.Object.FindFirstObjectByType<CutscenePlayer>(FindObjectsInactive.Include); var d = st.Node; int puan = gm.Stats.Total(gm.Config); StoryNode D(string id) => d.playedInScene.First(n => n.id == id);
        yield return Bekle(() => SceneManager.GetSceneByName("NoraEvi").isLoaded && UnityEngine.Object.FindFirstObjectByType<NoraEviKoprusu>(), "evin açılması", 30); var kp = UnityEngine.Object.FindFirstObjectByType<NoraEviKoprusu>(); if (!kp) yield break;
        var calan = new List<string>(); void Dinle(AudioClip c) => calan.Add(c.name); if (gm.Audio.Voice) calan.Add(gm.Audio.Voice.name); gm.Audio.VoiceStarted += Dinle; var ayar = InputSystem.settings; var e1 = ayar.editorInputBehaviorInPlayMode; var e2 = ayar.backgroundBehavior;
        ayar.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; ayar.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; kl = InputSystem.AddDevice<Keyboard>(); fr = InputSystem.AddDevice<Mouse>(); kl.MakeCurrent(); fr.MakeCurrent();
        oy = UnityEngine.Object.FindFirstObjectByType<OyuncuKontrol>(); et = oy.GetComponent<OyuncuEtkilesimi>(); ar = et.arayuz; kam = et.kamera; rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); kam.targetTexture = rt;
        IEnumerator Sus(string ad) { yield return Bekle(() => !kp.Konusuyor, "konuşmanın bitmesi: " + ad, 25); }
        var an = UnityEngine.Object.FindFirstObjectByType<Anahtar>(); var oda = Bul<Kapi>("OdaKapisi"); var tab = UnityEngine.Object.FindFirstObjectByType<TabloYapboz>(); var ust = Bul<Kapi>("CatiKapisi"); var sd = UnityEngine.Object.FindFirstObjectByType<SaatVeDusus>();

        // koridor
        yield return Bekle(() => ar.GorunenMesaj == D("00a_EvKoridor").lines[0].text, "ilk anlatım", 8); yield return Bekle(.8f); Cek("01_giris"); K("ilk cümle görünüyor ve sesi çalıyor", gm.Audio.VoicePlaying && gm.Audio.Voice == D("00a_EvKoridor").lines[0].voice); K("oyuncu zeminde, 3B çizim ayarı açık", oy.Yerde && QualitySettings.renderPipeline && QualitySettings.renderPipeline.name == "YananEv_URP");
        yield return Git(1.0f, 2.1f); yield return Bak(Merkez(oda.kanat)); yield return Vur(Key.E); yield return Bekle(.3f); K("oda kapısı anahtarsız açılmıyor", ar.GorunenMesaj == "Kapı kilitli. Bir anahtar gerekiyor." && !oda.Acik); yield return Sus("giriş");
        yield return Git(.85f, 1.02f); yield return Bak(an.model.position); Cek("02_anahtar"); yield return Vur(Key.E); yield return Bekle(1); K("anahtar alınıyor, cümlesi sesli", an.Alindi && ar.GorunenMesaj == an.mesaj && gm.Audio.VoicePlaying); yield return Sus("anahtar");
        yield return Git(1.05f, 2.1f); yield return Bak(Merkez(oda.kanat)); yield return Vur(Key.E); yield return Bekle(() => oda.Acik, "oda kapısı", 9); yield return Git(-.1f, 2.15f); yield return Git(-1.6f, 2.2f); yield return Bekle(.3f); K("oda kapısı açılıyor, oda anlatımı başlıyor", ar.GorunenMesaj == D("00b_TabloOdasi").lines[0].text && gm.Audio.VoicePlaying); Cek("03_oda"); yield return Sus("oda");
        // yapboz
        yield return Git(-2.53f, 2.9f); yield return Bak(tab.transform.position); yield return Vur(Key.E); yield return Bekle(1.5f); K("tabloya bakınca Nora konuşuyor", ar.GorunenMesaj == tab.ilkMesaj && gm.Audio.VoicePlaying); yield return Sus("tablo"); Cek("04_yapboz");
        foreach (var p in tab.parcalar) yield return Surukle(tab, p, p.ev + new Vector2(.03f, -.03f)); K($"yapboz fareyle tamamlanıyor ({tab.Oturan}/12)", tab.Cozuldu); if (!tab.Cozuldu) yield break; yield return Bekle(1.2f); Cek("05_yapboz_bitti"); yield return Bekle(() => ust.kilitsiz, "çatı kapısının kilidi", 8); yield return Bekle(.5f); yield return Sus("yapboz sonu");
        // merdiven ve çatı katı
        yield return Git(-1.6f, 2.2f); yield return Git(-.1f, 2.15f); yield return Git(1.4f, 2.4f); yield return Git(3.1f, 3.6f); yield return Git(3.1f, 5.6f); yield return Git(3f, 7.75f); yield return Git(1.75f, 7.77f); yield return Bak(Merkez(ust.kanat)); yield return Vur(Key.E); yield return Bekle(() => ust.Acik, "çatı kapısı", 7);
        yield return Git(.2f, 7.8f); yield return Bekle(.4f); K("çatı katına çıkılıyor, anlatımı sesli", P.y > 2.4f && ar.GorunenMesaj == D("00c_CatiKati").lines[0].text && gm.Audio.VoicePlaying); yield return Git(-1.7f, 7.8f); yield return Bak(sd.saat.position); Cek("06_cati"); yield return Sus("çatı");
        // saat ve düşüş
        yield return Git(-1.8f, 8.75f); yield return Bak(sd.saat.position); yield return Vur(Key.E); yield return Bekle(() => sd.Simdi >= SaatVeDusus.Asama.Elde, "saatin alınması", 3); var gorunen = new List<string>(); bool foto = false; float son = Time.time + 40;
        while (sd && sd.Simdi < SaatVeDusus.Asama.Gicirdiyor && Time.time < son) { var m = ar.GorunenMesaj; if (m != null && !gorunen.Contains(m)) gorunen.Add(m); if (gorunen.Count == 4 && !foto) { foto = true; yield return Bekle(.8f); Cek("07_saat"); } yield return null; }
        K($"saat elindeyken dört cümle geçiyor ({gorunen.Count})", gorunen.SequenceEqual(D("00c1_SaatiAlma").lines.Skip(1).Select(l => l.text))); yield return Bekle(() => !sd || sd.Simdi >= SaatVeDusus.Asama.Dusuyor, "kırılma", 5); yield return Bekle(.7f); if (sd) Cek("08_dusus");
        yield return Bekle(() => st.Node != d && !cp.IsPlaying, "düşüşten sonra hikâye", 15); gm.Audio.VoiceStarted -= Dinle; InputSystem.RemoveDevice(kl); InputSystem.RemoveDevice(fr); ayar.editorInputBehaviorInPlayMode = e1; ayar.backgroundBehavior = e2;
        K("düşüşten sonra köprü geliyor, ev kapanıyor", st.Node.id.StartsWith("01") && SceneManager.sceneCount == 1); K("2B çizim ayarı geri geldi, imleç serbest", QualitySettings.renderPipeline.name == "UniversalRP" && Cursor.visible); K("yapboz puanı bir kez verildi", gm.Stats.Total(gm.Config) == puan + 2 && gm.Save.Current.completedMinigames.Count(x => x == "TabloBulmacasi") == 1);
        var bek = d.playedInScene.SelectMany(n => n.lines).Where(l => l.voice).Select(l => l.voice.name).Concat(new[] { "VO_00a_EvKoridor_G01_NoraIc", "VO_00b_TabloOdasi_G01_NoraIc" }).ToArray(); var yok = bek.Where(b => !calan.Contains(b)).ToArray(); K($"evdeki bütün sesler çaldı ({bek.Length - yok.Length}/{bek.Length}) {string.Join(", ", yok)}", yok.Length == 0);
    }
}
