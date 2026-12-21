using System;
using System.Collections.Generic;

namespace NoraVN
{
    [Serializable] public class StatValue { public string id; public int value; }
    [Serializable] public class Decision { public string key, value; }
    [Serializable] public class SaveData
    {
        public int version = 1; public string chapterId, nodeId; public int lineIndex; public bool chapterFinished;
        public List<StatValue> stats = new List<StatValue>();
        public List<string> completedMinigames = new List<string>();
        public List<Decision> decisions = new List<Decision>();
        /// <summary>Puan veren son seçimin özelliği. Oyun sonunda beraberliği bozar.</summary>
        public string lastChoiceStat = "";
        public string savedAt;
    }
    [Serializable] public class SettingsData
    {
        public float master = 1, music = .8f, effects = .9f, voice = 1;
        public float charsPerSecond = 42; public bool fullscreen = true; public string language = "tr";
    }
}
