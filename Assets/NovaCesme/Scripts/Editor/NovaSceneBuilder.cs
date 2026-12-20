using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NovaCesme.EditorTools
{
    /// <summary>
    /// Nova Çeşmesi ön izleme sahnesini koddan kurar. Yalnızca Assets/NovaCesme altına yazar.
    /// Konumlar görselin (1536x1404) piksel koordinatlarıdır; 100 piksel = 1 birim.
    /// </summary>
    public static class NovaSceneBuilder
    {
        const string Root = "Assets/NovaCesme", Art = Root + "/Art", FX = Art + "/FX", Bub = Art + "/Bubbles", MatDir = Root + "/Materials";
        public const string ScenePath = Root + "/Scenes/NovaCesmesi.unity";
        static readonly int[] Templates = { 10, 33, 31 };   // temiz baloncuklar: arkası karmaşık olanlar süzülürken bunların görünümünü alır

        public static string Arg(string n, string d)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1];
            return d;
        }

        public static void BuildCommandLine()
        {
            int code = 0;
            try { Build(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>Sahneyi kurar ve Build Settings listesine (yoksa) ekler.</summary>
        public static void BuildAndRegisterCommandLine()
        {
            int code = 0;
            try
            {
                Build();
                var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!list.Exists(s => s.path == ScenePath)) { list.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
                AssetDatabase.SaveAssets();
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Tools/Nova Çeşmesi/Sahneyi yeniden kur")]
        public static void BuildMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Nova Çeşmesi",
                "NovaCesmesi sahnesi baştan kurulacak; sahnede elle yaptığın değişiklikler silinir. Devam edilsin mi?", "Kur", "Vazgeç")) return;
            Build();
        }

        static Vector3 W(float x, float y) => NovaImage.ToWorld(x, y);

        public static void Build()
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();

            // --- içe aktarma ---
            ImportSprite(Art + "/Nova_Background.png", 100, true);
            ImportSprite(Art + "/Nova_SideFill.png", 100, true);
            ImportSprite(Art + "/Nova_Reference_Original.png", 100, true);
            foreach (var f in Directory.GetFiles(Bub, "Bubble_*.png", SearchOption.AllDirectories)) ImportSprite(f.Replace('\\', '/'), 100, false);
            foreach (var n in new[] { "Nova_Ripple", "Nova_Dot", "Nova_PanelGlow", "Nova_StreamProfile" }) ImportSprite(FX + "/" + n + ".png", 100, true);
            foreach (var ch in "NOVA") ImportSprite(FX + "/Nova_Letter_" + ch + ".png", 400, true);
            ImportNoise(FX + "/Nova_Noise.png");
            var noise = AssetDatabase.LoadAssetAtPath<Texture2D>(FX + "/Nova_Noise.png");

            // --- malzemeler ---
            var unlit = Mat("M_NovaSpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            var water = Mat("M_NovaWaterStream", "NovaCesme/Water");
            water.SetTexture("_NoiseTex", noise);
            water.SetColor("_Color", new Color(0.80f, 0.86f, 0.97f, 0.9f));
            water.SetFloat("_Base", 0.38f); water.SetFloat("_Streak", 0.55f); water.SetFloat("_StreakScale", 2.2f); water.SetFloat("_Wobble", 0.06f);
            var over = Mat("M_NovaWaterOverflow", "NovaCesme/Water");
            over.SetTexture("_NoiseTex", noise);
            over.SetColor("_Color", new Color(0.84f, 0.88f, 0.97f, 0.75f));
            over.SetFloat("_Base", 0.22f); over.SetFloat("_Streak", 0.45f); over.SetFloat("_StreakScale", 1.4f); over.SetFloat("_Wobble", 0.10f); over.SetFloat("_EndFade", 0.12f);
            var ripple = Mat("M_NovaRipple", "NovaCesme/Soft");
            ripple.SetFloat("_ClipY", NovaImage.ToWorld(0, 981).y); ripple.SetFloat("_ClipSoft", 0.015f);
            var soft = Mat("M_NovaSoft", "NovaCesme/Soft");
            soft.SetFloat("_ClipY", -9999f);
            var letterMat = Mat("M_NovaLetter", "NovaCesme/StoneReveal");
            letterMat.SetTexture("_NoiseTex", noise);
            foreach (var m in new[] { unlit, water, over, ripple, soft, letterMat }) EditorUtility.SetDirty(m);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- kamera ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = NovaImage.Height * 0.5f / NovaImage.PPU;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.48f, 0.58f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<NovaCameraFit>();

            // --- 1) arka plan: görselin kendisi (renk, kompozisyon aynen) + 16:9 yan dolgu ---
            var bgRoot = new GameObject("Background").transform;
            Sprite("SideFill_16x9", bgRoot, Art + "/Nova_SideFill.png", unlit, -10);
            Sprite("Illustration", bgRoot, Art + "/Nova_Background.png", unlit, 0);

            // --- 2) baloncuklar ---
            var bubRoot = new GameObject("Bubbles");
            var field = bubRoot.AddComponent<NovaBubbleField>();
            var info = new Dictionary<int, (int x, int y, int r, bool clean)>();
            foreach (var line in File.ReadAllLines(Bub + "/bubbles.txt"))
            {
                var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 5) continue;
                info[int.Parse(p[0])] = (int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]), p[4] == "1");
            }
            int ti = 0;
            foreach (var kv in info)
            {
                int i = kv.Key; var b = kv.Value;
                var go = new GameObject($"Bubble_{i:00}");
                go.transform.SetParent(bubRoot.transform, false);
                go.transform.localPosition = W(b.x, b.y);
                var nb = go.AddComponent<NovaBubble>();
                nb.originPx = new Vector2(b.x, b.y); nb.radiusPx = b.r; nb.fromIllustration = true;
                nb.exact = Sprite("Exact", go.transform, $"{Bub}/Exact/Bubble_{i:00}.png", unlit, 11).GetComponent<SpriteRenderer>();
                int src = b.clean ? i : Templates[ti++ % Templates.Length];
                nb.clean = Sprite("Clean", go.transform, $"{Bub}/Bubble_{src:00}.png", unlit, 10).GetComponent<SpriteRenderer>();
                float s = b.r / (float)info[src].r;
                nb.clean.transform.localScale = new Vector3(s, s, 1f);
                nb.clean.color = new Color(1, 1, 1, 0);
            }
            // sonradan sahneye giren birkaç baloncuk (16:9 yan alanlarında, açılışta yavaşça belirir)
            var rnd = new System.Random(23);
            for (int k = 0; k < 8; k++)
            {
                int src = Templates[k % Templates.Length];
                float r = 12 + (float)rnd.NextDouble() * 30f;
                bool left = k % 2 == 0;
                float x = left ? -400 + (float)rnd.NextDouble() * 330f : 1610 + (float)rnd.NextDouble() * 330f;
                float y = 80 + (float)rnd.NextDouble() * 1200f;
                var go = new GameObject($"Bubble_New_{k}");
                go.transform.SetParent(bubRoot.transform, false);
                go.transform.localPosition = W(x, y);
                var nb = go.AddComponent<NovaBubble>();
                nb.originPx = new Vector2(x, y); nb.radiusPx = r; nb.fromIllustration = false;
                nb.clean = Sprite("Clean", go.transform, $"{Bub}/Bubble_{src:00}.png", unlit, 10).GetComponent<SpriteRenderer>();
                float s = r / info[src].r;
                nb.clean.transform.localScale = new Vector3(s, s, 1f);
                nb.clean.color = new Color(1, 1, 1, 0);
            }

            // --- 3) su ---
            var waterRoot = new GameObject("Water").transform;
            var stream = Sprite("Stream", waterRoot, FX + "/Nova_StreamProfile.png", water, 20);
            Place(stream.transform, 765f, 827f, 765f, 974f, 10f);
            stream.AddComponent<NovaWaterStream>();
            var foam = Sprite("Foam", waterRoot, FX + "/Nova_Dot.png", soft, 21).GetComponent<SpriteRenderer>();
            foam.transform.localPosition = W(766, 971); foam.transform.localScale = new Vector3(16f / 64f, 4.5f / 64f, 1f);
            foam.color = new Color(1, 1, 1, 0.12f);
            var rip = new GameObject("Ripples").AddComponent<NovaWaterRipples>();
            rip.transform.SetParent(waterRoot, false);
            rip.rippleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FX + "/Nova_Ripple.png"); rip.rippleMaterial = ripple;
            rip.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FX + "/Nova_Dot.png"); rip.dropMaterial = soft;
            rip.foam = foam;
            var overflow = Sprite("Overflow", waterRoot, FX + "/Nova_StreamProfile.png", over, 20);
            Place(overflow.transform, 712f, 983f, 713f, 1080f, 7f);
            var os = overflow.AddComponent<NovaWaterStream>(); os.flowSpeed = 0.55f; os.opacity = 0.35f; os.pulse = 0.25f; os.pulsePeriod = 6f;
            var drips = new GameObject("OverflowDrips").AddComponent<NovaOverflowDrips>();
            drips.transform.SetParent(waterRoot, false);
            drips.drop = Sprite("Drip", drips.transform, FX + "/Nova_Dot.png", soft, 21).GetComponent<SpriteRenderer>();
            drips.splash = Sprite("DripSplash", drips.transform, FX + "/Nova_Dot.png", soft, 21).GetComponent<SpriteRenderer>();

            // --- 4) NOVA yazısı ---
            var insGo = new GameObject("Inscription_NOVA");
            var ins = insGo.AddComponent<NovaInscription>();
            var glow = Sprite("Glow", insGo.transform, FX + "/Nova_PanelGlow.png", soft, 14).GetComponent<SpriteRenderer>();
            glow.transform.localPosition = W(761, 437); glow.transform.localScale = new Vector3(165f / 256f, 66f / 128f, 1f);
            var sweep = Sprite("Sweep", insGo.transform, FX + "/Nova_PanelGlow.png", soft, 16).GetComponent<SpriteRenderer>();
            sweep.transform.localPosition = W(690, 437); sweep.transform.localScale = new Vector3(34f / 256f, 54f / 128f, 1f);
            var letters = new List<SpriteRenderer>();
            float spacing = 7.5f, total = 0f;
            var widths = new List<float>();
            foreach (var ch in "NOVA")
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(FX + "/Nova_Letter_" + ch + ".png");
                widths.Add((sp.rect.width - 64f) / 4f);
            }
            foreach (var w in widths) total += w;
            total += spacing * (widths.Count - 1);
            float x0 = 761f - total * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var l = Sprite("Letter_" + "NOVA"[i], insGo.transform, FX + "/Nova_Letter_" + "NOVA"[i] + ".png", letterMat, 15).GetComponent<SpriteRenderer>();
                l.transform.localPosition = W(x0 + widths[i] * 0.5f, 438f);
                l.color = new Color(0, 0, 0, 1); l.enabled = false;
                letters.Add(l);
                x0 += widths[i] + spacing;
            }
            ins.glow = glow; ins.sweep = sweep; ins.letters = letters.ToArray();
            glow.enabled = false; sweep.enabled = false;

            // --- 5) sesler (sahne baştan kurulunca sesler de gelsin) ---
            NovaAudioSetup.AddToOpenScene();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[NovaCesme] Sahne kuruldu: " + ScenePath);
        }

        /// <summary>Profil sprite'ını iki görsel noktası arasında, verilen piksel genişliğinde bir şerit olarak yerleştirir.</summary>
        static void Place(Transform t, float xTop, float yTop, float xBot, float yBot, float widthPx)
        {
            var a = (Vector2)W(xTop, yTop); var b = (Vector2)W(xBot, yBot);
            t.localPosition = (a + b) * 0.5f;
            float len = (a - b).magnitude;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, (a - b).normalized);
            t.localScale = new Vector3(widthPx / 100f / 0.32f, len / 0.08f, 1f);
        }

        static GameObject Sprite(string name, Transform parent, string path, Material mat, int order)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path);
            if (!r.sprite) throw new Exception("Sprite bulunamadı: " + path);
            r.sharedMaterial = mat; r.sortingOrder = order;
            return go;
        }

        static Material Mat(string name, string shader)
        {
            var path = MatDir + "/" + name + ".mat";
            var sh = Shader.Find(shader);
            if (!sh) throw new Exception("Gölgelendirici bulunamadı: " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            return m;
        }

        static void ImportSprite(string path, float ppu, bool fullRect)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!ti) throw new Exception("Resim bulunamadı: " + path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ti.SetTextureSettings(s);
            ti.mipmapEnabled = false; ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 4096;
            ti.SaveAndReimport();
        }

        static void ImportNoise(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false;
            ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Repeat;
            ti.SaveAndReimport();
        }
    }
}
