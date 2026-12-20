using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NoraHospitalBird.EditorTools
{
    /// <summary>
    /// HospitalWindowBird sahnesini koddan kurar. Yalnızca Assets/HospitalBird klasörüne yazar.
    /// Konumlar 1920x1080 resmin piksel koordinatlarıdır; 100 piksel = 1 birim.
    /// Katman sırası (arkadan öne): gök, uzak çevre, mermer pervaz, KUŞ, cam, iç mekân çerçevesi.
    /// Kuş camın arkasında (dışarıda) olduğu için çerçeve ve cam her zaman kuşun önünde çizilir.
    /// </summary>
    public static class HospitalBirdSceneBuilder
    {
        public const string Root = "Assets/HospitalBird", Art = Root + "/Art", MatDir = Root + "/Materials";
        public const string ScenePath = Root + "/Scenes/HospitalWindowBird.unity";
        public const float W = 1920f, H = 1080f, PPU = 100f;
        public static Vector2 P(float x, float y) => new Vector2((x - W * 0.5f) / PPU, (H * 0.5f - y) / PPU);

        // sıralama: kuş 20-49 arasını kullanır
        public const int OrderSky = 0, OrderDistant = 2, OrderSill = 10, OrderBird = 20, OrderGlass = 60, OrderFrame = 70;
        public const float SillFarY = 738f, SillNearY = 816f;
        public static readonly Vector2 LandingPx = new Vector2(1090f, 780f);

        public static void BuildCommandLine()
        {
            int code = 0;
            try { Build(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Tools/Nora/Hastane Kuşu/Sahneyi yeniden kur")]
        public static void BuildMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Hastane Kuşu",
                "HospitalWindowBird sahnesi baştan kurulacak; sahnede elle yaptığın değişiklikler silinir. Devam edilsin mi?", "Kur", "Vazgeç")) return;
            Build();
        }

        public static void Build()
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();
            foreach (var n in new[] { "HB_Sky", "HB_Distant", "HB_MarbleSill", "HB_Glass", "HB_Frame" })
                ImportSprite(Art + "/" + n + ".png", new Vector2(0.5f, 0.5f), true);
            var unlit = Mat("M_HB_SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = H * 0.5f / PPU;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.07f, 0.09f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<HospitalCameraFit>();

            var env = new GameObject("Environment").transform;
            var outside = new GameObject("Outside").transform; outside.SetParent(env, false);
            Sprite("Sky", outside, Art + "/HB_Sky.png", unlit, OrderSky);
            Sprite("Distant", outside, Art + "/HB_Distant.png", unlit, OrderDistant);
            Sprite("MarbleSill", outside, Art + "/HB_MarbleSill.png", unlit, OrderSill);
            var inside = new GameObject("Inside").transform; inside.SetParent(env, false);
            Sprite("Glass", inside, Art + "/HB_Glass.png", unlit, OrderGlass);
            Sprite("WindowFrame_Interior", inside, Art + "/HB_Frame.png", unlit, OrderFrame);

            // Pervaz üst yüzeyi: kuşun ayaklarının oturacağı nokta ve yüzeyin uzak/yakın kenarı
            var sill = new GameObject("SillSurface").transform; sill.SetParent(outside, false);
            sill.position = P(LandingPx.x, LandingPx.y);
            var far = new GameObject("FarEdge").transform; far.SetParent(sill, false); far.position = P(LandingPx.x, SillFarY);
            var near = new GameObject("NearEdge").transform; near.SetParent(sill, false); near.position = P(LandingPx.x, SillNearY);

            BirdSetupHook?.Invoke(sill, unlit);
            AfterBuildHook?.Invoke();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[HospitalBird] Sahne kuruldu: " + ScenePath);
        }

        /// <summary>Kuş kurulumu ayrı dosyada; sahne kuruluşu kuşa bağımlı değil.</summary>
        public static Action<Transform, Material> BirdSetupHook;
        /// <summary>Kuş kurulduktan sonra (ör. sesler) çalışır.</summary>
        public static Action AfterBuildHook;

        public static GameObject Sprite(string name, Transform parent, string path, Material mat, int order)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path);
            if (!r.sprite) throw new Exception("Sprite bulunamadı: " + path);
            r.sharedMaterial = mat; r.sortingOrder = order;
            return go;
        }

        public static Material Mat(string name, string shader)
        {
            var path = MatDir + "/" + name + ".mat";
            var sh = Shader.Find(shader);
            if (!sh) throw new Exception("Gölgelendirici bulunamadı: " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh; EditorUtility.SetDirty(m);
            return m;
        }

        public static void ImportSprite(string path, Vector2 pivot, bool fullRect)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!ti) throw new Exception("Resim bulunamadı: " + path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = PPU;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot;
            s.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ti.SetTextureSettings(s);
            ti.mipmapEnabled = false; ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }

        /// <summary>Komut satırından sabit kare: -hbOut klasörüne still_static.png yazar.</summary>
        public static void CaptureStaticCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var cam = Camera.main; cam.GetComponent<HospitalCameraFit>().enabled = false; cam.orthographicSize = 5.4f;
                var outDir = Arg("-hbOut", Path.GetFullPath("../Nora-bird-preview-cikti"));
                Directory.CreateDirectory(outDir);
                File.WriteAllBytes(Path.Combine(outDir, "still_static.png"), Shot(cam, 1920, 1080).EncodeToPNG());
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static string Arg(string n, string d)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1];
            return d;
        }

        static Texture2D tex;
        public static Texture2D Shot(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var rq = new RenderPipeline.StandardRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(cam, rq);
            if (!tex || tex.width != w) tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return tex;
        }
    }
}
