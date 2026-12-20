using NoraDili;
using NoraVN;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Kendi bitişini bildirmeyen hazır sahnelerin ne zaman bittiğini görsel romana bildirir. Sahne dosyalarını değiştirmez.
/// Bu sahnelerin kodları ayrı bir derlemede (Assembly-CSharp) olduğu için köprü NoraVN klasörünün dışında durur.
/// </summary>
static class HazirSahneKoprusu
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Kaydol() => CutscenePlayer.FindSequence = Bul;

    static CutsceneSequence Bul(Scene s)
    {
        switch (s.name)
        {
            case "PocketWatchPrototype": return Ekle<CepSaatiKoprusu>(s);
            case "LetterIntroduction": { var gizli = Object.FindFirstObjectByType<Nora.Letter.PixelGlyphText>(); if (gizli) gizli.HiddenText = Dil.T(gizli.HiddenText); var h = Object.FindFirstObjectByType<StoryManager>(); return h && h.Node && h.Node.playedInScene.Count > 0 ? Ekle<MektupTamamlaKoprusu>(s) : (CutsceneSequence)Ekle<MektupKoprusu>(s); }
            case "IkinciEvrenTanitim": return Ekle<EvrenKoprusu>(s);
            case "LumiLabirent": return Ekle<LabirentKoprusu>(s);
            case "LetheGolu": return Ekle<LetheKoprusu>(s);
            case "HouseFire": return Ekle<YanginKoprusu>(s);
            case "YananEv_BirinciKat": return Ekle<YananEvKoprusu>(s);
            case "Mezarlik": return Ekle<MezarlikKoprusu>(s);
            case "NoraEvi": return Ekle<NoraEviKoprusu>(s);
            default: return null;
        }
    }
    static T Ekle<T>(Scene s) where T : CutsceneSequence { var g = new GameObject(typeof(T).Name); SceneManager.MoveGameObjectToScene(g, s); return g.AddComponent<T>(); }
}

/// <summary>Oyuncu saate tıklarsa hemen, tıklamazsa birkaç saniye sonra saate yaklaşılır. Yakından bakış bitince Devam çıkar.</summary>
class CepSaatiKoprusu : CutsceneSequence
{
    const float KendiligindenYaklas = 3.5f;
    PocketWatch.ClockInspectSequence saat; bool basladi; float sure;
    public override bool WaitForPlayer => true;
    protected override void OnBegin() { saat = FindFirstObjectByType<PocketWatch.ClockInspectSequence>(); if (!saat) Finished = true; }
    void Update()
    {
        if (!saat || Finished) return; sure += Time.deltaTime;
        if (saat.IsInspecting) basladi = true; else if (basladi) Finished = true; else if (sure > KendiligindenYaklas) saat.BeginInspect();
    }
}

/// <summary>Zarf gelir, oyuncu mühre tıklar, mektup açılır. Mektup okunsun diye Devam düğmesi beklenir.</summary>
class MektupKoprusu : CutsceneSequence
{
    Nora.Letter.LetterSequence mektup;
    public override bool WaitForPlayer => true;
    public override bool NeedsPlayer => mektup && mektup.CanOpen;
    public override void ActForPlayer() { if (NeedsPlayer) mektup.sealTarget.SimulateClick(); }
    protected override void OnBegin() { mektup = FindFirstObjectByType<Nora.Letter.LetterSequence>(); if (mektup) mektup.Play(); else Finished = true; }
    bool okundu;
    void Update()
    {
        if (!mektup) return; if (!okundu && mektup.IsOpening && mektup.OpeningTime >= YaziBaslangici) { okundu = true; var s = FindFirstObjectByType<StoryManager>(); if (s && s.Node) GameManager.Instance.Audio.PlayVoice(s.Node.cutsceneVoice); }
        if (mektup.IsFinished) Finished = true;
    }
    /// <summary>Mürekkep yazının belirmeye başladığı an; ses onunla birlikte başlar.</summary>
    float YaziBaslangici { get { foreach (var c in mektup.opening) if (c != null && c.step is Nora.Letter.InkTextReveal) return c.start; return 0; } }
}

/// <summary>
/// İlk mektup yeniden ekranda, açık ve yarım hâliyle. Dağılan kareler yerine döner, silinen kısım sesiyle birlikte harf harf yazılır.
/// Yazılacak cümleler düğümün 'Played In Scene' listesinden gelir. Mektup sahnesi ve parşömen değişmez.
/// </summary>
class MektupTamamlaKoprusu : CutsceneSequence
{
    const float Bekleme = 2.4f, Toparlanma = 2.2f, HarfSuresi = .055f, Ara = .9f;
    Nora.Letter.LetterSequence mektup; Nora.Letter.InkTextReveal alt; Nora.Letter.PixelGlyphText kareler;
    public override bool WaitForPlayer => true;
    /// <summary>Yazılan metnin ilerlemesi (0..1) ve kendisi (testler okur).</summary>
    public float Ilerleme => alt ? alt.CurrentProgress : 0; public string Metin => alt ? alt.GetComponent<TMPro.TMP_Text>().text : "";
    void Awake()
    {
        mektup = FindFirstObjectByType<Nora.Letter.LetterSequence>(); kareler = FindFirstObjectByType<Nora.Letter.PixelGlyphText>(); if (!mektup || !kareler) return;
        mektup.SetClocks(mektup.ArrivalLength, mektup.OpeningLength + 1);   // karartma açılınca mektup zaten açık durur
    }
    protected override void OnBegin() { if (mektup && kareler) StartCoroutine(Yaz()); else Finished = true; }
    System.Collections.IEnumerator Yaz()
    {
        var satirlar = new System.Collections.Generic.List<StoryLine>(); foreach (var n in FindFirstObjectByType<StoryManager>().Node.playedInScene) satirlar.AddRange(n.lines);
        yield return new WaitForSeconds(Bekleme); mektup.enabled = false; kareler.SelfAnimate = true;
        var ust = FindFirstObjectByType<Nora.Letter.InkTextReveal>(); alt = Instantiate(ust, ust.transform.parent); alt.name = "TamamlananMesaj"; var t = alt.GetComponent<TMPro.TMP_Text>(); var r = (RectTransform)alt.transform; r.sizeDelta = new Vector2(4.35f, 2.05f); r.anchoredPosition = new Vector2(.1f, -.80f);   // ilk metnin hemen altı, parşömenin boş kalan yeri; yazı boyu ilk metinle aynı
        t.textWrappingMode = TMPro.TextWrappingModes.Normal;
        int[] son = new int[satirlar.Count]; var b = new System.Text.StringBuilder(); for (int i = 0; i < son.Length; i++) { if (i > 0) b.Append('\n'); b.Append(Dil.T(satirlar[i].text).Trim('"')); son[i] = b.Length; } t.text = b.ToString(); alt.SetProgress(0);
        var kalem = FindFirstObjectByType<Nora.Letter.Audio.LetterAudioDirector>(); if (kalem) kalem.ink = alt;   // mevcut kalem sesi devamı da yazar
        for (float g = 0; g < Toparlanma; g += Time.deltaTime) { float k = g / Toparlanma; kareler.Corruption = 1 - .8f * Mathf.SmoothStep(0, 1, k); kareler.Reveal = 1 - Mathf.InverseLerp(.45f, 1, k); yield return null; } kareler.Reveal = 0;   // kareler toplanırken söner, yerlerine mürekkep gelir
        float bas = 0; var ses = GameManager.Instance.Audio;
        for (int i = 0; i < son.Length; i++)
        {
            var k = satirlar[i].voice; ses.PlayVoice(k); float sure = k ? k.length : (son[i] - (i > 0 ? son[i - 1] : 0)) * HarfSuresi, hedef = i == son.Length - 1 ? 1 : (float)son[i] / b.Length;
            for (float g = 0; g < sure; g += Time.deltaTime) { alt.SetProgress(Mathf.Lerp(bas, hedef, g / (sure * .94f))); yield return null; } bas = hedef; alt.SetProgress(bas); yield return new WaitForSeconds(Ara);
        }
        Finished = true;
    }
}

/// <summary>Tanıtım baştan sona oynar ve hikâye kendiliğinden sürer.</summary>
class EvrenKoprusu : CutsceneSequence
{
    IkinciEvren.EvrenSekans evren;
    protected override void OnBegin() { evren = FindFirstObjectByType<IkinciEvren.EvrenSekans>(); if (evren) evren.Play(); else Finished = true; }
    void Update() { if (evren && evren.CurrentTime >= evren.Length) Finished = true; }
}

/// <summary>Labirent baştan sona oynanır; Lumi'nin evine varınca hikâye kendiliğinden sürer. Duraklatma ekranındaki çıkış ana menüye döner.</summary>
class LabirentKoprusu : CutsceneSequence
{
    LumiLabirent.OyunYoneticisi oyun; bool atlandi;
    void Awake()
    {
        oyun = FindFirstObjectByType<LumiLabirent.OyunYoneticisi>(); if (!oyun) return; var g = GameManager.Instance;
        oyun.HikayeyeBagla(g.ToMainMenu, g.Save.Settings.effects);
        Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(1);   // Renderer2D_Labirent: nesneler y eksenine göre sıralanır
    }
    protected override void OnBegin() { if (!oyun) Finished = true; }
    void Update() { if (oyun && oyun.Durum == LumiLabirent.OyunDurumu.Bitis) Finished = true; }

    // Testler labirenti yürümeden geçer. Labirentin kendi klavye testi çalışıyorsa karışılmaz.
    public override bool NeedsPlayer => oyun && !atlandi && !LumiLabirent.OtomatikTest.Calisiyor;
    public override void ActForPlayer() { if (NeedsPlayer) { atlandi = true; oyun.TestIcinAtla(); } }
}

/// <summary>Hafıza eşleştirme ve taşlardan atlama. Nora geçide varınca hikâye sürer; Esc ana menüye döner.</summary>
class LetheKoprusu : CutsceneSequence
{
    void Awake()
    {
        var y = LetheGolu.LetheYoneticisi.Ornek; if (!y) return; y.gecis.sonrakiSahne = ""; y.gecis.bolumBitti.AddListener(() => Finished = true); LetheGolu.LetheYoneticisi.CikisIstendi = GameManager.Instance.ToMainMenu;
        Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(1);   // labirentle aynı: nesneler y eksenine göre sıralanır
    }
    protected override void OnBegin()
    {
        if (!LetheGolu.LetheYoneticisi.Ornek) { Finished = true; return; }
        su = gameObject.AddComponent<AudioSource>(); su.clip = GameManager.Instance.Audio.Ambience; su.loop = true; su.volume = 0; su.spatialBlend = 0; su.Play();   // düğümün ortam sesi hazır sahnede susar, gölün suyu burada sürer
    }
    AudioSource su; void Update() { if (su) su.volume = Mathf.MoveTowards(su.volume, GameManager.Instance.Save.Settings.effects * .6f, Time.unscaledDeltaTime * .5f); }
    void OnDestroy() => LetheGolu.LetheYoneticisi.CikisIstendi = null;
}

/// <summary>Yanan ev dışarıdan izlenir, sonra seçenekler kendiliğinden gelir.</summary>
class YanginKoprusu : CutsceneSequence
{
    const float Sure = 22; float t; bool basladi;
    protected override void OnBegin() => basladi = true;
    void Update() { if (basladi && (t += Time.deltaTime) > Sure) Finished = true; }
}

/// <summary>Birinci şahıs 3B sahnelerin ortak yanı: kısa yönerge, Esc ile durma ve ana menüye dönme, bitince imleci geri verme.</summary>
public abstract class YuruyusKoprusu : CutsceneSequence
{
    protected Nora.YananEv.OyuncuKontrol oyuncu; TMPro.TMP_Text yazi; CanvasGroup grup; Vector3 ilk; bool serbestti, yurudu; protected bool atlandi;
    protected abstract string Yonerge { get; }
    protected abstract bool Bitti { get; }
    protected abstract float SonBekleme { get; }
    protected override void OnBegin()
    {
        oyuncu = FindFirstObjectByType<Nora.YananEv.OyuncuKontrol>(); if (!oyuncu) { Finished = true; return; } ilk = oyuncu.transform.position;
        var g = new GameObject("Yonerge", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(CanvasGroup)); g.transform.SetParent(transform); var c = g.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 40;
        var o = g.GetComponent<UnityEngine.UI.CanvasScaler>(); o.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; o.referenceResolution = new Vector2(1920, 1080); grup = g.GetComponent<CanvasGroup>(); grup.alpha = 0; grup.blocksRaycasts = false;
        var serit = new GameObject("Serit", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>(); serit.transform.SetParent(g.transform, false); serit.color = new Color(.09f, .06f, .14f, .62f); Yer(serit.rectTransform, 96, 1180, 74);
        yazi = new GameObject("Yazi", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>(); yazi.transform.SetParent(g.transform, false); foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t != yazi && t.font) { yazi.font = t.font; break; }
        yazi.fontSize = 36; yazi.alignment = TMPro.TextAlignmentOptions.Center; yazi.color = new Color(.97f, .9f, .8f); Yer(yazi.rectTransform, 96, 1160, 74); yazi.text = Dil.T(Yonerge);
    }
    static void Yer(RectTransform r, float y, float w, float h) { r.anchorMin = r.anchorMax = new Vector2(.5f, 0); r.pivot = new Vector2(.5f, 0); r.anchoredPosition = new Vector2(0, y); r.sizeDelta = new Vector2(w, h); }
    float kalan = -1;
    void Update()
    {
        if (!oyuncu || Finished) return; bool serbest = oyuncu.enabled && oyuncu.ImlecSerbest; var k = UnityEngine.InputSystem.Keyboard.current;
        if (serbest && serbestti && k != null && k.escapeKey.wasPressedThisFrame) { GameManager.Instance.ToMainMenu(); enabled = false; return; }
        serbestti = serbest; yurudu |= (oyuncu.transform.position - ilk).sqrMagnitude > 6; yazi.text = Dil.T(serbest ? "Devam etmek için tıkla. Ana menü için yeniden Esc'e bas." : Yonerge);
        grup.alpha = Mathf.MoveTowards(grup.alpha, serbest || !yurudu ? 1 : 0, Time.unscaledDeltaTime * 2);
        if (Bitti) { if (kalan < 0) kalan = SonBekleme; else if ((kalan -= Time.deltaTime) <= 0) { kalan = 0; Finished = true; } }
    }
    void OnDestroy() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
}

/// <summary>
/// Yanan evin içi: Nora'nın 10 saniyelik nefes süresi var. Merdivene varınca kirişler düşer ve yol kapanır; süre dolunca Nora
/// kapıya dönüp evden çıkar, ekran kararır ve hikâye sürer (iç ses cümlesi düğümün ilk satırıdır). Sayaç, ekran açıldıktan sonra başlar.
/// </summary>
class YananEvKoprusu : YuruyusKoprusu
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Yonet() => Nora.YananEv.NefesSuresi.DisaridanYonetilir = true;
    Nora.YananEv.KirisOlayi kiris; Nora.YananEv.NefesSuresi nefes;
    protected override string Yonerge => "WASD ile yürü, fareyle bak. Merdivene ulaş.";
    protected override bool Bitti => nefes ? nefes.Simdi == Nora.YananEv.NefesSuresi.Durum.Bitti : kiris && kiris.Simdi == Nora.YananEv.KirisOlayi.Durum.Kapandi;
    protected override float SonBekleme => nefes ? .2f : 3.5f;
    protected override void OnBegin() { base.OnBegin(); kiris = FindFirstObjectByType<Nora.YananEv.KirisOlayi>(); nefes = FindFirstObjectByType<Nora.YananEv.NefesSuresi>(); if (!kiris) Finished = true; else if (nefes) nefes.Baslat(); }
    public override bool NeedsPlayer => kiris && !atlandi;
    public override void ActForPlayer() { atlandi = true; var b = kiris.cikisAlani.bounds; oyuncu.Yerlestir(new Vector3(b.center.x, b.min.y + .05f, b.center.z), 0); }
}

/// <summary>
/// Mezarlık: Nora çiçeği Nova'nın mezarına bırakır, isterse mezarın başına oturur ve dua okur. Oturmuşken sahne bitmez; kalkınca ya da hiç oturmadan bir süre kalınca oyun biter.
/// Duanın metni ve sesi, düğümün 'Played In Scene' listesindeki sesli ilk satırdır. O satır yoksa "Dua oku" görünmez.
/// </summary>
public class MezarlikKoprusu : YuruyusKoprusu
{
    const float OturmadanKalma = 25;
    Nora.Mezarlik.MezarCicek cicek; Nora.Mezarlik.MezarOturma oturma; Nora.TerkEv.OyuncuEtkilesimi el; StoryLine dua; bool kalkti, okunuyordu; float gecen;
    protected override string Yonerge => "WASD ile yürü, fareyle bak. Çiçeği bırakmak için mezarın önünde E'ye bas.";
    protected override bool Bitti => cicek && cicek.Bitti && !el.KontrolKapali && (kalkti || gecen > OturmadanKalma);
    protected override float SonBekleme => 5;
    protected override void OnBegin()
    {
        base.OnBegin(); cicek = FindFirstObjectByType<Nora.Mezarlik.MezarCicek>(); oturma = FindFirstObjectByType<Nora.Mezarlik.MezarOturma>(); el = FindFirstObjectByType<Nora.TerkEv.OyuncuEtkilesimi>(); if (!cicek || !el) { Finished = true; return; } if (!oturma) return;
        oturma.kalkti.AddListener(() => kalkti = true); var h = FindFirstObjectByType<StoryManager>(); if (h && h.Node) foreach (var n in h.Node.playedInScene) if (dua == null) dua = n.lines.Find(l => l.voice);
        if (dua != null && el.arayuz.mesajYazi) { var y = el.arayuz.mesajYazi; var k = (RectTransform)el.arayuz.mesaj.transform; k.sizeDelta = y.rectTransform.sizeDelta = new Vector2(1500, 150); y.horizontalOverflow = HorizontalWrapMode.Wrap; var z = new GameObject("Zemin", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>(); z.transform.SetParent(k, false); z.transform.SetAsFirstSibling(); z.color = new Color(.09f, .06f, .05f, .6f); z.raycastTarget = false; z.rectTransform.anchorMin = Vector2.zero; z.rectTransform.anchorMax = Vector2.one; z.rectTransform.offsetMin = z.rectTransform.offsetMax = Vector2.zero; }
        if (dua != null) { oturma.dua = dua.voice; oturma.duaSesi = GameManager.Instance.Save.Settings.voice; }
    }
    void LateUpdate()
    {
        if (!cicek || !cicek.Bitti || !el) return; if (!el.KontrolKapali) gecen += Time.deltaTime; bool simdi = oturma && oturma.DuaOkunuyor;
        if (dua != null && simdi != okunuyordu) el.arayuz.Mesaj(simdi ? dua.text : "", simdi ? dua.voice.length + .5f : 0); okunuyordu = simdi;
    }
    public override bool NeedsPlayer => cicek && el && !el.KontrolKapali && !atlandi;
    public override void ActForPlayer() { atlandi = true; oyuncu.Yerlestir(cicek.durmaYeri.position, cicek.durmaYeri.eulerAngles.y); cicek.Etkiles(el); }
}

/// <summary>
/// Eski ev (3B): Nora anahtarı bulur, tablo odasına girer, yapbozu tamamlar, çatı katına çıkar, saati alır ve düşer. Sahne dosyası değişmez.
/// Görünen cümleler ve sesler hikâye düğümlerinden (StoryNode.playedInScene) okunur; yapbozun puanı ve mini oyun kayıtları ev bitince verilir.
/// </summary>
public class NoraEviKoprusu : YuruyusKoprusu
{
    const float IpucuSuresi = 60;
    Nora.TerkEv.OyuncuEtkilesimi el; Nora.TerkEv.EtkilesimArayuzu ekran; Nora.TerkEv.Anahtar anahtar; Nora.TerkEv.TabloYapboz tablo; Nora.TerkEv.SaatVeDusus saat; StoryNode dugum; AudioManager ses; SearchRoomSettings koridor; bool dustu, odada, ipucu; float gecen;
    readonly System.Collections.Generic.Dictionary<string, AudioClip> sesler = new System.Collections.Generic.Dictionary<string, AudioClip>(); readonly System.Collections.Generic.Queue<StoryLine> sira = new System.Collections.Generic.Queue<StoryLine>();
    string son, konusulan; UnityEngine.UI.Image zemin;
    protected override string Yonerge => "WASD ile yürü, fareyle bak. E ile bak, al ve kapıları aç.";
    protected override bool Bitti => dustu;
    protected override float SonBekleme => 0;
    /// <summary>Sırada bekleyen ya da sürmekte olan konuşma var (testler bekler).</summary>
    public bool Konusuyor => sira.Count > 0 || (ses && ses.VoicePlaying);

    StoryNode D(string id) => dugum.playedInScene.Find(n => n && n.id == id);
    static string Cumle(string metin) => metin.StartsWith("Nora: ") ? metin.Substring(6) : metin;
    protected override void OnBegin()
    {
        base.OnBegin(); var h = FindFirstObjectByType<StoryManager>(); dugum = h ? h.Node : null; ses = GameManager.Instance.Audio; el = FindFirstObjectByType<Nora.TerkEv.OyuncuEtkilesimi>(); anahtar = FindFirstObjectByType<Nora.TerkEv.Anahtar>(); tablo = FindFirstObjectByType<Nora.TerkEv.TabloYapboz>(); saat = FindFirstObjectByType<Nora.TerkEv.SaatVeDusus>();
        if (Finished || !dugum || !el || !anahtar || !tablo || !saat || dugum.playedInScene.Count == 0) { Finished = true; return; } ekran = el.arayuz;
        // uzun anlatım cümleleri alt ortada iki satıra kadar sarılır
        var y = ekran.mesajYazi; var k = (RectTransform)ekran.mesaj.transform; k.anchoredPosition = new Vector2(0, 255); k.sizeDelta = y.rectTransform.sizeDelta = new Vector2(1500, 150); y.horizontalOverflow = HorizontalWrapMode.Wrap;
        zemin = new GameObject("Zemin", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>(); zemin.transform.SetParent(k, false); zemin.transform.SetAsFirstSibling(); zemin.color = new Color(.09f, .06f, .05f, .6f); zemin.raycastTarget = false;   // açık renkli duvarda yazı okunsun

        foreach (var n in dugum.playedInScene) foreach (var l in n.lines) if (l.voice) sesler[l.text] = l.voice;
        koridor = D("00a_EvKoridor").minigame.settings as SearchRoomSettings; var nokta = koridor.hotspots.Find(x => x.kind == HotspotKind.Anahtar); anahtar.mesaj = Cumle(nokta.message); sesler[anahtar.mesaj] = nokta.voice;
        var oda = D("00b_TabloOdasi"); var yapboz = (JigsawSettings)oda.minigame.settings; tablo.ilkMesaj = oda.lines[1].text; tablo.bitisMesaji = Cumle(yapboz.solvedMessage); sesler[tablo.bitisMesaji] = yapboz.solvedVoice; tablo.tamamlandi.AddListener(() => Sirala(D("00b1_Merdiven").lines));
        foreach (var b in FindObjectsByType<Nora.TerkEv.BolgeYazisi>(FindObjectsSortMode.None)) b.metin = D("00c_CatiKati").lines[0].text;
        // saat eldeyken söylenenler: ilk satır (Nora'nın saati alması) oyuncunun kendi hareketi olduğu için yazılmaz
        var soz = D("00c1_SaatiAlma").lines.FindAll(l => l.voice); saat.sozler = soz.ConvertAll(l => l.text).ToArray(); float en = 0; foreach (var l in soz) en = Mathf.Max(en, l.voice.length); saat.sozSuresi = en + .6f; saat.sonrakiSahne = ""; saat.bitti.AddListener(Bitir);
        Sirala(D("00a_EvKoridor").lines);
    }
    void Sirala(System.Collections.Generic.IEnumerable<StoryLine> l) { foreach (var x in l) sira.Enqueue(x); }
    void Soyle(string metin, AudioClip klip) { ses.PlayVoice(klip); konusulan = metin; son = metin; ekran.Mesaj(metin, klip ? klip.length + .5f : 3); }
    void LateUpdate()
    {
        if (!ekran || Finished || dustu) return; var m = ekran.GorunenMesaj;
        if (m != null) { var y = ekran.mesajYazi; zemin.rectTransform.sizeDelta = new Vector2(Mathf.Min(1500, y.preferredWidth) + 80, y.preferredHeight + 26); }
        if (m != son)
        {
            son = m;
            if (m != null && sesler.TryGetValue(m, out var klip))
            {   // sahnenin kendi gösterdiği cümle: sesi onunla başlar, bekleyen eski cümleler düşer
                sira.Clear(); Soyle(m, klip); if (m == tablo.ilkMesaj) sira.Enqueue(D("00b_TabloOdasi").lines[2]);
            }
            else if (m == null && ses.VoicePlaying && konusulan != null) { son = konusulan; ekran.Mesaj(konusulan, Mathf.Max(.5f, ses.Voice.length - ses.VoiceTime + .3f)); }   // kısa bir uyarı araya girdiyse konuşulan cümle geri gelir
        }
        var p = oyuncu.transform.position; if (!odada && p.x < -.4f && p.y < 1 && p.z > .6f && p.z < 4.4f) { odada = true; sira.Clear(); sira.Enqueue(D("00b_TabloOdasi").lines[0]); }
        if (sira.Count > 0 && !ses.VoicePlaying && ekran.GorunenMesaj == null) { var l = sira.Dequeue(); Soyle(l.text, l.voice); }
        if (!ipucu && !anahtar.Alindi && (gecen += Time.deltaTime) > IpucuSuresi && !Konusuyor && ekran.GorunenMesaj == null) { ipucu = true; ekran.Mesaj(koridor.hintMessage, 4); }
    }
    void Bitir()
    {
        var g = GameManager.Instance; var biten = g.Save.Current.completedMinigames; dustu = true;
        foreach (var n in dugum.playedInScene) if (n.minigame && !biten.Contains(n.minigame.id)) { biten.Add(n.minigame.id); g.Stats.Apply(n.minigame.rewards); }
    }
}
