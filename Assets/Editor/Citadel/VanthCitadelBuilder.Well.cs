using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.EditorTools
{
    /// <summary>
    /// 7. THE LANTERN WELL, behind the Light Relay's seal: a 48 x 62 m shaft, 66 m high, with galleries one above
    /// another. The relay's light comes through the seal into a conduit and must be carried up to a door at the top.
    ///
    ///  Section, looking north (x east; y up):                  Plan (z north):
    ///    L3 -102  ............[ DOOR ]......  (north balcony)     z 926 ---[door]----------------------------
    ///    L2 -112                     ======== (east gallery)       L1 |   B1 drawbridge (RING_A)    lift| E1
    ///    L1 -124 =====          (spiral)  E1 =====                     |  M3>....... RING_A in east wall   |
    ///    G  -136 ------- M1 ---- conduit ----------                   |  SP1 bridge  stair             |L2
    ///                                                                  |  S1  U1    M1    U2+spiral S2  |
    ///                                                                z 864 --[entrance]   RING_B above it--
    ///
    /// The route, one new thing at a time, then together:
    ///  1. CRACKED (ground): M1 splits the light. The true share goes west to U1, which sends it straight up; the
    ///     weak share wakes a lumen post under the HANGING BRIDGE (while lit), which steadies, and the player climbs
    ///     the stair and crosses to the west gallery L1. Weak light never wakes a lens.
    ///  2. HANGING PANELS (L1): S1, out over the well on a bracket, takes the rising light and sends it level.
    ///     North, it reaches M3, which is UNSTABLE: it sags a notch after each turn. Set one notch past, it settles
    ///     east and sends the light across the well into RING_A, hidden in a distant opening in the east wall. The
    ///     DRAWBRIDGE (once) lowers from both sides, for good.
    ///  3. MATERIALIZING (E1): turned east, S1's light reaches U2, which sends it up a column: a lumen ring on the
    ///     column gathers STEPS OF LIGHT round it (while lit) from the east gallery E1 up to L2.
    ///  4. MISALIGNED (L2): S2 takes the column and sends it out askew and climbing. One notch strikes the pale veil
    ///     above the entrance (behind the player when they came in): it rolls aside and RING_B behind it takes the
    ///     light: the old LIFT starts to run (once) between L2 and the balcony L3.
    ///  5. PARTIAL, together (L3): another notch of S2 reaches M5, whose plate is half gone, on a carriage. Slid so the
    ///     whole part meets the light, it sends it into RING_C over the DOOR (once): the door opens on the way out.
    /// Nothing can be lost: every panel turns again, the carriage slides back, what holds while lit can be lit
    /// again from below, and every fall lands on a floor that leads back up.
    /// </summary>
    public static partial class VanthCitadelBuilder
    {
        const string WellKitDir = KitDir + "/LightWell";
        const float WG = -136f, WL1 = -124f, WE1 = -124f, WL2 = -112f, WL3 = -102f, WCeil = -70f;
        static Material mLumenGrain, mLumenStone;
        static LightWell wellRef;
        static Vector3 wellExit;

        // Panels: notches (yaw of the face normal) in turning order.
        static readonly float[] M1Yaws = { 180f, 202.5f, 225f, 247.5f };                             // cracked, ground
        static readonly float[] S1Yaws = { 0f, 45f, 90f };                                          // hanging, L1
        static readonly float[] M3Yaws = { 90f, 112.5f, 135f, 157.5f };                             // unstable, L1
        static readonly float[] S2Yaws = { 337.5f, 315f, 292.5f, 270f, 247.5f, 225f, 202.5f, 180f }; // misaligned, L2
        const int S2RingB = 7, S2M5 = 0;
        const float M5Yaw = 219.375f; // the partial panel's face: sends the light from S2 west, to RING_C over the door

        static Mesh WKit(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{WellKitDir}/{name}.fbx")) if (o is Mesh m) return m;
            Debug.LogError($"[citadel] well kit mesh missing: {name} (run ArtSource/Blender/Citadel/vanth_light_well_kit.py)");
            return null;
        }

        static GameObject WPiece(Transform parent, string name, string kit, Material mat, Vector3 pos, Quaternion rot, bool moving, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.AddComponent<MeshFilter>().sharedMesh = WKit(kit);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!moving) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static Quaternion Yaw(float y) => Quaternion.Euler(0f, y, 0f);

        /// <summary>A panel's face normal exactly as RelayMirror computes it.</summary>
        static Vector3 FaceNormal(float yaw, float tilt, float misYaw = 0f, float misPitch = 0f)
            => Yaw(yaw) * Quaternion.Euler(-(tilt + misPitch), misYaw, 0f) * Vector3.forward;

        // ------------------------------------------------------------------ materials
        static void WellMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var grain = LumenGrain();
            mLumenGrain = Own("V_Cit_LumenGrain", lit, m =>
            {
                m.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.85f));
                m.SetTexture("_BaseMap", grain); m.SetTextureScale("_BaseMap", new Vector2(0.45f, 0.45f));
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest;
                m.SetFloat("_Smoothness", 0.3f); m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.12f, 0.13f, 0.155f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
            mLumenStone = Own("V_Cit_LumenStone", lit, m =>
            {
                m.SetColor("_BaseColor", new Color(0.09f, 0.095f, 0.1f));
                m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.02f, 0.021f, 0.025f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
        }

        /// <summary>Tileable grain (value noise, rank-equalized so the alpha cutoff sweeps the stone in evenly).</summary>
        static Texture2D LumenGrain()
        {
            string path = MatDir + "/T_LumenGrain.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int n = 128;
            var rnd = new System.Random(1913);
            var v = new float[n * n];
            foreach (var (cells, amp) in new[] { (8, 1f), (16, 0.5f), (32, 0.25f) })
            {
                var g = new float[cells * cells];
                for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble();
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float fx = x * cells / (float)n, fy = y * cells / (float)n;
                        int x0 = (int)fx, y0 = (int)fy; float tx = fx - x0, ty = fy - y0;
                        tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                        float G(int a, int b) => g[(b % cells) * cells + (a % cells)];
                        float s = Mathf.Lerp(Mathf.Lerp(G(x0, y0), G(x0 + 1, y0), tx), Mathf.Lerp(G(x0, y0 + 1), G(x0 + 1, y0 + 1), tx), ty);
                        v[y * n + x] += s * amp;
                    }
            }
            var order = new int[v.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            System.Array.Sort(order, (a, b) => v[a].CompareTo(v[b]));
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int r = 0; r < order.Length; r++)
            {
                byte a = (byte)Mathf.RoundToInt(255f * r / (order.Length - 1));
                px[order[r]] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture = false; imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
            imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>A wall slab from min to max with rectangular holes. 'alongX': the wall spans x (thin in z) and
        /// holes are (x, y) rects; otherwise it spans z and holes are (z, y) rects.</summary>
        static void HoledWall(Transform g, string name, Vector3 min, Vector3 max, Material mat, bool alongX, params Rect[] holes)
        {
            float u0 = alongX ? min.x : min.z, u1 = alongX ? max.x : max.z;
            var cuts = new List<float> { u0, u1 };
            foreach (var h in holes) { cuts.Add(Mathf.Clamp(h.xMin, u0, u1)); cuts.Add(Mathf.Clamp(h.xMax, u0, u1)); }
            cuts.Sort();
            int k = 0;
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1];
                if (b - a < 0.01f) continue;
                float mid = (a + b) * 0.5f;
                var ys = new List<(float, float)>();
                foreach (var h in holes) if (mid > h.xMin && mid < h.xMax) ys.Add((h.yMin, h.yMax));
                ys.Sort((p, q) => p.Item1.CompareTo(q.Item1));
                float y = min.y;
                foreach (var (h0, h1) in ys)
                {
                    if (h0 > y + 0.01f) Seg(a, b, y, Mathf.Min(h0, max.y));
                    y = Mathf.Max(y, h1);
                }
                if (max.y > y + 0.01f) Seg(a, b, y, max.y);
            }
            void Seg(float a, float b, float y0, float y1)
            {
                Vector3 lo = alongX ? new Vector3(a, y0, min.z) : new Vector3(min.x, y0, a);
                Vector3 hi = alongX ? new Vector3(b, y1, max.z) : new Vector3(max.x, y1, b);
                BX(g, $"{name}_{k++}", lo, hi, mat);
            }
        }

        static Rect Hole(float u, float y, float w, float h) => new Rect(u - w * 0.5f, y - h * 0.5f, w, h);

        /// <summary>A lens ring set in a wall (no pillar): aperture at 'centre', light must travel along 'axis'.</summary>
        static RelayReceiver WallRing(Transform g, string name, Vector3 centre, Vector3 axis, float pitch)
        {
            var rot = Quaternion.LookRotation(axis.normalized, Mathf.Abs(axis.normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
            var root = new GameObject(name); root.transform.SetParent(g, false);
            root.transform.SetPositionAndRotation(centre - rot * V(0f, 3f, 0f), rot);
            var rec = root.AddComponent<RelayReceiver>();
            RPiece(root.transform, "Ring", "VL_ReceiverRing", mWall, Vector3.zero, 0f, true).transform.localRotation = Quaternion.identity;
            var glass = RPiece(root.transform, "Lens", "VL_ReceiverLens", mLens, Vector3.zero, 0f, true, false);
            var collar = new GameObject("Collar"); collar.transform.SetParent(root.transform, false);
            collar.AddComponent<MeshFilter>().sharedMesh = WKit("VW_RingCollar");
            collar.AddComponent<MeshRenderer>().sharedMaterial = mCit;
            var ap = new GameObject("Aperture").transform; ap.SetParent(root.transform, false);
            ap.localPosition = V(0f, 3f, 0f); ap.localRotation = Quaternion.identity;
            rec.aperture = ap;
            rec.glows = new[] { glass.GetComponent<Renderer>() };
            rec.glowLight = PointLight(root.transform, "LensLight", Vector3.zero, new Color(0.9f, 0.94f, 1f), 0f, 9f);
            rec.glowLight.transform.position = centre - axis.normalized * 1.2f;
            rec.pitch = pitch;
            return rec;
        }

        static RelayLumen Lumen(GameObject go, RelayLumen.Kind kind, float radius, float light)
        {
            var l = go.AddComponent<RelayLumen>();
            l.kind = kind; l.radius = radius;
            l.glows = new[] { go.GetComponent<Renderer>() };
            l.darkColor = new Color(0.09f, 0.095f, 0.1f); l.litColor = new Color(0.72f, 0.75f, 0.82f);
            if (light > 0f) { l.glowLight = PointLight(go.transform, "LumenLight", Vector3.zero, new Color(0.86f, 0.9f, 1f), 0f, 7f); l.glowLight.transform.localPosition = Vector3.zero; l.lightIntensity = light; }
            return l;
        }

        /// <summary>A panel on a plinth (turning) or a tilt cradle (fixed), standing on 'floor' at (x, z).</summary>
        static RelayMirror StandingPanel(Transform g, string name, Vector3 floor, float[] yaws, int start, float tilt, bool cradle,
            RelayMirror.Damage damage, string plateKit)
        {
            var root = new GameObject(name); root.transform.SetParent(g, false); root.transform.position = floor;
            var m = root.AddComponent<RelayMirror>();
            Transform turn;
            if (cradle)
            {
                turn = new GameObject("Turntable").transform; turn.SetParent(root.transform, false);
                var c = WPiece(turn, "Cradle", "VW_TiltCradle", mWall, floor, Yaw(yaws[start]), true);
                BoxCol(c, V(2.2f, 0.62f, 2.2f), V(0f, 0.31f, 0f));
            }
            else
            {
                var plinth = RPiece(root.transform, "Plinth", "VL_MirrorPlinth", mCit, Vector3.zero, 0f, false);
                BoxCol(plinth, V(2.9f, 0.6f, 2.9f), V(0f, 0.3f, 0f));
                foreach (float y in yaws)
                {
                    float r = 1.33f;
                    var tick = B(root.transform, $"Range_{y:000.0}", V(0.07f, 0.04f, 0.22f), V(Mathf.Sin(y * Mathf.Deg2Rad) * r, 0.585f, Mathf.Cos(y * Mathf.Deg2Rad) * r), mWhite, false, 0f, V(0f, y, 0f), true, false);
                    tick.AddComponent<Vanth.Environment.HdrTint>().color = new Color(2.2f, 2.35f, 2.6f) * 0.35f;
                }
                turn = RPiece(root.transform, "Turntable", "VL_MirrorTurntable", mWall, Vector3.zero, yaws[start], true).transform;
            }
            bool own = plateKit != "VL_MirrorPlate";
            var bc = PlateMount(turn, V(0f, 3f, 0f), plateKit, own ? WKit(plateKit) : RKit(plateKit), own ? Vector3.zero : V(0f, -3f, 0f), out var shake);
            m.turntable = turn; m.plate = bc; m.plateVisual = shake; m.yaws = yaws; m.startIndex = start;
            m.fixedInPlace = cradle; m.tilt = tilt; m.damage = damage;
            m.focus = Marker(root.transform, "Focus", floor + V(0f, 1.4f, 0f));
            m.reach = 3.6f;
            PointLight(root.transform, "Fill", V(0f, 6.5f, -1.5f), new Color(0.74f, 0.8f, 0.92f), 1.3f, 9f);
            return m;
        }

        /// <summary>A panel hung out over the well from a bracket on a gallery's edge. 'post' is the bracket's foot
        /// on the gallery, 'toward' the arm's direction; the plate hangs 'reach' out, 3 m above the gallery floor.
        /// The hand-wheel on the post (gallery side) turns it.</summary>
        static RelayMirror HangingPanel(Transform g, string name, Vector3 post, float armYaw, bool longArm, float[] yaws, int start, float tilt,
            RelayMirror.Damage damage, bool worn)
        {
            float reach = longArm ? 4.6f : 2.1f;
            var root = new GameObject(name); root.transform.SetParent(g, false); root.transform.position = post;
            var m = root.AddComponent<RelayMirror>();
            var br = WPiece(root.transform, "Bracket", longArm ? "VW_BracketLong" : "VW_BracketShort", mCit, post, Yaw(armYaw), false);
            BoxCol(br, V(0.8f, 6.24f, 0.8f), V(0f, 3.12f, 0f));
            float L = reach + 0.55f;
            BoxCol(br, V(0.7f, 0.64f, L + 0.4f), V(0f, 5.68f, L * 0.5f - 0.2f));
            WPiece(root.transform, "Wheel", "VW_BracketWheel", mIron, post, Yaw(armYaw), false);
            Vector3 centre = post + Yaw(armYaw) * V(0f, 3f, reach);
            var yoke = WPiece(root.transform, "Yoke", worn ? "VW_HangYokeWorn" : "VW_HangYoke", mIron, centre, Yaw(yaws[start]), true);
            var bc = PlateMount(yoke.transform, Vector3.zero, "VL_MirrorPlate", RKit("VL_MirrorPlate"), V(0f, -3f, 0f), out var shake);
            m.turntable = yoke.transform; m.plate = bc; m.plateVisual = shake; m.yaws = yaws; m.startIndex = start;
            m.tilt = tilt; m.damage = damage;
            m.focus = Marker(root.transform, "Focus", post + Yaw(armYaw) * V(0f, 1.3f, -0.55f));
            m.reach = 3.2f;
            PointLight(root.transform, "Fill", post + Yaw(armYaw) * V(0f, 4.2f, -1.2f), new Color(0.74f, 0.8f, 0.92f), 1.2f, 9f);
            return m;
        }

        // ------------------------------------------------------------------ the well
        static LightWell BuildWell(LightRelay relay)
        {
            WellMaterials();
            var g = Group("LanternWell");

            // ---- Shell: floor, walls, vault. The south wall faces the chamber's north wall (z 858..862).
            BX(g, "Well_Floor", V(-24f, -142f, 864f), V(24f, WG, 926f), mFloor);
            BX(g, "Well_Vault", V(-28f, WCeil, 862f), V(28f, WCeil + 4f, 930f), mDark);

            // ---- Levels. L1 (west) and E1 (east) are solid terraces; L2 and L3 are slabs on piers and corbels.
            BX(g, "L1_Terrace", V(-24f, WG, 864f), V(-16f, WL1, 926f), mWall);
            BX(g, "E1_Terrace", V(14f, WG, 864f), V(24f, WE1, 926f), mWall);
            BX(g, "L2_Slab", V(14f, WL2 - 2f, 864f), V(24f, WL2, 905f), mCit);
            foreach (float z in new[] { 866.5f, 892f, 903f })
                B(g, $"L2_Pier_{z:000}", V(1.2f, WL2 - 2f - WE1, 1.2f), V(14.8f, WE1, z), mWall, true, 0.08f);
            BX(g, "L3_Slab", V(-24f, WL3 - 2f, 912f), V(24f, WL3, 926f), mCit);
            foreach (float x in new[] { -18f, -8f, 0f, 8f, 16f })
                B(g, $"L3_Corbel_{x:00}", V(1.4f, 6f, 3f), V(x, WL3 - 8f, 924.5f), mWall, false, 0.12f);
            // A stone span across the well that the hanging bridge's rods are fixed to.
            BX(g, "Well_Span", V(-24f, -100f, 882f), V(24f, -98.4f, 884f), mCit, false);

            // ---- The conduit: the relay's light comes through the seal into this lantern, which faces north.
            var con = new GameObject("Conduit"); con.transform.SetParent(g, false);
            con.transform.SetPositionAndRotation(V(0f, WG, 866.5f), Quaternion.identity);
            var conduit = con.AddComponent<RelaySource>();
            conduit.interactive = false;
            var cped = RPiece(con.transform, "Pedestal", "VL_SourcePedestal", mCit, Vector3.zero, 0f, false);
            BoxCol(cped, V(4.6f, 0.6f, 4.6f), V(0f, 0.3f, 0f)); BoxCol(cped, V(2.4f, 2.42f, 2.4f), V(0f, 1.21f, 0f));
            var clan = RPiece(con.transform, "Lantern", "VL_SourceLantern", mWall, Vector3.zero, 0f, false);
            BoxCol(clan, V(2.2f, 1.3f, 2.2f), V(0f, 3.07f, 0f));
            RPiece(con.transform, "Straps", "VL_SourceStraps", mIron, Vector3.zero, 0f, false);
            var clens = RPiece(con.transform, "Lens", "VL_SourceLens", mLens, Vector3.zero, 0f, true, false);
            var cshut = RPiece(con.transform, "Shutter", "VL_SourceShutter", mIron, V(0f, 3.66f, 1.34f), 0f, true);
            var cem = new GameObject("Emitter").transform; cem.SetParent(con.transform, false);
            cem.localPosition = V(0f, 3f, 1.32f); cem.localRotation = Quaternion.identity;
            conduit.emitter = cem; conduit.shutter = cshut.transform; conduit.shutterAxis = Vector3.right; conduit.shutterOpenAngle = -112f;
            conduit.core = clens.GetComponent<Renderer>();
            conduit.coreLight = PointLight(con.transform, "LanternLight", V(0f, 3f, 2.2f), new Color(0.92f, 0.95f, 1f), 0f, 9f);
            conduit.coreLight.transform.localPosition = V(0f, 3f, 2.2f);
            conduit.focus = Marker(con.transform, "Focus", V(0f, WG + 3f, 868f));

            // ---- 1. M1, cracked, on the ground, in the conduit's light. U1 sends its true share straight up.
            var m1 = StandingPanel(g, "M1_Cracked", V(0f, WG, 876f), M1Yaws, 1, 0f, false, RelayMirror.Damage.Cracked, "VW_CrackedPlate");
            var u1 = StandingPanel(g, "U1_Riser", V(-14.5f, WG, 876f), new[] { 90f }, 0, 45f, true, RelayMirror.Damage.Intact, "VL_MirrorPlate");

            // The weak share (M1 at 225: the crack sends it at bearing 300) wakes a lumen post under the bridge.
            Vector3 m1c = V(0f, WG + 3f, 876f);
            Vector3 dIn = Vector3.forward;
            Vector3 split = Vector3.Reflect(dIn, Quaternion.AngleAxis(15f, Vector3.up) * FaceNormal(225f, 0f)).normalized;
            float tPost = (883f - m1c.z) / split.z;
            Vector3 postAt = m1c + split * tPost;
            B(g, "Bridge_LumenPost", V(0.8f, 2.4f, 0.8f), V(postAt.x, WG, postAt.z), mCit, true, 0.06f);
            var postStone = B(g, "Bridge_LumenStone", V(1.1f, 1.1f, 1.1f), V(postAt.x, WG + 2.45f, postAt.z), mLumenStone, true, 0.08f, default, true);
            var postLumen = Lumen(postStone, RelayLumen.Kind.Surface, 0.6f, 1.2f);
            postLumen.glowLight.transform.localPosition = V(0f, 0.55f, 0f);

            // The stair from the ground (north, z 900) up to the bridge's landing (z 881..885, -127).
            BX(g, "Bridge_Landing", V(-7f, WG, 881f), V(-3f, -127f, 885f), mCit);
            Stair(g, "Bridge_Stair", -5f, 4f, 885f, -127f, 15, 0.6f, 1f, 1, mCit, true, float.NaN, true);

            // The hanging bridge: a slab on four rods from the span, between the landing and L1.
            var slab = WPiece(g, "Bridge_Slab", "VW_HangSlab", mCit, Vector3.zero, Quaternion.identity, true);
            float run = 8.4f, rise = -127f - WL1, slabLen = Mathf.Sqrt(run * run + rise * rise);
            float slope = Mathf.Atan2(-rise, run) * Mathf.Rad2Deg;
            slab.transform.SetPositionAndRotation(V(-11.5f, (WL1 - 127f) * 0.5f, 883f), Quaternion.Euler(0f, 0f, -slope));
            slab.transform.localScale = V(slabLen / 8.4f, 1f, 1f);
            BoxCol(slab, V(8.4f, 0.56f, 3f), V(0f, -0.28f, 0f));
            var slabPlat = slab.AddComponent<MovingPlatform>(); slabPlat.mode = MovingPlatform.Mode.Driven;
            var sp = new GameObject("HangingBridge"); sp.transform.SetParent(g, false); sp.transform.position = slab.transform.position;
            var bridge = sp.AddComponent<SuspendedStructure>();
            bridge.hold = LightStructure.Hold.WhileLit; bridge.lumen = postLumen; bridge.platform = slabPlat;
            float fx = 3.8f * slabLen / 8.4f;
            bridge.fixings = new[] { V(-fx, 0.1f, -1.3f), V(-fx, 0.1f, 1.3f), V(fx, 0.1f, -1.3f), V(fx, 0.1f, 1.3f) };
            bridge.anchors = new Vector3[4]; bridge.rods = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 w = slab.transform.position + slab.transform.rotation * bridge.fixings[i];
                bridge.anchors[i] = V(w.x, -100f, w.z);
                bridge.rods[i] = WPiece(sp.transform, $"Rod_{i}", "VW_Rod", mIron, (w + bridge.anchors[i]) * 0.5f, Quaternion.identity, true, false).transform;
            }
            bridge.droop = 3.6f; bridge.swing = 2.5f; bridge.swingAlong = 0f; bridge.period = 8f;

            // ---- 2. L1: S1 hangs over U1 and levels the light; M3 (unstable) hangs to the north.
            var s1 = HangingPanel(g, "S1_Hanging", V(-16.6f, WL1, 876f), 90f, false, S1Yaws, 1, -45f, RelayMirror.Damage.Intact, false);
            var m3 = HangingPanel(g, "M3_Unstable", V(-16.6f, WL1, 906f), 90f, false, M3Yaws, 0, 0f, RelayMirror.Damage.Unstable, true);
            m3.sag = -22.5f;
            // RING_A, in a distant opening of the east wall, where M3 settles the light (notch 157.5, sagged to 135).
            Vector3 m3c = V(-14.5f, WL1 + 3f, 906f);
            Vector3 toA = Vector3.Reflect(Vector3.forward, FaceNormal(M3Yaws[3] + m3.sag, 0f)).normalized;
            Vector3 ringA = m3c + toA * ((25.2f - m3c.x) / toA.x);
            var rA = WallRing(g, "Ring_A", ringA, toA, 1.12f);
            BX(g, "Well_Wall_E_Back", V(27f, -142f, 862f), V(28f, WCeil, 930f), mDark);
            HoledWall(g, "Well_Wall_E", V(24f, -142f, 862f), V(27f, WCeil, 930f), mDark, false, Hole(ringA.z, ringA.y, 3.4f, 3.4f));

            // The drawbridge: two leaves raised at the edges of L1 and E1 (z 914..920); RING_A lowers them for good.
            var leafA = WPiece(g, "Drawbridge_West", "VW_DrawLeaf", mWall, V(-16f, WL1, 917f), Yaw(90f), true);
            var leafB = WPiece(g, "Drawbridge_East", "VW_DrawLeaf", mWall, V(14f, WE1, 917f), Yaw(270f), true);
            foreach (var leaf in new[] { leafA, leafB })
            {
                BoxCol(leaf, V(6f, 0.7f, 14.9f), V(0f, -0.35f, 7.45f));
                leaf.AddComponent<MovingPlatform>().mode = MovingPlatform.Mode.Driven;
            }
            var b1Go = new GameObject("Drawbridge"); b1Go.transform.SetParent(g, false); b1Go.transform.position = V(-1f, WL1, 917f);
            var b1 = b1Go.AddComponent<MechanismStructure>();
            b1.hold = LightStructure.Hold.Once; b1.ring = rA;
            b1.parts = new[] { leafA.transform, leafB.transform };
            b1.waitOffsets = new[] { Vector3.zero, Vector3.zero };
            b1.waitEulers = new[] { V(0f, 0f, 90f), V(0f, 0f, -90f) };
            b1.partSeconds = 6f; b1.stagger = 0.8f; b1.soundPitch = 0.62f;
            var b1Key = B(g, "Drawbridge_Keystone", V(0.9f, 0.9f, 0.5f), V(-16.4f, WL1 + 0.6f, 913.2f), mLumenStone, false, 0.05f, default, true);
            b1.keystone = b1Key.GetComponent<Renderer>();

            // ---- 3. E1 -> L2: U2 on a pillar takes S1's light (notch 90) up a column; a lumen ring on the column
            // gathers twelve steps of light round it, from E1 (-124) to L2 (-112).
            BX(g, "U2_Pillar", V(9f, WG, 875f), V(11f, WE1, 877f), mWall);
            var u2 = StandingPanel(g, "U2_Riser", V(10f, WE1, 876f), new[] { 270f }, 0, 45f, true, RelayMirror.Damage.Intact, "VL_MirrorPlate");
            var vein = WPiece(g, "Steps_LumenRing", "VW_VeinRing", mLumenStone, V(10f, -116.6f, 876f), Quaternion.identity, true, false);
            var veinLumen = Lumen(vein, RelayLumen.Kind.Vein, 0.6f, 1f);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = V(10f, WE1 + 3.42f, 876f + s * 1.3f), b = V(10f, -116.6f, 876f + s * 0.9f); // the cradle faces west: its posts stand north and south
                var strut = WPiece(g, $"Steps_RingStrut_{(s < 0 ? "W" : "E")}", "VW_Rod", mIron, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a), false, false);
                strut.transform.localScale = V(1f, (b - a).magnitude, 1f);
            }
            var stepsGo = new GameObject("StepsOfLight"); stepsGo.transform.SetParent(g, false); stepsGo.transform.position = V(10f, -118f, 876f);
            var steps = stepsGo.AddComponent<MaterializeStructure>();
            steps.hold = LightStructure.Hold.WhileLit; steps.lumen = veinLumen;
            var pieces = new List<Renderer>();
            for (int i = 0; i < 12; i++)
            {
                float a = 30f * i;
                var st = WPiece(stepsGo.transform, $"Step_{i:00}", "VW_LumenStep", mLumenGrain, V(10f, WE1 + 1f + i, 876f), Yaw(90f - a), true);
                BoxCol(st, V(1.2f, 0.5f, 1.8f), V(0f, -0.25f, 2.6f));
                pieces.Add(st.GetComponent<Renderer>());
            }
            steps.pieces = pieces.ToArray();
            steps.motes = Motes(stepsGo.transform, V(10f, -118f, 876f), V(7f, 12f, 7f));

            // ---- 4. L2: S2 (misaligned) hangs over the column from a long bracket.
            var s2 = HangingPanel(g, "S2_Misaligned", V(14.6f, WL2, 876f), 270f, true, S2Yaws, 4, -45f, RelayMirror.Damage.Misaligned, false);
            Vector3 s2c = V(10f, WL2 + 3f, 876f);
            Vector3 Out2(int notch) => Vector3.Reflect(Vector3.up, FaceNormal(S2Yaws[notch], -45f, s2.misYaw, s2.misPitch)).normalized;
            // RING_B: above the entrance, in a recess in the south wall, behind a pale veil of lumen stone.
            Vector3 dB = Out2(S2RingB);
            Vector3 ringB = s2c + dB * ((862.9f - s2c.z) / dB.z);
            var rB = WallRing(g, "Ring_B", ringB, dB, 1.33f);
            Vector3 veilAt = s2c + dB * ((864.3f - s2c.z) / dB.z);
            HoledWall(g, "Well_Wall_S", V(-24f, -142f, 862f), V(24f, WCeil, 864f), mWall, true,
                new Rect(-6f, -142f, 12f, -114f + 142f), Hole(ringB.x, ringB.y, 3.2f, 3.2f));
            // The veil covers the whole recess (centred on it; the light meets it a little off centre).
            var veilGo = WPiece(g, "Ring_B_Veil", "VW_Veil", mLumenStone, V(ringB.x + 4.4f, ringB.y, 864.45f), Yaw(180f), true);
            veilGo.transform.localScale = V(1.4f, 1.4f, 1f);
            BoxCol(veilGo, V(3.3f, 3.3f, 0.36f), Vector3.zero);
            var veilLumen = Lumen(veilGo, RelayLumen.Kind.Surface, 1.6f, 0f);
            var veil = new GameObject("Veil").AddComponent<MechanismStructure>(); veil.transform.SetParent(g, false);
            veil.transform.position = veilGo.transform.position;
            veil.hold = LightStructure.Hold.Once; veil.lumen = veilLumen; veil.wakeDelay = 1.2f;
            veil.parts = new[] { veilGo.transform }; veil.waitOffsets = new[] { V(-4.4f, 0f, 0f) };
            veil.waitEulers = new[] { V(0f, 0f, 128f) }; // it rolls aside
            veil.partSeconds = 3.2f; veil.stagger = 0f; veil.soundPitch = 0.9f;

            // The lift from L2 (north end) to L3: RING_B wakes it.
            var deck = WPiece(g, "Lift_Deck", "VW_LiftDeck", mCit, V(19f, WL2, 908.5f), Quaternion.identity, true);
            deck.transform.localScale = V(1f, 1f, 6.96f / 5.6f); // spans L2's edge (z 905) to L3's (912): no gap to sink into
            BoxCol(deck, V(5.6f, 0.6f, 5.6f), V(0f, -0.3f, 0f));
            var deckPlat = deck.AddComponent<MovingPlatform>(); deckPlat.mode = MovingPlatform.Mode.Driven;
            BX(g, "Lift_Guide_W", V(15.2f, WL2 - 1.2f, 911.2f), V(15.9f, WL3 + 6.4f, 912f), mWall);
            BX(g, "Lift_Guide_E", V(22.1f, WL2 - 1.2f, 911.2f), V(22.8f, WL3 + 6.4f, 912f), mWall);
            BX(g, "Lift_Lintel", V(15.2f, WL3 + 6.4f, 911.2f), V(22.8f, WL3 + 7.4f, 912f), mCit, false);
            var liftKey = B(g, "Lift_Keystone", V(1f, 0.8f, 0.2f), V(19f, WL3 + 6.5f, 911.05f), mLumenStone, false, 0.04f, default, true);
            var liftGo = new GameObject("Lift"); liftGo.transform.SetParent(g, false); liftGo.transform.position = deck.transform.position;
            var lift = liftGo.AddComponent<LiftStructure>();
            lift.hold = LightStructure.Hold.Once; lift.ring = rB; lift.deck = deckPlat;
            lift.travel = V(0f, WL3 - WL2, 0f); lift.travelTime = 7f; lift.pause = 2.5f;
            lift.keystone = liftKey.GetComponent<Renderer>();

            // ---- 5. L3: M5, its plate half gone, on a carriage; RING_C over the door.
            Vector3 d5 = Out2(S2M5);
            Vector3 hit5 = s2c + d5 * ((WL3 + 3f - s2c.y) / d5.y);
            Vector3 right5 = Yaw(M5Yaw) * Vector3.right;
            Vector3 plateLit = hit5 + right5 * 0.45f;             // slid: the light meets the whole part (local x -0.45)
            Vector3 carriageEnd = plateLit - V(0f, 3f, 0f), carriageStart = carriageEnd - right5 * 1f;
            var car = WPiece(g, "M5_Carriage", "VW_Carriage", mWall, carriageStart, Yaw(M5Yaw), true);
            BoxCol(car, V(3.3f, 0.4f, 2f), V(0f, 0.2f, 0f));
            BoxCol(car, V(0.3f, 4.2f, 0.5f), V(-1.32f, 2.5f, 0f)); BoxCol(car, V(0.3f, 4.2f, 0.5f), V(1.32f, 2.5f, 0f));
            BoxCol(car, V(3f, 0.32f, 0.56f), V(0f, 4.76f, 0f));
            var carriage = car.AddComponent<RelayObstruction>();
            carriage.travel = right5 * 1f; carriage.duration = 2.4f;
            carriage.focus = Marker(car.transform, "Focus", carriageStart + V(0f, 1.4f, 0f) - Yaw(M5Yaw) * Vector3.forward * 1.1f);
            carriage.reach = 3.2f;
            var m5Go = new GameObject("M5_Partial"); m5Go.transform.SetParent(car.transform, false); m5Go.transform.localPosition = Vector3.zero;
            var m5 = m5Go.AddComponent<RelayMirror>();
            var m5Turn = new GameObject("Turntable").transform; m5Turn.SetParent(m5Go.transform, false); m5Turn.rotation = Yaw(M5Yaw);
            var m5bc = PlateMount(m5Turn, V(0f, 3f, 0f), "VW_PartialPlate", WKit("VW_PartialPlate"), Vector3.zero, out var m5shake);
            m5.turntable = m5Turn; m5.plate = m5bc; m5.plateVisual = m5shake; m5.yaws = new[] { M5Yaw }; m5.fixedInPlace = true;
            m5.damage = RelayMirror.Damage.Partial; m5.intactMin = -0.95f; m5.intactMax = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = carriageStart - right5 * 1.6f, b = carriageEnd + right5 * 1.6f;
                Vector3 side = Yaw(M5Yaw) * Vector3.forward * 0.6f * s;
                B(g, $"M5_Rail_{(s < 0 ? "a" : "b")}", V(0.26f, 0.034f, (b - a).magnitude), (a + b) * 0.5f + side + V(0f, -0.004f, 0f), mRecess, false, 0f, V(0f, M5Yaw + 90f, 0f), false, false);
            }
            Vector3 n5 = FaceNormal(M5Yaw, 0f);
            Vector3 d6 = Vector3.Reflect(d5, n5).normalized;
            Vector3 ringC = hit5 + d6 * ((-24.6f - hit5.x) / d6.x);
            var rC = WallRing(g, "Ring_C", ringC, d6, 1.6f);
            // The door is in the west wall at the end of L3, under RING_C; it slides north into the wall.
            float doorZ = ringC.z, doorH = 4.6f;
            wellExit = V(-41f, WL3, doorZ);
            HoledWall(g, "Well_Wall_W", V(-28f, -142f, 862f), V(-24f, WCeil, 930f), mDark, false,
                new Rect(doorZ - 2.4f, WL3, 4.8f, doorH), Hole(ringC.z, ringC.y, 3.4f, 3.4f));
            BX(g, "Well_Wall_W_RingBack", V(-29f, Mathf.Max(ringC.y - 2f, WL3 + 8f), ringC.z - 2f), V(-28f, ringC.y + 2f, ringC.z + 2f), mDark); // sits on the passage roof
            BX(g, "Well_Wall_N", V(-24f, -142f, 926f), V(24f, WCeil, 930f), mDark);
            var door = WPiece(g, "Door", "VW_DoorSlab", mWall, V(-26f, WL3, doorZ + 5f), Yaw(90f), true);
            door.transform.localScale = V(1f, (doorH + 0.1f) / 5.6f, 1f);
            BoxCol(door, V(4.6f, 5.6f, 0.8f), V(0f, 2.8f, 0f));
            var doorSt = door.AddComponent<MechanismStructure>();
            doorSt.hold = LightStructure.Hold.Once; doorSt.ring = rC; doorSt.wakeDelay = 1f;
            doorSt.parts = new[] { door.transform }; doorSt.waitOffsets = new[] { V(0f, 0f, -5f) };
            doorSt.partSeconds = 4.5f; doorSt.stagger = 0f; doorSt.soundPitch = 0.7f;
            // The way out: a passage west from the door to the void.
            BX(g, "Exit_Passage_Floor", V(-44f, WL3 - 2f, doorZ - 3f), V(-28f, WL3, doorZ + 3f), mFloor);
            BX(g, "Exit_Passage_S", V(-44f, WL3 - 2f, doorZ - 6f), V(-28f, WL3 + 8f, doorZ - 3f), mDark);
            BX(g, "Exit_Passage_N", V(-44f, WL3 - 2f, doorZ + 3f), V(-28f, WL3 + 8f, doorZ + 6f), mDark);
            BX(g, "Exit_Passage_Roof", V(-44f, WL3 + 6f, doorZ - 3f), V(-28f, WL3 + 8f, doorZ + 3f), mDark);
            BX(g, "Portal_Void", V(-48f, WL3 - 2f, doorZ - 4f), V(-44f, WL3 + 7f, doorZ + 4f), mVoid, true, 0f);

            // ---- Lamps: cold slits in the side walls at each level (no colour, no glare).
            var lampY = new[] { WG + 8f, WL1 + 8f, WL2 + 9f, WL3 + 10f };
            int li = 0;
            foreach (float y in lampY)
                foreach (float z in new[] { 874f, 900f, 920f })
                    foreach (float s in new[] { -1f, 1f })
                    {
                        if (s > 0f && Mathf.Abs(z - ringA.z) < 6f && Mathf.Abs(y - ringA.y) < 6f) continue; // the rings' openings stay dark
                        if (s < 0f && Mathf.Abs(z - ringC.z) < 7f && Mathf.Abs(y - ringC.y) < 7f) continue;
                        var slit = B(g, $"Well_Lamp_{li}", V(0.22f, 1.6f, 0.45f), V(s * 23.88f, y, z), mWhite, false, 0f, default, false, false);
                        GameObjectUtility.SetStaticEditorFlags(slit, 0);
                        slit.AddComponent<Vanth.Environment.HdrTint>().color = new Color(2.2f, 2.35f, 2.6f) * 0.45f;
                        PointLight(g, $"WellLight_{li++}", V(s * 22.6f, y + 0.8f, z), new Color(0.74f, 0.8f, 0.92f), 7f, 20f);
                    }

            // ---- The beam.
            var beamGo = new GameObject("WellBeam"); beamGo.transform.SetParent(g, false);
            var lr = beamGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 0; lr.widthMultiplier = 0.42f;
            lr.alignment = LineAlignment.View; lr.textureMode = LineTextureMode.Tile;
            lr.numCornerVertices = 0; lr.numCapVertices = 0;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.sharedMaterial = mBeam; lr.enabled = false;

            var well = g.gameObject.AddComponent<LightWell>();
            well.relay = relay; well.conduit = conduit; well.beam = lr;
            well.mirrors = new[] { m1, s1, m3, s2 };
            well.carriages = new[] { carriage };
            well.rings = new[] { rA, rB, rC };
            well.lumens = new[] { postLumen, veinLumen, veilLumen };
            well.structures = new LightStructure[] { bridge, steps, b1, veil, lift, doorSt };
            well.exitDoor = doorSt;
            well.hall = new Bounds(V(0f, -102f, 894f), V(48f, 70f, 64f)); // from the passage in, floor to vault

            Reverb("Reverb_Well", V(0f, -110f, 895f), 34f, 60f, AudioReverbPreset.Cave);
            Debug.Log($"[citadel] well: post {postAt:F2}, RING_A {ringA:F2}, RING_B {ringB:F2} veil {veilAt:F2}, M5 hit {hit5:F2} carriage {carriageStart:F2}->{carriageEnd:F2}, RING_C {ringC:F2} (door top {WL3 + doorH:F1})");
            return well;
        }

        static ParticleSystem Motes(Transform parent, Vector3 at, Vector3 box)
        {
            var go = new GameObject("Motes"); go.transform.SetParent(parent, false); go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new Color(0.88f, 0.91f, 1f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300; main.gravityModifier = -0.02f;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.sharedMaterial = mMote;
            return ps;
        }
    }
}
