using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace PocketWatch.EditorTools
{
    /// <summary>
    /// Menü: Tools > Pocket Watch > Build Prototype Scene
    /// Tek tıkla klasörleri, placeholder sprite/sesleri, animasyonları, materyalleri, AudioMixer'ı,
    /// PocketWatch prefab'ını ve PocketWatchPrototype sahnesini oluşturur ve tüm Inspector bağlantılarını kurar.
    /// Var olan dosyaların üzerine yazmaz; sahne ya da prefab zaten varsa önce sorar.
    /// </summary>
    public static class PocketWatchPrototypeBuilder
    {
        const string ArtClock = "Assets/Art/Clock";
        const string ArtBackgrounds = "Assets/Art/Backgrounds";
        const string ArtEffects = "Assets/Art/Effects";
        const string AudioSfx = "Assets/Audio/SFX";
        const string AudioRoot = "Assets/Audio";
        const string Animations = "Assets/Animations";
        const string Prefabs = "Assets/Prefabs";
        const string Scenes = "Assets/Scenes";

        const string ScenePath = Scenes + "/PocketWatchPrototype.unity";
        const string PrefabPath = Prefabs + "/PocketWatch.prefab";
        const string MixerPath = AudioRoot + "/MainMixer.mixer";

        static readonly string[] Folders =
        {
            "Assets/Art", ArtClock, ArtBackgrounds, ArtEffects,
            AudioRoot, AudioSfx, "Assets/Audio/Ambient",
            Animations, Prefabs, Scenes,
            "Assets/Scripts", "Assets/Scripts/Clock", "Assets/Scripts/Camera", "Assets/Scripts/Audio", "Assets/Scripts/Effects"
        };

        // Piksel ölçüleri (32 PPU): 480x270 iç çözünürlük x4 = 1920x1080
        const int RefWidth = 480, RefHeight = 270;
        const int SecondHandOrder = 4, CenterCapOrder = 5;
        static float Px(float pixels) => pixels / PlaceholderArtGenerator.PPU;

        [MenuItem("Tools/Pocket Watch/Create Folders Only")]
        public static void CreateFolders()
        {
            foreach (var f in Folders) EnsureFolder(f);
            AssetDatabase.Refresh();
            Debug.Log("[PocketWatch] Klasör yapısı hazır.");
        }

        [MenuItem("Tools/Pocket Watch/Build Prototype Scene")]
        public static void Build() => Build(interactive: true);

        /// <summary>
        /// Komut satırı için: Unity.exe -batchmode -projectPath "..." -executeMethod PocketWatch.EditorTools.PocketWatchPrototypeBuilder.BuildFromCommandLine
        /// Diyalog göstermez; sahne zaten varsa dokunmadan çıkar, prefab varsa mevcut prefabı kullanır.
        /// </summary>
        public static void BuildFromCommandLine()
        {
            int code = 0;
            try
            {
                if (File.Exists(ScenePath)) { Debug.LogWarning("[PocketWatch] Sahne zaten var, değiştirilmedi."); }
                else Build(interactive: false);
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>
        /// Var olan sahne ve prefab'daki bağlantıları onarır (dosyaları yeniden oluşturmaz):
        /// prefab'daki ses çıkışını MainMixer/SFX grubuna, sahnedeki saatin kamera alanlarını ana kameraya bağlar.
        /// Menü: Tools > Pocket Watch > Repair Wiring. Komut satırı: -executeMethod PocketWatch.EditorTools.PocketWatchPrototypeBuilder.RepairWiringFromCommandLine
        /// </summary>
        [MenuItem("Tools/Pocket Watch/Repair Wiring")]
        public static void RepairWiring()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var group = mixer ? (mixer.FindMatchingGroups("SFX").FirstOrDefault() ?? mixer.FindMatchingGroups("Master").FirstOrDefault()) : null;
            if (!group) Debug.LogWarning($"[PocketWatch] {MixerPath} içinde SFX grubu bulunamadı; ses çıkışı bağlanmadı.");

            // 1) Prefab: ses çıkışı
            if (group && File.Exists(PrefabPath))
            {
                var root = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    var source = root.GetComponent<AudioSource>();
                    if (source) { source.outputAudioMixerGroup = group; EditorUtility.SetDirty(source); }
                    var audio = root.GetComponent<TickTockAudio>();
                    if (audio) SetRef(audio, "outputGroup", group);
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                    Debug.Log("[PocketWatch] Prefab ses çıkışı SFX grubuna bağlandı.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            // 2) Sahne: kamera bağlantıları
            if (!File.Exists(ScenePath)) { Debug.LogWarning($"[PocketWatch] {ScenePath} bulunamadı."); return; }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(c => c.CompareTag("MainCamera"));
            var focus = cam ? cam.GetComponent<CameraFocusController>() : null;
            foreach (var inspect in Object.FindObjectsByType<ClockInspectSequence>(FindObjectsSortMode.None))
                SetRef(inspect, "cameraFocus", focus);
            foreach (var click in Object.FindObjectsByType<ClockClickDetector>(FindObjectsSortMode.None))
                SetRef(click, "targetCamera", cam);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[PocketWatch] Sahne kamera bağlantıları kuruldu (kamera: {(cam ? cam.name : "YOK")}, focus: {(focus ? "var" : "YOK")}).");
        }

        public static void RepairWiringFromCommandLine()
        {
            int code = 0;
            try { RepairWiring(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>
        /// Var olan PocketWatch prefab'ına saniye ibresini ekler (başka hiçbir şeyi değiştirmez):
        /// SwayPivot altına SecondHand oluşturur, ClockHands.secondHand alanına bağlar, merkez kapağını ibrenin üstüne alır.
        /// Menü: Tools > Pocket Watch > Add Second Hand To Prefab.
        /// </summary>
        [MenuItem("Tools/Pocket Watch/Add Second Hand To Prefab")]
        public static void AddSecondHandToPrefab()
        {
            if (!File.Exists(PrefabPath)) throw new FileNotFoundException(PrefabPath);
            var sprite = PlaceholderArtGenerator.SecondHand(ArtClock);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var sway = root.transform.Find("SwayPivot");
                if (!sway) throw new InvalidOperationException("SwayPivot bulunamadı.");
                var minute = sway.Find("MinuteHand");
                var cap = sway.Find("CenterCap");

                var second = sway.Find("SecondHand");
                if (!second)
                {
                    var minuteRenderer = minute ? minute.GetComponent<SpriteRenderer>() : null;
                    var sr = CreateSprite("SecondHand", sway, sprite, minuteRenderer ? minuteRenderer.sharedMaterial : null, SecondHandOrder);
                    second = sr.transform;
                    if (minute) second.SetSiblingIndex(minute.GetSiblingIndex() + 1);
                }

                var capRenderer = cap ? cap.GetComponent<SpriteRenderer>() : null;
                if (capRenderer && capRenderer.sortingOrder <= SecondHandOrder) capRenderer.sortingOrder = CenterCapOrder;

                var hands = root.GetComponent<ClockHands>();
                if (!hands) throw new InvalidOperationException("ClockHands bulunamadı.");
                SetRef(hands, "secondHand", second);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[PocketWatch] Saniye ibresi prefab'a eklendi ve ClockHands'e bağlandı.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void AddSecondHandFromCommandLine()
        {
            int code = 0;
            try { AddSecondHandToPrefab(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        static bool Ask(bool interactive, string message, string ok, string cancel, bool batchAnswer)
            => interactive ? EditorUtility.DisplayDialog("Pocket Watch", message, ok, cancel) : batchAnswer;

        static void Build(bool interactive)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                const string msg = "Bu prototip URP 2D gerektiriyor. Project Settings > Graphics'te bir URP Asset (2D Renderer) atayın, sonra tekrar deneyin.";
                if (interactive) EditorUtility.DisplayDialog("Pocket Watch", msg, "Tamam");
                else throw new InvalidOperationException(msg);
                return;
            }

            bool sceneExists = File.Exists(ScenePath);
            if (sceneExists && !Ask(interactive,
                    $"{ScenePath} zaten var. Yeniden oluşturulsun mu? (Sahnedeki değişiklikler kaybolur)", "Yeniden oluştur", "İptal", false))
                return;

            if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreateFolders();

            // 1) Varlıklar (yalnızca eksik olanlar üretilir)
            var art = new ArtSet
            {
                Body = PlaceholderArtGenerator.Body(ArtClock),
                Crown = PlaceholderArtGenerator.Crown(ArtClock),
                Dial = PlaceholderArtGenerator.Dial(ArtClock),
                HourHand = PlaceholderArtGenerator.HourHand(ArtClock),
                MinuteHand = PlaceholderArtGenerator.MinuteHand(ArtClock),
                SecondHand = PlaceholderArtGenerator.SecondHand(ArtClock),
                CenterCap = PlaceholderArtGenerator.CenterCap(ArtClock),
                Glass = PlaceholderArtGenerator.Glass(ArtClock),
                GlassMask = PlaceholderArtGenerator.GlassMask(ArtClock),
                Shadow = PlaceholderArtGenerator.Shadow(ArtClock),
                LinkA = PlaceholderArtGenerator.ChainLinkA(ArtClock),
                LinkB = PlaceholderArtGenerator.ChainLinkB(ArtClock),
                Glint = PlaceholderArtGenerator.GlintStrip(ArtEffects),
                Dust = PlaceholderArtGenerator.Dust(ArtEffects),
                Background = PlaceholderArtGenerator.Background(ArtBackgrounds),
            };
            var tick = PlaceholderAudioGenerator.Tick(AudioSfx);
            var tock = PlaceholderAudioGenerator.Tock(AudioSfx);

            var litMat = EnsureMaterial($"{ArtEffects}/M_SpriteLit.mat", "Universal Render Pipeline/2D/Sprite-Lit-Default", null);
            var unlitMat = EnsureMaterial($"{ArtEffects}/M_SpriteUnlit.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default", null);
            var dustMat = EnsureMaterial($"{ArtEffects}/M_GoldDust.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default", art.Dust ? art.Dust.texture : null);
            var animator = EnsureAnimator();
            var sfxGroup = EnsureMixerGroup();

            // 2) Sahne
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = BuildCamera();
            BuildLighting();
            var bg = CreateSprite("Background", null, art.Background, litMat, -100);
            bg.transform.position = Vector3.zero;

            var watch = BuildWatch(art, litMat, unlitMat, dustMat, animator, tick, tock, sfxGroup);
            watch.transform.position = new Vector3(0f, IllustratedVisuals.WatchY, 0f);

            // Zinciri dünya konumunda yerleştir
            var rope = watch.GetComponentInChildren<ChainRope>();
            rope.RebuildLinks();
            rope.SettleNow(400);
            IllustratedVisuals.ApplyToWatch(watch); // V zincir ve sarkaç noktası

            // 3) Prefab
            GameObject instance = watch;
            bool savePrefab = !File.Exists(PrefabPath) || Ask(interactive,
                $"{PrefabPath} zaten var. Üzerine yazılsın mı?\n'Hayır' derseniz mevcut prefab sahneye yerleştirilir.", "Üzerine yaz", "Hayır", false);
            if (savePrefab)
            {
                // Dönen değer prefab ASSET'inin köküdür; sahnedeki bağlı örnek 'watch' olarak kalır.
                PrefabUtility.SaveAsPrefabAssetAndConnect(watch, PrefabPath, InteractionMode.AutomatedAction);
                instance = watch;
            }
            else
            {
                Object.DestroyImmediate(watch);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = new Vector3(0f, IllustratedVisuals.WatchY, 0f);
            }

            // Sahneye özgü bağlantılar (prefab sahne objelerine referans tutamaz)
            var inspect = instance.GetComponent<ClockInspectSequence>();
            if (inspect) SetRef(inspect, "cameraFocus", camera.GetComponent<CameraFocusController>());
            var click = instance.GetComponent<ClockClickDetector>();
            if (click) SetRef(click, "targetCamera", camera.GetComponent<Camera>());

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = instance;
            Debug.Log("[PocketWatch] PocketWatchPrototype sahnesi hazır. Play'e basıp saate tıklayın. 'PH_' ile başlayan tüm görseller/sesler geçicidir.");
        }

        // ------------------------------------------------------------------ scene parts

        static GameObject BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = RefHeight / 2f / PlaceholderArtGenerator.PPU;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(4, 15, 20, 255);
            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>();

            var ppc = go.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PlaceholderArtGenerator.PPU;
            ppc.refResolutionX = RefWidth;
            ppc.refResolutionY = RefHeight;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            ppc.enabled = false; // yüksek çözünürlüklü görseller 480x270'e indirilmesin

            var focus = go.AddComponent<CameraFocusController>();
            SetRef(focus, "pixelPerfect", ppc);
            return go;
        }

        static void BuildLighting()
        {
            var root = new GameObject("Lighting");
            var global = CreateLight("Global Light 2D", root.transform, Light2D.LightType.Global, new Color(0.72f, 0.86f, 0.9f), 0.7f);
            global.transform.localPosition = Vector3.zero;

            var mood = CreateLight("Turquoise Mood Light 2D", root.transform, Light2D.LightType.Point, new Color(0.25f, 0.8f, 0.75f), 0.55f, 6f, 0.5f);
            mood.transform.localPosition = new Vector3(-3f, 2.6f, 0f);
        }

        static GameObject BuildWatch(ArtSet art, Material lit, Material unlit, Material dustMat,
            RuntimeAnimatorController animatorController, AudioClip tick, AudioClip tock, AudioMixerGroup sfxGroup)
        {
            var root = new GameObject("PocketWatch");
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = Px(48);

            // Gölge (sallanmaz, yere düşer)
            var shadow = CreateSprite("Shadow", root.transform, art.Shadow, unlit, -20);
            shadow.transform.localPosition = new Vector3(Px(4), Px(-5), 0f);
            shadow.color = new Color(0f, 0.02f, 0.03f, 0.45f);

            // Sallanan gövde grubu
            var sway = new GameObject("SwayPivot");
            sway.transform.SetParent(root.transform, false);
            var anim = sway.AddComponent<Animator>();
            anim.runtimeAnimatorController = animatorController;

            var crown = CreateSprite("Crown", sway.transform, art.Crown, lit, -2);
            crown.transform.localPosition = new Vector3(0f, Px(45), 0f);
            var chainAnchor = new GameObject("ChainAnchor").transform;
            chainAnchor.SetParent(crown.transform, false);
            chainAnchor.localPosition = new Vector3(Px(-4), Px(26), 0f);

            CreateSprite("Body", sway.transform, art.Body, lit, 0);
            var dial = CreateSprite("Dial", sway.transform, art.Dial, lit, -1);
            var hour = CreateSprite("HourHand", sway.transform, art.HourHand, lit, 2);
            var minute = CreateSprite("MinuteHand", sway.transform, art.MinuteHand, lit, 3);
            var second = CreateSprite("SecondHand", sway.transform, art.SecondHand, lit, SecondHandOrder);
            var cap = CreateSprite("CenterCap", sway.transform, art.CenterCap, lit, CenterCapOrder);

            // Cam + maske + parıltılar
            var glass = CreateSprite("Glass", sway.transform, art.Glass, unlit, 6);
            var maskGo = new GameObject("GlassMask");
            maskGo.transform.SetParent(glass.transform, false);
            var mask = maskGo.AddComponent<SpriteMask>();
            mask.sprite = art.GlassMask;
            mask.alphaCutoff = 0.1f;

            var glint = CreateSprite("GlassGlint", glass.transform, art.Glint, unlit, 7);
            glint.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            glint.transform.localPosition = new Vector3(-1.5f, 0.6f, 0f);
            glint.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            glint.color = new Color(1f, 1f, 0.94f, 0f);

            var flash = CreateSprite("GlassFlash", glass.transform, art.GlassMask, unlit, 8);
            flash.color = new Color(1f, 0.98f, 0.9f, 0f);

            var sheen = CreateLight("MetalSheenLight", sway.transform, Light2D.LightType.Point, new Color(1f, 0.9f, 0.7f), 0f, Px(28), 0f);
            var pulse = CreateLight("TickPulseLight", sway.transform, Light2D.LightType.Point, new Color(1f, 0.82f, 0.5f), 0f, Px(30), 0f);

            // Zincir
            var endAnchor = new GameObject("ChainEndAnchor").transform;
            endAnchor.SetParent(root.transform, false);
            endAnchor.localPosition = new Vector3(-3.2f, -2.2f, 0f);

            var chainGo = new GameObject("Chain");
            chainGo.transform.SetParent(root.transform, false);
            var rope = chainGo.AddComponent<ChainRope>();
            SetRef(rope, "startAnchor", chainAnchor);
            SetRef(rope, "endAnchor", endAnchor);
            SetRef(rope, "linkSpriteA", art.LinkA);
            SetRef(rope, "linkSpriteB", art.LinkB);
            SetRef(rope, "linkMaterial", lit);
            var chainGlint = chainGo.AddComponent<ChainGlint>();
            SetRef(chainGlint, "chain", rope);

            // Altın parçacıklar
            BuildGoldDust(root.transform, dustMat);

            // Davranış bileşenleri (kök objede)
            var hands = root.AddComponent<ClockHands>();
            SetRef(hands, "hourHand", hour.transform);
            SetRef(hands, "minuteHand", minute.transform);
            SetRef(hands, "secondHand", second.transform);

            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = sfxGroup;
            var audio = root.AddComponent<TickTockAudio>();
            SetRef(audio, "clockHands", hands);
            SetRef(audio, "tickClip", tick);
            SetRef(audio, "tockClip", tock);
            SetRef(audio, "outputGroup", sfxGroup);

            var glassGlint = glass.gameObject.AddComponent<GlassGlint>();
            SetRef(glassGlint, "glintStrip", glint);
            SetRef(glassGlint, "flashOverlay", flash);

            var metal = sway.AddComponent<MetalSheen>();
            SetRef(metal, "sheenLight", sheen);
            SetRef(metal, "center", sway.transform);

            var tickPulse = sway.AddComponent<TickPulse>();
            SetRef(tickPulse, "clockHands", hands);
            SetRef(tickPulse, "pulseLight", pulse);
            SetRef(tickPulse, "punchTarget", cap.transform);

            var click = root.AddComponent<ClockClickDetector>();
            var inspect = root.AddComponent<ClockInspectSequence>();
            SetRef(inspect, "clickDetector", click);
            SetRef(inspect, "focusPoint", dial.transform);
            SetRef(inspect, "tickTockAudio", audio);
            SetRef(inspect, "glassGlint", glassGlint);
            SetRef(inspect, "watchAnimator", anim);

            return root;
        }

        static void BuildGoldDust(Transform parent, Material mat)
        {
            var go = new GameObject("GoldDust");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
            main.startSize = Px(3);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.95f, 0.7f));
            main.gravityModifier = -0.01f;
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 1.5f; // seyrek

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.9f;
            shape.radiusThickness = 0.35f;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = grad;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = 20;
        }

        // ------------------------------------------------------------------ assets

        static RuntimeAnimatorController EnsureAnimator()
        {
            string idlePath = $"{Animations}/Watch_Idle.anim";
            string nudgePath = $"{Animations}/Watch_Nudge.anim";
            string controllerPath = $"{Animations}/PocketWatch.controller";

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (existing) return existing;

            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath);
            if (!idle)
            {
                idle = new AnimationClip { frameRate = 30 };
                SetCurve(idle, "localEulerAnglesRaw.z", (0f, 0f), (1.5f, 1.2f), (3f, 0f), (4.5f, -1.2f), (6f, 0f));
                SetCurve(idle, "m_LocalPosition.y", (0f, 0f), (3f, Px(1)), (6f, 0f));
                FreezeOtherAxes(idle, 6f);
                var s = AnimationUtility.GetAnimationClipSettings(idle);
                s.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(idle, s);
                AssetDatabase.CreateAsset(idle, idlePath);
            }

            var nudge = AssetDatabase.LoadAssetAtPath<AnimationClip>(nudgePath);
            if (!nudge)
            {
                nudge = new AnimationClip { frameRate = 30 };
                SetCurve(nudge, "localEulerAnglesRaw.z", (0f, 0f), (0.1f, -4f), (0.3f, 3f), (0.5f, -1.5f), (0.65f, 0.5f), (0.8f, 0f));
                SetCurve(nudge, "m_LocalPosition.y", (0f, 0f), (0.12f, Px(2)), (0.4f, 0f), (0.8f, 0f));
                FreezeOtherAxes(nudge, 0.8f);
                AssetDatabase.CreateAsset(nudge, nudgePath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Nudge", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idle;
            var nudgeState = sm.AddState("Nudge");
            nudgeState.motion = nudge;
            sm.defaultState = idleState;

            var toNudge = idleState.AddTransition(nudgeState);
            toNudge.hasExitTime = false;
            toNudge.duration = 0.05f;
            toNudge.AddCondition(AnimatorConditionMode.If, 0f, "Nudge");

            var back = nudgeState.AddTransition(idleState);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0.15f;

            AssetDatabase.SaveAssets();
            return controller;
        }

        static void SetCurve(AnimationClip clip, string property, params (float t, float v)[] keys)
        {
            var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), property), curve);
        }

        static void FreezeOtherAxes(AnimationClip clip, float length)
        {
            foreach (var p in new[] { "localEulerAnglesRaw.x", "localEulerAnglesRaw.y", "m_LocalPosition.x", "m_LocalPosition.z" })
                SetCurve(clip, p, (0f, 0f), (length, 0f));
        }

        static Material EnsureMaterial(string path, string shaderName, Texture texture)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            var shader = Shader.Find(shaderName) ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            if (texture) mat.mainTexture = texture;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// MainMixer (Master > SFX) oluşturmayı dener. Unity bunun için herkese açık API sunmadığından
        /// editörün dahili AudioMixerController sınıfı kullanılır; başarısız olursa elle kurulum talimatı loglanır.
        /// </summary>
        static AudioMixerGroup EnsureMixerGroup()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (!mixer)
            {
                try
                {
                    var type = typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
                    const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                    var controller = type.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { MixerPath });
                    var master = type.GetProperty("masterGroup", all).GetValue(controller);
                    var sfx = type.GetMethod("CreateNewGroup", all).Invoke(controller, new object[] { "SFX", false });
                    type.GetMethod("AddChildToParent", all).Invoke(controller, new[] { sfx, master });
                    try { type.GetMethod("AddGroupToCurrentView", all)?.Invoke(controller, new[] { sfx }); }
                    catch (Exception viewError) { Debug.Log("[PocketWatch] SFX grubu mixer görünümüne eklenemedi (önemsiz): " + (viewError.InnerException ?? viewError).Message); }
                    EditorUtility.SetDirty((Object)controller);
                    AssetDatabase.SaveAssets();
                    mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                }
                catch (Exception e) when (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
                {
                    // Mixer ve grup oluştu, yalnızca isteğe bağlı bir adım (ör. görünüm) başarısız oldu.
                    Debug.Log("[PocketWatch] Mixer oluşturuldu; isteğe bağlı adım atlandı: " + (e.InnerException ?? e).Message);
                    AssetDatabase.SaveAssets();
                    mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[PocketWatch] AudioMixer otomatik oluşturulamadı. Elle kurun: Assets/Audio > Create > Audio Mixer > 'MainMixer', " +
                                     "Master altına 'SFX' grubu ekleyin, sonra PocketWatch > TickTockAudio > Output Group alanına SFX'i atayın.\n" + (e.InnerException ?? e).Message);
                    return null;
                }
            }
            if (!mixer) return null;
            var groups = mixer.FindMatchingGroups("SFX");
            return groups.Length > 0 ? groups[0] : mixer.FindMatchingGroups("Master").FirstOrDefault();
        }

        // ------------------------------------------------------------------ helpers

        static SpriteRenderer CreateSprite(string name, Transform parent, Sprite sprite, Material mat, int order)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat) sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            return sr;
        }

        static Light2D CreateLight(string name, Transform parent, Light2D.LightType type, Color color, float intensity,
            float outerRadius = 1f, float innerRadius = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.color = color;
            light.intensity = intensity;
            if (type == Light2D.LightType.Point)
            {
                light.pointLightOuterRadius = outerRadius;
                light.pointLightInnerRadius = innerRadius;
            }

            // Işığın tüm sorting layer'ları etkilemesini sağla
            var so = new SerializedObject(light);
            var layersProp = so.FindProperty("m_ApplyToSortingLayers");
            if (layersProp != null)
            {
                var layers = SortingLayer.layers;
                layersProp.arraySize = layers.Length;
                for (int i = 0; i < layers.Length; i++) layersProp.GetArrayElementAtIndex(i).intValue = layers[i].id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return light;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PocketWatch] {target.GetType().Name}.{field} alanı bulunamadı.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        struct ArtSet
        {
            public Sprite Body, Crown, Dial, HourHand, MinuteHand, SecondHand, CenterCap, Glass, GlassMask, Shadow;
            public Sprite LinkA, LinkB, Glint, Dust, Background;
        }
    }
}
