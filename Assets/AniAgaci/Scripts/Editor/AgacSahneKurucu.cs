using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AniAgaci.EditorTools
{
    /// <summary>Preview sahnesini koddan kurar. Yalnızca Assets/AniAgaci altına yazar.</summary>
    public static class AgacSahneKurucu
    {
        const string Kok = "Assets/AniAgaci", Art = Kok + "/Art/", Mat = Kok + "/Materials/";
        public const string Sahne = Kok + "/Scenes/AniAgaci.unity";

        public static void BuildCommandLine() { int k = 0; try { Kur(); } catch (Exception e) { Debug.LogException(e); k = 1; } EditorApplication.Exit(k); }
        public static void BuildAndStillsCommandLine()
        {
            try { Kur(); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
            AgacVideo.StillsCommandLine();
        }

        [MenuItem("Tools/Anı Ağacı/Sahneyi yeniden kur")]
        static void Menu()
        {
            if (File.Exists(Sahne) && !EditorUtility.DisplayDialog("Anı Ağacı", "Sahne baştan kurulacak; elle yaptığın ayar değişiklikleri silinir. Devam edilsin mi?", "Kur", "Vazgeç")) return;
            Kur();
        }

        /// <summary>Derindeki katman, başlangıç kamerasından bakınca görseldeki yerine ve boyuna tam oturur.</summary>
        static Transform Grup(Transform p, string n, float z = 0)
        {
            var g = new GameObject(n).transform; g.SetParent(p, false); float k = (AgacKamera.Uzaklik + z) / AgacKamera.Uzaklik;
            g.localPosition = new Vector3(0, 0, z); g.localScale = new Vector3(k, k, 1); return g;
        }
        static SpriteRenderer Resim(Transform p, string ad, string dosya, Material m, int sira)
        {
            var g = new GameObject(ad); g.transform.SetParent(p, false); var r = g.AddComponent<SpriteRenderer>();
            r.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + dosya + ".png"); if (!r.sprite) throw new Exception("Sprite yok: " + dosya);
            r.sharedMaterial = m; r.sortingOrder = sira; return r;
        }
        static Material Malzeme(string ad, string sh, Action<Material> a = null)
        {
            var s = Shader.Find(sh); if (!s) throw new Exception("Gölgelendirici yok: " + sh);
            var p = Mat + ad + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); }
            m.shader = s; a?.Invoke(m); EditorUtility.SetDirty(m); return m;
        }
        static Material Katman(string ad, int tur) => Malzeme("M_Agac_" + ad, "AniAgaci/Katman", m => m.SetFloat("_Tur", tur));

        public static void Kur()
        {
            foreach (var d in new[] { Mat, Kok + "/Scenes" }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            foreach (var f in Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories)) IceAktar(f.Replace('\\', '/'));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var T = new GameObject("AniAgaci_Sekans").transform; var sek = T.gameObject.AddComponent<AgacSekans>();
            sek.ruzgar = T.gameObject.AddComponent<AgacRuzgar>();
            Material sabit = Katman("Sabit", 0), agac = Katman("Agac", 1), kose = Katman("Kose", 2);

            var arka = Grup(T, "1_ArkaPlan", 3f); Resim(arka, "Gok_MumDaglari_Bulutlar", "Agac_Arka", Katman("Arka", 3), -100);
            var bolge = new Vector4(1180, -30, 1700, 340);   // mum dağlarının üstü (piksel)
            var dr = Resim(arka, "MumDaglari_EkDuman", "Agac_Gecis", Malzeme("M_Agac_Duman", "AniAgaci/Duman", m => m.SetVector("_Bolge", bolge)), -90);
            dr.transform.localPosition = AgacRuzgar.Dunya(new Vector2(bolge.x + bolge.z, bolge.y + bolge.w) * .5f);
            dr.transform.localScale = new Vector3((bolge.z - bolge.x) / 128f, (bolge.w - bolge.y) / 128f, 1);
            var orta = Grup(T, "2_Agac");
            Resim(orta, "Zemin_Kitaplar", "Agac_Zemin", Katman("Zemin", 4), 0);
            Resim(orta, "AniAgaci", "Agac_Agac", agac, 10);
            Resim(orta, "AnaKurdele_Fiyongu", "Agac_Fiyonk", agac, 22);
            var kg = Grup(T, "3_Kurdeleler"); var pg = Grup(T, "4_Kopukler"); var on = Grup(T, "5_OnPlan", -1f);
            Resim(on, "Dal_SolUst", "Agac_On_SolUst", kose, 30);
            Resim(on, "Cicekler_SolAlt", "Agac_On_SolAlt", sabit, 30);
            Resim(on, "Cicekler_SagAlt", "Agac_On_SagAlt", sabit, 30);

            var mk = Malzeme("M_Agac_Kurdele", "AniAgaci/Kurdele"); var kur = new List<AgacKurdele>(); var kop = new List<AgacKopukler.Kopuk>();
            // genlik (px), hız, faz, eğim (px)
            var ayar = new Dictionary<string, Vector4>
            {
                ["1"] = new Vector4(10, .92f, 0, 3), ["2"] = new Vector4(6, 1.2f, 1.9f, -1), ["3"] = new Vector4(8, 1.05f, 3.4f, 2),
                ["4"] = new Vector4(6, 1.1f, 5f, 2), ["6"] = new Vector4(8, .97f, 4.3f, -2), ["7"] = new Vector4(10, 1.02f, 2.6f, 4)
            };
            var ust = new HashSet<int> { 0, 4, 18, 23, 25, 26 }; var rnd = new System.Random(7);
            foreach (var s in File.ReadAllLines(Art + "parcalar.txt"))
            {
                var p = s.Split(' '); float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                if (p[0] == "R")
                {
                    var r = Resim(kg, "Kurdele_" + p[1], "Kurdele/Kurdele_" + p[1], mk, 12); var k = r.gameObject.AddComponent<AgacKurdele>(); var a = ayar[p[1]];
                    k.kutu = new Vector4(F(2), F(3), F(4), F(5)); k.bag = new Vector4(F(6), F(7), F(8), 0);
                    k.genlik = a.x; k.hiz = a.y; k.faz = a.z; k.egim = a.w; kur.Add(k);
                }
                else if (p[0] == "B")
                {
                    int i = int.Parse(p[1]); bool onde = p[9] == "on", zemin = p[9] == "zemin", serbest = p[10] == "1";
                    var g = new GameObject($"Kopuk_{i:00}").transform; g.SetParent(onde ? on : pg, false);
                    int sira = onde ? 31 : i == 33 ? 11 : i == 19 ? 16 : ust.Contains(i) ? 15 : zemin ? 13 : 14;
                    var r = Resim(g, "Gorsel", $"Kopuk/Kopuk_{i:00}", sabit, sira); var px = new Vector2(F(6), F(7));
                    r.transform.localPosition = new Vector2((F(2) + F(4)) * .5f - px.x, px.y - (F(3) + F(5)) * .5f) / AgacRuzgar.PPU;
                    var tur = onde ? (px.y < 200 ? AgacKopukler.Tur.Kose : AgacKopukler.Tur.OnPlan) : serbest ? AgacKopukler.Tur.Serbest : zemin ? AgacKopukler.Tur.Zemin : AgacKopukler.Tur.Dal;
                    if (tur != AgacKopukler.Tur.Kose && (F(2) <= 0 || F(4) >= AgacRuzgar.W || F(5) >= AgacRuzgar.H)) tur = AgacKopukler.Tur.Sabit;
                    kop.Add(new AgacKopukler.Kopuk { nesne = g, px = px, yaricap = F(8), faz = (float)rnd.NextDouble() * 6.28f, tur = tur });
                }
            }
            sek.kurdeleler = kur.ToArray(); sek.kopukler = pg.gameObject.AddComponent<AgacKopukler>(); sek.kopukler.kopukler = kop.ToArray();

            var cg = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>();
            cam.orthographic = false; cam.nearClipPlane = .05f; cam.farClipPlane = 60; cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.24f, .16f, .33f);
            sek.kamera = cg.AddComponent<AgacKamera>();

            var hg = new GameObject("AnaKurdele_KamerayaGelen"); hg.transform.SetParent(T, false); hg.AddComponent<MeshFilter>(); var mr = hg.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Malzeme("M_Agac_AnaKurdele", "AniAgaci/AnaKurdele", m => { m.SetTexture("_MainTex", Doku("Agac_AnaKurdele")); m.SetTexture("_OrijinalTex", Doku("Agac_AnaKurdele_Orijinal")); });
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var ak = hg.AddComponent<AgacAnaKurdele>(); ak.kamera = cam; sek.anaKurdele = ak;
            ak.ilerleme = new AnimationCurve(new Keyframe(0, 0, 0, .35f), new Keyframe(.268f, .203f, 1.14f, 1.14f), new Keyframe(.607f, .693f, 1.3f, 1.3f), new Keyframe(.767f, .859f, .62f, .62f), new Keyframe(1, 1, .6f, .6f));
            ak.kristaller = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var r = Resim(hg.transform, "Kristal_" + (i + 1), "Agac_Kristal", sabit, 19); ak.kristaller[i] = r.transform;
                float b = i == 0 ? .58f : .46f; r.transform.localScale = new Vector3(b, b, 1);
            }

            var gm = Malzeme("M_Agac_Gecis", "AniAgaci/Katman", m => { m.SetFloat("_Tur", 0); m.SetFloat("_ZTest", 8); });
            var gr = Resim(cg.transform, "YumusakGecis", "Agac_Gecis", gm, 1000); gr.transform.localPosition = new Vector3(0, 0, .5f); sek.gecis = gr;

            sek.onizleme = 0; sek.Evaluate(0);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Sahne);
            // Nora'nın diğer sahnelerine dokunmadan listeye eklenir.
            var liste = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!liste.Exists(x => x.path == Sahne)) { liste.Add(new EditorBuildSettingsScene(Sahne, true)); EditorBuildSettings.scenes = liste.ToArray(); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[AniAgaci] Sahne kuruldu: {Sahne} ({sek.Sure:0.0} sn, {kur.Count}+1 kurdele, {kop.Count} köpük)");
        }

        static Texture2D Doku(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + n + ".png"); if (!t) throw new Exception("Doku yok: " + n); return t; }
        static void IceAktar(string yol)
        {
            const string surum = "agac2"; var ti = (TextureImporter)AssetImporter.GetAtPath(yol); if (ti.userData == surum) return;
            bool mesh = yol.Contains("Agac_AnaKurdele"), kristal = yol.Contains("Kristal"), gecis = yol.Contains("Gecis"), tam = yol.Contains("/Agac_") && !mesh && !kristal && !gecis;
            ti.maxTextureSize = 4096; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; ti.sRGBTexture = true;
            ti.filterMode = mesh || kristal ? FilterMode.Trilinear : FilterMode.Bilinear; ti.anisoLevel = mesh ? 8 : 1;
            if (mesh) { ti.textureType = TextureImporterType.Default; ti.alphaIsTransparency = false; }
            else
            {
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true;
                ti.spritePixelsPerUnit = kristal ? 960 : gecis ? 100 : 200;
                var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect; s.spriteAlignment = (int)(kristal ? SpriteAlignment.TopCenter : SpriteAlignment.Center); ti.SetTextureSettings(s);
            }
            ti.mipmapEnabled = mesh || kristal;
            ti.textureCompression = tam ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            ti.userData = surum; ti.SaveAndReimport();
        }
    }
}
