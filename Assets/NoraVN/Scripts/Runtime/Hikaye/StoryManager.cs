using System;
using System.Collections;
using UnityEngine;

namespace NoraVN
{
    /// <summary>Hikâye düğümlerini sırayla oynatır. Diğer modüller birbirini tanımaz; hepsini yalnızca bu sınıf yönetir.</summary>
    public class StoryManager : MonoBehaviour
    {
        [SerializeField] BackgroundManager backgrounds; [SerializeField] CharacterManager characters; [SerializeField] DialogueManager dialogue;
        [SerializeField] ChoiceManager choices; [SerializeField] MinigameManager minigames; [SerializeField] CutscenePlayer cutscenes; [SerializeField] ScreenFader fader;

        public StoryNode Node { get; private set; }
        public int Line { get; private set; }
        public event Action<StoryNode> NodeStarted; public event Action ChapterFinished;
        GameManager game; bool advanced; int picked;

        void Start()
        {
            game = GameManager.Instance; game.EnsureSession(); dialogue.Advanced += () => advanced = true;
            var save = game.Save.Current; var chapter = game.Config.FindChapter(save.chapterId); var node = chapter.Find(save.nodeId); int line = save.lineIndex;
            if (!node) { Debug.LogWarning($"[NoraVN] Kayıttaki düğüm bulunamadı: {save.nodeId}. Bölüm baştan başlıyor."); node = chapter.First; line = 0; }
            StartCoroutine(Run(node, line));
        }

        IEnumerator Run(StoryNode node, int line)
        {
            bool first = true; fader.Set(1);
            while (node)
            {
                bool cutscene = line == 0 && (!string.IsNullOrEmpty(node.cutsceneScene) || node.memoryVideo);
                Node = node; if (!game.Save.Current.chapterFinished) Remember(node, line);
                NodeStarted?.Invoke(node); Prepare(node, line, first, cutscene);
                if (first && !cutscene) StartCoroutine(fader.To(0));
                first = false; if (game.Save.Current.chapterFinished) { ChapterFinished?.Invoke(); yield break; }
                if (cutscene) yield return cutscenes.Play(node.cutsceneScene, node.cutsceneMinSeconds, node.memoryVideo, StayDark(node)); game.Audio.FlushMusic();
                game.Audio.StopVoice();
                for (int i = line; i < node.lines.Count; i++) yield return PlayLine(node, i);
                Line = node.lines.Count; game.Save.Current.lineIndex = Line; dialogue.Hide(); characters.Highlight(null);

                if (node.minigame && !game.Save.Current.completedMinigames.Contains(node.minigame.id))
                {
                    game.SaveGame(); bool done = false; minigames.Launch(node.minigame, () => done = true); while (!done) yield return null; game.Audio.StopVoice();
                    game.Save.Current.completedMinigames.Add(node.minigame.id); game.Stats.Apply(node.minigame.rewards); game.SaveGame();
                }
                var next = node.next;
                if (node.choices.Count > 0)
                {
                    game.SaveGame(); picked = -1; choices.Show(node.choicePrompt, node.choices, i => picked = i); while (picked < 0) yield return null;
                    var c = node.choices[picked]; game.Stats.Apply(c.stats); if (c.stats.Count > 0 && c.stats[0].stat) game.Save.Current.lastChoiceStat = c.stats[0].stat.id; if (c.next) next = c.next;
                    if (!string.IsNullOrEmpty(c.decisionKey)) { var d = game.Save.Current.decisions; d.RemoveAll(x => x.key == c.decisionKey); d.Add(new Decision { key = c.decisionKey, value = c.text }); }
                }
                game.Stats.Apply(node.rewards); node = next; line = 0;
            }
            game.Save.Current.chapterFinished = true; game.SaveGame(); ChapterFinished?.Invoke();
        }

        /// <summary>İki hazır sahne arka arkaya geliyorsa arada hikâye ekranı görünüp kaybolmasın.</summary>
        static bool StayDark(StoryNode n) => n.lines.Count == 0 && !n.minigame && n.choices.Count == 0 && n.next && !string.IsNullOrEmpty(n.next.cutsceneScene);

        void Remember(StoryNode node, int line) { var s = game.Save.Current; s.nodeId = node.id; s.lineIndex = Line = line; game.SaveGame(); }

        /// <summary>Düğümün sahnesini kurar. Kayıttan ortasına dönülüyorsa önceki satırların sahne değişikliklerini de uygular.</summary>
        void Prepare(StoryNode node, int line, bool instant, bool cutscene)
        {
            backgrounds.Show(node.background, instant); characters.SetCast(node.cast, instant); characters.Highlight(null);
            for (int i = 0; i < line && i < node.lines.Count; i++) { backgrounds.Show(node.lines[i].background, true); characters.Apply(node.lines[i].stage, true); }
            if (node.music || !node.keepMusic) { if (cutscene) game.Audio.QueueMusic(node.music); else game.Audio.PlayMusic(node.music); }
            game.Audio.PlayAmbience(node.ambience, node.ambienceVolume);
        }
        IEnumerator PlayLine(StoryNode node, int i)
        {
            var l = node.lines[i]; Line = i; game.Save.Current.lineIndex = i;
            backgrounds.Show(l.background, false); characters.Apply(l.stage, false); characters.Highlight(l.speaker); game.Audio.PlayEffect(l.sound);
            if (l.pause > 0) { dialogue.Hide(); for (float t = 0; t < l.pause; t += dialogue.Paused ? 0 : Time.unscaledDeltaTime) yield return null; }
            advanced = false; dialogue.Show(l); game.Audio.PlayVoice(l.voice); while (!advanced) { game.Audio.HoldVoice(dialogue.Paused); yield return null; } game.Audio.StopVoice();
        }
        void OnDestroy() { if (game) game.Audio.StopVoice(); }
        void OnApplicationQuit() { if (game) game.SaveGame(); }
    }
}
