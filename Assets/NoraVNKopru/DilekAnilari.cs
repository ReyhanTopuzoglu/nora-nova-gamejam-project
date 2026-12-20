using System;
using System.Collections;
using System.Collections.Generic;
using DilekAgaci;
using NoraDili;
using NoraVN;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Dilek Ağacı'nda tıklanan kurdeleler. Oyuncu istediği anılara bakar; yıldızlı ana kurdeleye dokununca o kurdele dalından kurtulur ve hikâye sürer.
/// Anılar DilekAgaci sahnesindeki "DilekAnilari" nesnesinden düzenlenir: videosu olan video oynatır, olmayan yazı penceresi açar.
/// </summary>
public class DilekAnilari : CutsceneSequence
{
    [Serializable] public class Ani
    {
        public string title; [TextArea(2, 5)] public string text;
        [Tooltip("Doluysa yazı yerine bu video oynar.")] public VideoClip video;
        [Tooltip("Anıyı taşıyan kurdele.")] public AgacKurdele kurdele;
        public Button isaret; [NonSerialized] public bool acildi;
    }
    public List<Ani> anilar = new List<Ani>();
    public AgacSekans sekans; public Camera kamera; public Canvas tuval; public CanvasGroup isaretler;
    public Button anaIsaret, kapat; public GameObject pencere; public TMP_Text baslik, metin; public AudioSource ses;

    public override bool WaitForPlayer => true;
    public override bool NeedsPlayer => hazir && !gitti && !mesgul;
    public override void ActForPlayer() { if (NeedsPlayer) AnaKurdele(); }
    bool hazir, gitti, mesgul;

    void Awake()
    {
        sekans.beklet = true; isaretler.alpha = 0; isaretler.blocksRaycasts = false; pencere.SetActive(false);
        Dil.Etiketle(tuval.gameObject); anaIsaret.onClick.AddListener(AnaKurdele); kapat.onClick.AddListener(Kapat); pencere.GetComponent<Button>().onClick.AddListener(Kapat);
        foreach (var a in anilar) { var b = a; a.isaret.onClick.AddListener(() => Ac(b)); }
    }
    protected override void OnBegin() => hazir = true;

    void Ac(Ani a)
    {
        if (!NeedsPlayer) return; mesgul = true; a.acildi = true; if (ses) { ses.volume = .5f * GameManager.Instance.Save.Settings.effects; ses.Play(); }
        if (a.video) { StartCoroutine(Oynat(a.video)); return; }
        baslik.Yaz(a.title); metin.Yaz(a.text); pencere.SetActive(true);
    }
    IEnumerator Oynat(VideoClip v) { yield return FindFirstObjectByType<CutscenePlayer>().PlayMemory(v); mesgul = false; }
    void Kapat() { if (!pencere.activeSelf) return; pencere.SetActive(false); mesgul = false; }
    void AnaKurdele() { if (!NeedsPlayer) return; gitti = true; sekans.beklet = false; }

    void Update()
    {
        bool acik = hazir && !gitti; isaretler.alpha = Mathf.MoveTowards(isaretler.alpha, acik ? 1 : 0, Time.deltaTime * 2); isaretler.blocksRaycasts = acik && !mesgul;
        for (int i = 0; i < anilar.Count; i++)
        {
            var a = anilar[i]; var k = a.kurdele.kutu; Yerlestir(a.isaret, new Vector2(((k.x + k.z) * .5f + a.kurdele.bag.x) * .5f, Mathf.Lerp(k.y, k.w, .55f)), sekans.ruzgar.Dal(a.kurdele.bag), i);
            a.isaret.GetComponent<CanvasGroup>().alpha = a.acildi ? .7f : 1;
        }
        Yerlestir(anaIsaret, new Vector2(958, 430), sekans.ruzgar.Dal(new Vector2(957, 338)), 9);
        if (gitti && !Finished && sekans.Zaman >= sekans.Sure) Finished = true;
    }
    void Yerlestir(Button b, Vector2 px, Vector2 dal, int sira)
    {
        var r = (RectTransform)b.transform; RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)r.parent, kamera.WorldToScreenPoint(AgacRuzgar.Dunya(px + dal)), tuval.renderMode == RenderMode.ScreenSpaceOverlay ? null : tuval.worldCamera, out var p); r.anchoredPosition = p;
        r.Find("Daire").localScale = Vector3.one * (1 + .07f * Mathf.Sin(Time.time * 2.4f + sira));
    }
}
