using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AniAgaci.EditorTools
{
    /// <summary>Sahneyi gerçekten Play Mode'da baştan sona oynatır; süreyi, kurdelenin kameraya varışını ve Console hatalarını raporlar.</summary>
    [InitializeOnLoad]
    public static class AgacPlayTest
    {
        const string Anahtar = "AniAgaci.PlayTest";
        static double bas; static int hata; static float enYakin = 999, ilk = -1; static bool bitti, baglandi;
        static AgacPlayTest() { if (SessionState.GetBool(Anahtar, false)) Bagla(); }

        public static void RunCommandLine()
        {
            SessionState.SetBool(Anahtar, true); EditorSceneManager.OpenScene(AgacSahneKurucu.Sahne); Bagla(); EditorApplication.EnterPlaymode();
        }
        static void Bagla()
        {
            bas = EditorApplication.timeSinceStartup; EditorApplication.update += Adim;
            Application.logMessageReceived += (m, s, t) => { if (!(s ?? "").Contains("UnityEditor.Search") && (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)) hata++; };
        }
        static void Adim()
        {
            if (EditorApplication.timeSinceStartup - bas > 60) { Son("ZAMAN AŞIMI", 1); return; }
            if (!EditorApplication.isPlaying) return;
            if (EditorApplication.isPaused) EditorApplication.isPaused = false;   // Unity'nin kendi arama dizini hatası 'Error Pause' ile durdurabiliyor
            Time.captureFramerate = 30; var q = Object.FindFirstObjectByType<AgacSekans>(); if (!q) return;
            if (!baglandi) { baglandi = true; q.bitti.AddListener(() => bitti = true); }
            if (q.Zaman > 0) { if (ilk < 0) ilk = q.anaKurdele.KameraUzakligi; enYakin = Mathf.Min(enYakin, q.anaKurdele.KameraUzakligi); }
            if (q.Zaman >= q.Sure + .5f) Son($"tamam: {q.Sure:0.0} sn oynadı, kurdelenin kameraya uzaklığı {ilk:0.0} -> {enYakin:0.00}, bitti olayı {bitti}, Console hatası {hata}", hata == 0 && bitti ? 0 : 2);
        }
        static void Son(string m, int k) { SessionState.SetBool(Anahtar, false); Debug.Log("[AniAgaci] Play testi " + m); EditorApplication.Exit(k); }
    }
}
