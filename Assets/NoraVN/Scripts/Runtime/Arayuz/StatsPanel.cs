using NoraDili;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    /// <summary>Bütün özellikleri ve puanları listeler; GameConfig'e eklenen yeni özellik kendiliğinden görünür.</summary>
    public class StatsPanel : MonoBehaviour
    {
        [SerializeField] GameObject rowTemplate; [SerializeField] TMP_Text total; readonly List<GameObject> rows = new List<GameObject>();
        void OnEnable()
        {
            if (!GameManager.Instance) return;
            foreach (var r in rows) Destroy(r);
            rows.Clear(); rowTemplate.SetActive(false); var g = GameManager.Instance;
            foreach (var s in g.Config.stats)
            {
                var r = Instantiate(rowTemplate, rowTemplate.transform.parent); r.SetActive(true); rows.Add(r); int v = g.Stats.Get(s);
                r.transform.Find("Ad").GetComponent<TMP_Text>().Yaz(s.displayName); r.transform.Find("Puan").GetComponent<TMP_Text>().text = v.ToString();
                r.transform.Find("Aciklama").GetComponent<TMP_Text>().Yaz(s.description);
                var bar = r.transform.Find("Cubuk/Dolu").GetComponent<Image>(); bar.fillAmount = Mathf.InverseLerp(s.minValue, s.maxValue, v); bar.color = s.color;
            }
            total.Yaz("Toplam puan: " + g.Stats.Total(g.Config));
        }
    }
}
