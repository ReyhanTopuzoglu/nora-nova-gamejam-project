using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace PocketWatch.EditorTools
{
    /// <summary>
    /// Yüksek çözünürlüklü illüstrasyon görsellerini mevcut prefab ve sahneye uygular:
    /// içe aktarma ayarları, iki kollu V zincir, askı halkasındaki sarkaç noktası ve sahne yerleşimi.
    /// Tekrar çalıştırılabilir; mekanik scriptlere, seslere, ışıklara ve Animator Controller'a dokunmaz.
    /// Görsellerin kaynağı: Tools/ArtGen/pocketwatch_art.py (proje kökünde, Assets dışında).
    /// </summary>
    public static class IllustratedVisuals
    {
        const string Clock = "Assets/Art/Clock/";
        const string Effects = "Assets/Art/Effects/";
        const string Background = "Assets/Art/Backgrounds/PH_BG_PetrolVignette.png";
        const string PrefabPath = "Assets/Prefabs/PocketWatch.prefab";
        const string ScenePath = "Assets/Scenes/PocketWatchPrototype.unity";
        const string IdlePath = "Assets/Animations/Watch_Idle.anim";
        const string NudgePath = "Assets/Animations/Watch_Nudge.anim";

        /// <summary>V zincire yer açmak için saatin sahnedeki dikey konumu.</summary>
        public const float WatchY = -1f;

        // Tasarım birimi: 1/32 dünya birimi (sahnenin özgün ölçüsü).
        static float U(float units) => units / 32f;
        static readonly Vector3 HangPoint = new Vector3(0f, 71f / 32f, 0f);

        [MenuItem("Tools/Pocket Watch/Apply Illustrated Visuals")]
        public static void Apply()
        {
            if (!File.Exists(PrefabPath)) throw new FileNotFoundException("Prefab bulunamadı.", PrefabPath);
            if (!File.Exists(ScenePath)) throw new FileNotFoundException("Sahne bulunamadı.", ScenePath);

            ConfigureImports();
            ConfigureAnimations();

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                ApplyToWatch(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Prefab kaydedilemedi.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hands = Object.FindFirstObjectByType<ClockHands>();
            if (!hands) throw new InvalidOperationException("Sahnede PocketWatch bulunamadı.");
            var p = hands.transform.position;
            hands.transform.position = new Vector3(p.x, WatchY, p.z);
            foreach (var ppc in Object.FindObjectsByType<PixelPerfectCamera>(FindObjectsSortMode.None)) ppc.enabled = false;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[PocketWatch] İllüstrasyon görselleri prefab ve sahneye uygulandı.");
        }

        public static void ApplyFromCommandLine()
        {
            int code = 0;
            try { Apply(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        // ------------------------------------------------------------------ import

        static void ConfigureImports()
        {
            var half = new Vector2(0.5f, 0.5f);
            Import(Clock + "PH_Clock_Body.png", 96, half);
            Import(Clock + "PH_Clock_Crown.png", 20, new Vector2(0.5f, 0f));
            Import(Clock + "PH_Clock_Dial.png", 80, half);
            Import(Clock + "PH_Clock_HourHand.png", 9, new Vector2(0.5f, 7.5f / 31f));
            Import(Clock + "PH_Clock_MinuteHand.png", 9, new Vector2(0.5f, 8.5f / 46f));
            Import(Clock + "PH_Clock_SecondHand.png", 7, new Vector2(0.5f, 9.5f / 48f));
            Import(Clock + "PH_Clock_CenterCap.png", 7, half);
            Import(Clock + "PH_Clock_Glass.png", 84, half);
            Import(Clock + "PH_Clock_GlassMask.png", 84, half);
            Import(Clock + "PH_Clock_Shadow.png", 104, half);
            foreach (var n in new[] { "LinkA", "LinkB", "LinkA_R", "LinkB_R" }) Import(Clock + "PH_Chain_" + n + ".png", 15, half);
            Import(Clock + "PH_Chain_Mount.png", 17, half);
            Import(Effects + "PH_FX_GlintStrip.png", 12, half);
            Import(Effects + "PH_FX_GoldDust.png", 6, half);
            Import(Background, 480, half);
        }

        /// <summary>PPU, görselin dünya boyutu hep aynı kalacak şekilde piksel genişliğinden hesaplanır.</summary>
        static void Import(string path, float widthUnits, Vector2 pivot)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) throw new FileNotFoundException("Görsel bulunamadı.", path);
            importer.GetSourceTextureWidthAndHeight(out int width, out _);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = width / U(widthUnits);
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;          // 1x görünümde küçültülürken kenarlar kırılmasın
            importer.mipMapBias = -0.5f;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ animation

        /// <summary>Yalnızca Z dönüşü: konum eğrileri kaldırılır ki Animator sarkaç noktasını ezmesin.</summary>
        static void ConfigureAnimations()
        {
            const float w = 2.5f * 2f * Mathf.PI / 3.6f; // sıfır geçişindeki hız (derece/sn)
            SetSwing(IdlePath, new Keyframe(0f, 0f, w, w), new Keyframe(0.9f, 2.5f, 0f, 0f), new Keyframe(1.8f, 0f, -w, -w),
                new Keyframe(2.7f, -2.5f, 0f, 0f), new Keyframe(3.6f, 0f, w, w));
            SetSwing(NudgePath, new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.22f, -5f, 0f, 0f), new Keyframe(0.72f, 3.2f, 0f, 0f),
                new Keyframe(1.22f, -1.8f, 0f, 0f), new Keyframe(1.6f, 0f, w, w));
        }

        static void SetSwing(string path, params Keyframe[] keys)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip) throw new FileNotFoundException("Animasyon bulunamadı.", path);
            var loop = AnimationUtility.GetAnimationClipSettings(clip).loopTime;
            foreach (var axis in new[] { "x", "y", "z" })
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition." + axis), null);
            float end = keys[keys.Length - 1].time;
            foreach (var axis in new[] { "x", "y" })
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw." + axis), AnimationCurve.Constant(0f, end, 0f));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), new AnimationCurve(keys));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0f;
            settings.stopTime = end;
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssetIfDirty(clip);
        }

        // ------------------------------------------------------------------ prefab

        public static void ApplyToWatch(GameObject root)
        {
            var sway = Need(root.transform, "SwayPivot");
            var crown = Need(sway, "Crown");
            var body = Need(sway, "Body");
            var lit = body.GetComponent<SpriteRenderer>().sharedMaterial;

            // 1) Sarkaç noktası: askı halkasının üstü. Çocuklar ters kaydırılır, ekranda hiçbir şey yer değiştirmez.
            Vector3 shift = HangPoint - sway.localPosition;
            if (shift.sqrMagnitude > 1e-8f)
            {
                sway.localPosition = HangPoint;
                foreach (Transform child in sway) child.localPosition -= shift;
            }
            var shadow = root.transform.Find("Shadow");
            if (shadow) shadow.SetParent(sway, true); // gölge saatle birlikte salınır
            SetRef(sway.GetComponent<MetalSheen>(), "center", body);

            // 2) V zincir
            var anchorL = Need(crown, "ChainAnchor");
            anchorL.localPosition = new Vector3(U(-7.5f), U(26.5f), 0f);
            var anchorR = Child(crown, "ChainAnchorRight");
            anchorR.localPosition = new Vector3(U(7.5f), U(26.5f), 0f);

            var pinL = FindEither(root.transform, "ChainPinLeft", "ChainEndAnchor");
            pinL.name = "ChainPinLeft";
            pinL.localPosition = new Vector3(U(-90f), U(159f), 0f);
            var pinR = Child(root.transform, "ChainPinRight");
            pinR.localPosition = new Vector3(U(90f), U(159f), 0f);
            Mount(pinL, lit);
            Mount(pinR, lit);

            var left = FindEither(root.transform, "Chain_Left", "Chain");
            left.name = "Chain_Left";
            var right = Child(root.transform, "Chain_Right");
            if (!right.GetComponent<ChainRope>())
            {
                EditorUtility.CopySerialized(left.GetComponent<ChainRope>(), right.gameObject.AddComponent<ChainRope>());
                EditorUtility.CopySerialized(left.GetComponent<ChainGlint>(), right.gameObject.AddComponent<ChainGlint>());
            }
            Arm(left, anchorL, pinL, "PH_Chain_LinkA", "PH_Chain_LinkB", 135f);
            Arm(right, anchorR, pinR, "PH_Chain_LinkA_R", "PH_Chain_LinkB_R", 45f);
        }

        static void Arm(Transform arm, Transform start, Transform end, string linkA, string linkB, float spriteAngle)
        {
            const int count = 15;
            var rope = arm.GetComponent<ChainRope>();
            SetRef(rope, "startAnchor", start);
            SetRef(rope, "endAnchor", end);
            SetRef(rope, "linkSpriteA", LoadSprite(Clock + linkA + ".png"));
            SetRef(rope, "linkSpriteB", LoadSprite(Clock + linkB + ".png"));
            var so = new SerializedObject(rope);
            so.FindProperty("segmentCount").intValue = count;
            so.FindProperty("segmentLength").floatValue = Vector2.Distance(start.position, end.position) * 1.001f / count;
            so.FindProperty("spriteAngle").floatValue = spriteAngle;
            so.FindProperty("oddLinkOrderOffset").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetRef(arm.GetComponent<ChainGlint>(), "chain", rope);
            rope.RebuildLinks();
            rope.SettleNow(400);
            EditorUtility.SetDirty(rope);
        }

        static void Mount(Transform pin, Material material)
        {
            var mount = Child(pin, "Mount");
            var sr = mount.GetComponent<SpriteRenderer>();
            if (!sr) sr = mount.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(Clock + "PH_Chain_Mount.png");
            sr.sharedMaterial = material;
            sr.sortingOrder = -8;
        }

        // ------------------------------------------------------------------ helpers

        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return sprite ? sprite : throw new FileNotFoundException("Sprite bulunamadı.", path);
        }

        static Transform Need(Transform parent, string name)
        {
            var t = parent.Find(name);
            return t ? t : throw new InvalidOperationException($"{parent.name}/{name} bulunamadı.");
        }

        static Transform FindEither(Transform parent, string name, string oldName)
        {
            var t = parent.Find(name);
            return t ? t : Need(parent, oldName);
        }

        static Transform Child(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t) return t;
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field) ?? throw new InvalidOperationException($"{target.GetType().Name}.{field} alanı bulunamadı.");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
