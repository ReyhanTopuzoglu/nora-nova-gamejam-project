using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Karakter özelliklerinin puanlarını tutar. Özellikler GameConfig listesinden gelir.</summary>
    public class PlayerStatsManager : MonoBehaviour
    {
        readonly Dictionary<string, int> values = new Dictionary<string, int>();
        /// <summary>Özellik ve gerçekleşen değişiklik.</summary>
        public event Action<StatDefinition, int> Changed;

        public void ResetAll(GameConfig config) { values.Clear(); foreach (var s in config.stats) if (s) values[s.id] = s.startValue; }
        public int Get(StatDefinition stat) => !stat ? 0 : values.TryGetValue(stat.id, out int v) ? v : stat.startValue;
        public int Total(GameConfig config) { int t = 0; foreach (var s in config.stats) t += Get(s); return t; }
        /// <summary>En yüksek puanlı özellik. Beraberlikte son seçimin özelliği, o da yoksa listedeki ilk özellik.</summary>
        public StatDefinition Highest(GameConfig config, string lastChoice)
        {
            StatDefinition best = null;
            foreach (var s in config.stats) if (s && (!best || Get(s) > Get(best) || (Get(s) == Get(best) && s.id == lastChoice))) best = s;
            return best;
        }
        public void Add(StatDefinition stat, int amount)
        {
            if (!stat || amount == 0) return;
            int old = Get(stat), now = Mathf.Clamp(old + amount, stat.minValue, stat.maxValue);
            values[stat.id] = now; if (now != old) Changed?.Invoke(stat, now - old);
        }
        public void Apply(List<StatChange> changes) { foreach (var c in changes) Add(c.stat, c.amount); }
        public void CopyTo(SaveData save) { save.stats.Clear(); foreach (var p in values) save.stats.Add(new StatValue { id = p.Key, value = p.Value }); }
        public void CopyFrom(SaveData save, GameConfig config) { ResetAll(config); foreach (var s in save.stats) values[s.id] = s.value; }
    }
}
