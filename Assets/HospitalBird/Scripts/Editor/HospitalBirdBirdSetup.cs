using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NoraHospitalBird.EditorTools
{
    /// <summary>
    /// Kuşu sahneye kurar: referans tasarımdan kesilmiş parçalar, iskelet (BirdRig), ayrı durumlar ve sıra (BirdSequence).
    /// HospitalBirdSceneBuilder sahneyi kurarken bu sınıfı çağırır; kuş sistemi sahne kurulumundan bağımsızdır.
    /// Referans koordinatları: tasarım sayfası (1536x1024) pikseli.
    /// </summary>
    [InitializeOnLoad]
    public static class HospitalBirdBirdSetup
    {
        const string BirdArt = HospitalBirdSceneBuilder.Art + "/Bird";
        // Kuşun sahnedeki ölçeği: referans pikselinin 0,36'sı (ayaktan başa ~200 px).
        public const float BodyPPU = 100f / 0.36f;
        public const float WingPPU = 122f;
        static readonly Vector2 Feet = new Vector2(548, 640);
        static Vector2 BodyLocal(float x, float y) => new Vector2((x - Feet.x) / BodyPPU, (Feet.y - y) / BodyPPU);

        static HospitalBirdBirdSetup() { HospitalBirdSceneBuilder.BirdSetupHook = Setup; }

        struct PartInfo { public int x0, y0, x1, y1; public Vector2 pivot; public float angle; }

        static Dictionary<string, PartInfo> ReadParts()
        {
            var d = new Dictionary<string, PartInfo>();
            foreach (var line in File.ReadAllLines(BirdArt + "/HB_BirdParts.txt"))
            {
                var a = line.Split(' ');
                if (a.Length < 8) continue;
                var ci = CultureInfo.InvariantCulture;
                d[a[0]] = new PartInfo
                {
                    x0 = int.Parse(a[1]), y0 = int.Parse(a[2]), x1 = int.Parse(a[3]), y1 = int.Parse(a[4]),
                    pivot = new Vector2(float.Parse(a[5], ci), float.Parse(a[6], ci)), angle = float.Parse(a[7], ci)
                };
            }
            return d;
        }

        static void Import(string name, Vector2 pivot, float ppu, bool fullRect)
        {
            var path = BirdArt + "/" + name + ".png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!ti) throw new Exception("Resim bulunamadı: " + path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot;
            s.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ti.SetTextureSettings(s);
            ti.mipmapEnabled = true; ti.alphaIsTransparency = true;     // küçültülerek çizildiği için mipmap
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Trilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }

        static SpriteRenderer Part(string name, string sprite, Transform parent, Vector2 local, Material mat, int order, Color? tint = null)
        {
            var go = HospitalBirdSceneBuilder.Sprite(name, parent, BirdArt + "/" + sprite + ".png", mat, order);
            go.transform.localPosition = local;
            var r = go.GetComponent<SpriteRenderer>();
            if (tint.HasValue) r.color = tint.Value;
            return r;
        }

        static Transform Node(string name, Transform parent, Vector2 local)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; return t;
        }

        public static void Setup(Transform sill, Material unlit)
        {
            AssetDatabase.Refresh();
            var parts = ReadParts();
            foreach (var kv in parts)
            {
                bool wing = kv.Key.StartsWith("HB_Bird_WingS");
                Import(kv.Key, kv.Value.pivot, wing ? WingPPU : BodyPPU, kv.Key == "HB_Bird_Body");
            }
            Import("HB_Bird_Shadow", new Vector2(0.5f, 0.5f), 100f, false);
            Import("HB_Crumb", new Vector2(0.5f, 0.5f), 400f, false);
            var bendMat = HospitalBirdSceneBuilder.Mat("M_HB_BirdFeatherBend", "Nora/BirdFeatherBend");
            int O = HospitalBirdSceneBuilder.OrderBird;

            var root = new GameObject("HospitalBird").transform;
            root.position = sill.position;
            var rig = root.gameObject.AddComponent<BirdRig>();

            var shadow = HospitalBirdSceneBuilder.Sprite("SillShadow", root, BirdArt + "/HB_Bird_Shadow.png", unlit, HospitalBirdSceneBuilder.OrderSill + 2);
            var visual = Node("Visual", root, Vector2.zero);
            var body = Node("Body", visual, Vector2.zero);

            var bodyR = Part("BodySprite", "HB_Bird_Body", body, Vector2.zero, bendMat, O + 10);
            var neckFill = Part("NeckFill", "HB_Bird_NeckFill", body, BodyLocal(690, 236), unlit, O + 9);
            var neck = Node("Neck", body, BodyLocal(690, 236));
            Part("Head", "HB_Bird_Head", neck, Vector2.zero, unlit, O + 12);
            var beak = Node("BeakTip", neck, new Vector2((830 - 690) / BodyPPU, (236 - 210) / BodyPPU));
            var tassel = Part("Tassel", "HB_Bird_Tassel", body, BodyLocal(733, 404), unlit, O + 13).transform;

            var farTint = new Color(0.62f, 0.56f, 0.66f, 1f);
            var legFar = Part("LegFar", "HB_Bird_Leg", body, BodyLocal(522, 548), unlit, O + 8, farTint).transform;
            var legNear = Part("LegNear", "HB_Bird_Leg", body, BodyLocal(566, 548), unlit, O + 9).transform;

            // Açık kanatlar: omuz noktasında, dilimler omuz etrafında döner.
            Vector2 shoulder = BodyLocal(600, 318);
            var wingNear = Node("WingNear", body, shoulder);
            var wingFar = Node("WingFar", body, shoulder + new Vector2(-0.04f, 0.03f));
            var nearSlices = new List<Transform>(); var farSlices = new List<Transform>();
            var nearR = new List<SpriteRenderer>(); var farR = new List<SpriteRenderer>();
            var angles = new List<float>();
            for (int i = 0; i < 8; i++)
            {
                string n = "HB_Bird_WingS" + i;
                if (!parts.ContainsKey(n)) break;
                angles.Add(parts[n].angle);
                // yakın kanat: uç tüyleri (büyük indeks) en üstte; uzak kanat gövdenin arkasında, koyu
                var rn = Part("Feathers_" + i, n, wingNear, Vector2.zero, unlit, O + 20 + i);
                var rf = Part("Feathers_" + i, n, wingFar, Vector2.zero, unlit, O + i, farTint);
                nearSlices.Add(rn.transform); nearR.Add(rn); farSlices.Add(rf.transform); farR.Add(rf);
            }

            rig.visual = visual; rig.body = body; rig.neck = neck; rig.tassel = tassel;
            rig.wingNear = wingNear; rig.wingFar = wingFar;
            rig.wingNearSlices = nearSlices.ToArray(); rig.wingFarSlices = farSlices.ToArray();
            rig.wingNearRenderers = nearR.ToArray(); rig.wingFarRenderers = farR.ToArray();
            rig.legNear = legNear; rig.legFar = legFar;
            rig.bodyRenderer = bodyR; rig.shadow = shadow.GetComponent<SpriteRenderer>(); rig.beakTip = beak; rig.neckFill = neckFill.transform;
            rig.neckRest = BodyLocal(690, 236);
            rig.legNearRest = BodyLocal(566, 548); rig.legFarRest = BodyLocal(522, 548);
            rig.sliceRestAngles = angles.ToArray(); rig.wingRestDir = 146f;
            rig.shadowOffset = new Vector2(0.06f, -0.03f);
            rig.hipToSole = new Vector2((46f - 44f) / BodyPPU, -(104f - 8f) / BodyPPU);
            var bp = parts["HB_Bird_Body"];
            float bw = bp.x1 - bp.x0, bh = bp.y1 - bp.y0;
            rig.tailRootUV = new Vector2((470 - bp.x0) / bw, 1f - (585 - bp.y0) / bh);
            rig.tailDirUV = new Vector2(-0.42f, -0.9f).normalized;
            rig.tailLengthPx = 470f;

            // Durumlar
            var states = new GameObject("States").transform; states.SetParent(root, false);
            var path = new GameObject("FlightPath").transform; path.SetParent(root, false);
            Transform PathPt(string n, float x, float y) { var t = Node(n, path, Vector2.zero); t.position = HospitalBirdSceneBuilder.P(x, y); return t; }
            var flight = states.gameObject.AddComponent<BirdFlightStep>();
            flight.duration = 3.8f;
            flight.p0 = PathPt("P0_Start_OffFrame", 120, 300);
            flight.p1 = PathPt("P1", 520, 150);
            flight.p2 = PathPt("P2", 840, 430);
            flight.p3 = PathPt("P3_Approach", 965, 600);
            var landing = states.gameObject.AddComponent<BirdLandingStep>();
            landing.duration = 1.7f; landing.touchdown = 0.6f; landing.landing = root; landing.flight = flight;
            var fold = states.gameObject.AddComponent<BirdWingFoldStep>();
            fold.duration = 1.5f; fold.landing = root;
            var forage = states.gameObject.AddComponent<BirdForageStep>();
            forage.landing = root; forage.pecks = 4; forage.seed = 7; forage.duration = 1f; forage.Plan();
            var idle = states.gameObject.AddComponent<BirdIdleStep>();
            idle.landing = root; idle.duration = 6f;

            var seq = root.gameObject.AddComponent<BirdSequence>();
            seq.rig = rig; seq.steps = new List<BirdStep> { flight, landing, fold, forage, idle };
            seq.startDelay = 1.2f;

            // Taneler: her gagalamanın temas anındaki gaga ucuna konur (gaga gerçekten tanelere değsin).
            var crumbs = new List<SpriteRenderer>();
            float sillFar = HospitalBirdSceneBuilder.P(0, HospitalBirdSceneBuilder.SillFarY + 6).y;
            float sillNear = HospitalBirdSceneBuilder.P(0, HospitalBirdSceneBuilder.SillNearY - 10).y;
            for (int i = 0; i < forage.pecks; i++)
            {
                float t = seq.StartOf(forage) + forage.ContactTime(i);
                seq.Evaluate(t);
                Vector2 tip = beak.position;
                var c = HospitalBirdSceneBuilder.Sprite("Crumb_" + i, root, BirdArt + "/HB_Crumb.png", unlit, HospitalBirdSceneBuilder.OrderSill + 3);
                c.transform.position = new Vector3(tip.x + 0.01f * (i - 1.5f), Mathf.Clamp(tip.y - 0.012f, sillFar, sillNear), 0f);
                c.transform.localScale = Vector3.one * (0.8f + 0.25f * BirdEase.Hash(11, i));
                crumbs.Add(c.GetComponent<SpriteRenderer>());
                Debug.Log($"[HospitalBird] Gagalama {i + 1}: temas {t:0.00} sn, gaga ucu {tip} (pervaz {sillFar:0.000}..{sillNear:0.000})");
            }
            forage.crumbs = crumbs.ToArray();
            seq.Evaluate(0f);
            EditorUtility.SetDirty(rig);
        }
    }
}
