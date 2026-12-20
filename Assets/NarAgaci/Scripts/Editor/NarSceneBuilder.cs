using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NarAgaci.EditorTools
{
    /// <summary>
    /// NarAgaci sahnesini koddan kurar. Yalnızca Assets/NarAgaci klasörüne yazar; projedeki diğer sahnelere dokunmaz.
    /// Konumlar referans resmin (1536x1024) piksel koordinatlarıdır; 100 piksel = 1 birim.
    /// </summary>
    public static class NarSceneBuilder
    {
        const string Root = "Assets/NarAgaci", Art = Root + "/Art", MatDir = Root + "/Materials";
        public const string ScenePath = Root + "/Scenes/NarAgaci.unity";
        const float W = 1536f, H = 1024f, PPU = 100f;
        static Vector2 P(float x, float y) => new Vector2((x - W * 0.5f) / PPU, (H * 0.5f - y) / PPU);

        public static void BuildCommandLine()
        {
            int code = 0;
            try { Build(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Tools/Nar Ağacı/Sahneyi yeniden kur")]
        public static void BuildMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Nar Ağacı",
                "NarAgaci sahnesi baştan kurulacak; sahnede elle yaptığın değişiklikler silinir. Devam edilsin mi?", "Kur", "Vazgeç")) return;
            Build();
        }

        public static void Build()
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();
            ImportSprite(Art + "/Nar_Background.png", new Vector2(0.5f, 0.5f), true);
            ImportSprite(Art + "/Nar_FallingPomegranate.png", new Vector2(31f / 65f, 35f / 72f), false);
            ImportSprite(Art + "/Nar_Shadow.png", new Vector2(0.5f, 0.5f), false);
            ImportSprite(Art + "/Nar_Reference_Original.png", new Vector2(0.5f, 0.5f), true);
            ImportMask(Art + "/Nar_WindMask.png");

            var windMat = Mat("M_NarWindBackground", "NarAgaci/WindSprite");
            windMat.SetTexture("_WindMask", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Nar_WindMask.png"));
            NarWindSetup.ImportMask(Art + "/Nar_WindCells.png");
            windMat.SetTexture("_WindCells", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Nar_WindCells.png"));
            var unlit = Mat("M_NarSpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            EditorUtility.SetDirty(windMat); EditorUtility.SetDirty(unlit);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = H * 0.5f / PPU;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.06f, 0.06f, 0.06f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<NarCameraFit>();

            // 1) Resmin kendisi: renkler ve doku aynen, rüzgâr gölgelendiricide.
            var bg = Sprite("NarAgaci_Background", null, Art + "/Nar_Background.png", windMat, 0);

            // 2) Rüzgâr: ayrı nesne, ayrı kontrol.
            var windGo = new GameObject("Wind");
            var wind = windGo.AddComponent<NarWindController>();

            // 3) Zemin: narın sekip yuvarlanacağı, ağacın dibindeki çimen çizgisi.
            var groundGo = new GameObject("Ground_TreeBase");
            var edge = groundGo.AddComponent<EdgeCollider2D>();
            // Kök ucunun önündeki çimen; yarık narla taşın arasındaki hafif çukurda durur.
            edge.points = new[] { P(700, 917), P(860, 918), P(930, 927), P(960, 936), P(985, 936), P(1015, 928), P(1045, 908), P(1075, 885) };

            // 4) Düşecek nar: sap noktası (Hanger) + nar gövdesi.
            var hanger = new GameObject("Pomegranate_Hanger").transform;
            hanger.position = P(891, 571);
            var fruit = Sprite("FallingPomegranate", hanger, Art + "/Nar_FallingPomegranate.png", unlit, 20);
            fruit.transform.position = P(891, 597);
            var rb = fruit.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic; rb.simulated = false;
            var cc = fruit.AddComponent<CircleCollider2D>(); cc.radius = 0.21f;
            var shadow = Sprite("Pomegranate_Shadow", null, Art + "/Nar_Shadow.png", unlit, 10);
            shadow.transform.position = P(891, 918);
            var sr = shadow.GetComponent<SpriteRenderer>(); sr.color = new Color(1f, 1f, 1f, 0f);
            var drop = fruit.AddComponent<PomegranateDrop>();
            drop.wind = wind; drop.ground = edge; drop.shadow = sr;

            NarAudioSetup.AddToOpenScene();   // sahne baştan kurulunca sesler de gelsin

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[NarAgaci] Sahne kuruldu: " + ScenePath);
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

        static void ImportSprite(string path, Vector2 pivot, bool fullRect)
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

        static void ImportMask(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false;
            ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.SaveAndReimport();
        }
    }
}
