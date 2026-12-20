using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoraVN
{
    public class ProfilePanel : MonoBehaviour
    {
        [SerializeField] Button tabTemplate; [SerializeField] TMP_Text title, description, traits; [SerializeField] Image figure;
        readonly List<GameObject> tabs = new List<GameObject>();
        void OnEnable()
        {
            if (!GameManager.Instance) return;
            foreach (var t in tabs) Destroy(t);
            tabs.Clear(); tabTemplate.gameObject.SetActive(false); CharacterDefinition first = null;
            foreach (var c in GameManager.Instance.Config.characters)
            {
                if (!c || !c.showInProfile) continue;
                if (!first) first = c;
                var d = c; var t = Instantiate(tabTemplate, tabTemplate.transform.parent); t.gameObject.SetActive(true);
                t.GetComponentInChildren<TMP_Text>().text = c.displayName; t.onClick.AddListener(() => Show(d)); tabs.Add(t.gameObject);
            }
            if (first) Show(first);
        }
        public void Show(CharacterDefinition c)
        {
            title.text = c.displayName; title.color = c.nameColor; description.text = c.description; traits.text = c.traits.Count > 0 ? "•  " + string.Join("\n•  ", c.traits) : "";
            var p = c.Pose(null); var s = p != null ? p.sprite : c.Portrait(null); figure.enabled = s; figure.sprite = s;
        }
    }
}
