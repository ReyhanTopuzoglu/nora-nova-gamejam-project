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
            case "LetterIntroduction": return Ekle<MektupKoprusu>(s);
            case "IkinciEvrenTanitim": return Ekle<EvrenKoprusu>(s);
            case "LumiLabirent": return Ekle<LabirentKoprusu>(s);
            case "LetheGolu": return Ekle<LetheKoprusu>(s);
            case "HouseFire": return Ekle<YanginKoprusu>(s);
            case "YananEv_BirinciKat": return Ekle<YananEvKoprusu>(s);
            case "Mezarlik": return Ekle<MezarlikKoprusu>(s);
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
    void Update() { if (mektup && mektup.IsFinished) Finished = true; }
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
abstract class YuruyusKoprusu : CutsceneSequence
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
        yazi.fontSize = 36; yazi.alignment = TMPro.TextAlignmentOptions.Center; yazi.color = new Color(.97f, .9f, .8f); Yer(yazi.rectTransform, 96, 1160, 74); yazi.text = Yonerge;
    }
    static void Yer(RectTransform r, float y, float w, float h) { r.anchorMin = r.anchorMax = new Vector2(.5f, 0); r.pivot = new Vector2(.5f, 0); r.anchoredPosition = new Vector2(0, y); r.sizeDelta = new Vector2(w, h); }
    float kalan = -1;
    void Update()
    {
        if (!oyuncu || Finished) return; bool serbest = oyuncu.enabled && oyuncu.ImlecSerbest; var k = UnityEngine.InputSystem.Keyboard.current;
        if (serbest && serbestti && k != null && k.escapeKey.wasPressedThisFrame) { GameManager.Instance.ToMainMenu(); enabled = false; return; }
        serbestti = serbest; yurudu |= (oyuncu.transform.position - ilk).sqrMagnitude > 6; yazi.text = serbest ? "Devam etmek için tıkla. Ana menü için yeniden Esc'e bas." : Yonerge;
        grup.alpha = Mathf.MoveTowards(grup.alpha, serbest || !yurudu ? 1 : 0, Time.unscaledDeltaTime * 2);
        if (Bitti) { if (kalan < 0) kalan = SonBekleme; else if ((kalan -= Time.deltaTime) <= 0) { kalan = 0; Finished = true; } }
    }
    void OnDestroy() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
}

/// <summary>Yanan evin içi: Nora merdivene varınca kirişler düşer ve yol kapanır, ardından hikâye sürer.</summary>
class YananEvKoprusu : YuruyusKoprusu
{
    Nora.YananEv.KirisOlayi kiris;
    protected override string Yonerge => "WASD ile yürü, fareyle bak. Merdivene ulaş.";
    protected override bool Bitti => kiris && kiris.Simdi == Nora.YananEv.KirisOlayi.Durum.Kapandi;
    protected override float SonBekleme => 3.5f;
    protected override void OnBegin() { base.OnBegin(); kiris = FindFirstObjectByType<Nora.YananEv.KirisOlayi>(); if (!kiris) Finished = true; }
    public override bool NeedsPlayer => kiris && !atlandi;
    public override void ActForPlayer() { atlandi = true; var b = kiris.cikisAlani.bounds; oyuncu.Yerlestir(new Vector3(b.center.x, b.min.y + .05f, b.center.z), 0); }
}

/// <summary>Mezarlık: Nora çiçeği Nova'nın mezarına bırakır. Bir süre daha kalınır, sonra oyun biter.</summary>
class MezarlikKoprusu : YuruyusKoprusu
{
    Nora.Mezarlik.MezarCicek cicek; Nora.TerkEv.OyuncuEtkilesimi el;
    protected override string Yonerge => "WASD ile yürü, fareyle bak. Çiçeği bırakmak için mezarın önünde E'ye bas.";
    protected override bool Bitti => cicek && cicek.Bitti;
    protected override float SonBekleme => 7;
    protected override void OnBegin() { base.OnBegin(); cicek = FindFirstObjectByType<Nora.Mezarlik.MezarCicek>(); el = FindFirstObjectByType<Nora.TerkEv.OyuncuEtkilesimi>(); if (!cicek) Finished = true; }
    public override bool NeedsPlayer => cicek && el && !el.KontrolKapali && !atlandi;
    public override void ActForPlayer() { atlandi = true; oyuncu.Yerlestir(cicek.durmaYeri.position, cicek.durmaYeri.eulerAngles.y); cicek.Etkiles(el); }
}
