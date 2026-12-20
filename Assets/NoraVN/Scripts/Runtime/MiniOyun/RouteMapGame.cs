using NoraDili;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Sincabın evi: oyuncu duraktan durağa ilerler. Yanlış yolda uyarı alır ve önceki durağa döner.</summary>
    public class RouteMapGame : MinigameBase
    {
        [SerializeField] RectTransform map; [SerializeField] Image background; [SerializeField] Button stopTemplate; [SerializeField] Image lineTemplate; [SerializeField] Button finish;
        [SerializeField] Color here = new Color(1, .86f, .6f), open = new Color(.8f, .7f, .92f), closed = new Color(.62f, .57f, .72f), wrong = new Color(.85f, .47f, .5f);
        RouteMapSettings s; readonly List<Button> stops = new List<Button>(); readonly HashSet<int> tried = new HashSet<int>();
        public int Current { get; private set; }
        public bool Arrived { get; private set; }
        public int WrongCount { get; private set; }
        public bool Busy { get; private set; }

        protected override void OnBegin()
        {
            stopTemplate.gameObject.SetActive(false); lineTemplate.gameObject.SetActive(false); finish.gameObject.SetActive(false); finish.onClick.AddListener(Finish);
            s = Settings<RouteMapSettings>(); if (!s) { Complete(); return; }
            background.sprite = s.background; background.enabled = s.background; var size = map.rect.size;
            for (int i = 0; i < s.stops.Count; i++) foreach (int e in s.stops[i].exits)
            {
                if (e < i && s.stops[e].exits.Contains(i)) continue;
                Vector2 a = Vector2.Scale(s.stops[i].position, size), b = Vector2.Scale(s.stops[e].position, size);
                var l = Instantiate(lineTemplate, map); l.gameObject.SetActive(true); var r = l.rectTransform; r.anchorMin = r.anchorMax = Vector2.zero; r.anchoredPosition = (a + b) / 2;
                r.sizeDelta = new Vector2(Vector2.Distance(a, b), 8); r.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }
            for (int i = 0; i < s.stops.Count; i++)
            {
                int k = i; var b = Instantiate(stopTemplate, map); b.gameObject.SetActive(true); var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = s.stops[i].position; r.anchoredPosition = Vector2.zero;
                b.GetComponentInChildren<TMP_Text>().Yaz(s.stops[i].name); b.onClick.AddListener(() => Go(k)); stops.Add(b);
            }
            Current = s.startStop; feedback.Yaz(s.stops[Current].message); Draw();
        }
        void Draw() { for (int i = 0; i < stops.Count; i++) stops[i].image.color = i == Current ? here : tried.Contains(i) ? wrong : s.stops[Current].exits.Contains(i) ? open : closed; }
        public void Go(int i)
        {
            if (Busy || Arrived || i == Current) return;
            if (!s.stops[Current].exits.Contains(i)) { feedback.Yaz("Buradan oraya doğrudan yol yok."); return; }
            int from = Current; Current = i; Draw(); feedback.Yaz(s.stops[i].message);
            if (s.stops[i].wrong) { WrongCount++; tried.Add(i); StartCoroutine(Return(from)); }
            else if (i == s.goalStop) { Arrived = true; feedback.Yaz(s.goalMessage); finish.gameObject.SetActive(true); }
        }
        IEnumerator Return(int to) { Busy = true; yield return new WaitForSecondsRealtime(1.4f); Current = to; Busy = false; Draw(); }
        public void Finish() { if (Arrived) Complete(); }
    }
}
