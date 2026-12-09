using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Vanth.Citadel;

namespace Vanth.EditorTools
{
    /// <summary>
    /// 6. THE LIGHT RELAY: the chamber at the foot of the descent, between the landing and the way out.
    ///
    /// Top view (x east, z north; floor y = -136, the light travels 3 m above it):
    ///
    ///      z 858  ----------------[ SEAL ]----------------
    ///      z 846   P3 . . O2 . . . R3 > . . . . . . . . F2        P = turning panels, F = fixed old mirrors
    ///               .                                   .         R = lenses (light must pass the way of '>')
    ///               O1                                  .         O = monoliths in floor tracks
    ///      z 823   R2 ^            S (lantern, faces S)  .         S = the white light
    ///               .                                   .
    ///      z 800   P2 . . . < R1 . . . P1 . . . . . . . F1
    ///      z 776  ---------------[ way in ]--------------- (reset lever just inside, east)
    ///             x -24         -12     0               24
    ///
    /// Solution: open the lantern; P1 sends the light west (yaw 315), P2 north (45), P3 east (135); push O1 and
    /// O2 aside. The light then runs clockwise round the square through R1, R2 and R3 the right way, comes back
    /// via the fixed mirrors and dies on P1's stone back. Sent east instead (P1 yaw 45), the same mirrors carry it
    /// round the other way: it threads every lens backwards and none of them wakes.
    /// </summary>
    public static partial class VanthCitadelBuilder
    {
        const string RelayKitDir = KitDir + "/LightRelay";
        const string BeamShaderPath = "Assets/Art/Atmosphere/RelayBeam.shader";
        const float RFloor = -136f;
        static Material mMirror, mLens, mBeam;

        // Turning panels: position, face-normal yaws of the notches (in turning order), first notch.
        static readonly (string name, Vector2 pos, float[] yaws, int start)[] RelayPanels =
        {
            ("Panel_South", new Vector2(0f, 800f), new[] { 315f, 337.5f, 0f, 22.5f, 45f }, 2),
            ("Panel_West", new Vector2(-24f, 800f), new[] { 22.5f, 45f, 67.5f, 90f, 112.5f }, 4),
            ("Panel_North", new Vector2(-24f, 846f), new[] { 112.5f, 135f, 157.5f, 180f, 202.5f }, 3),
        };
        static readonly (string name, Vector2 pos, float yaw)[] RelayFixed =
        {
            ("OldMirror_NorthEast", new Vector2(24f, 846f), 225f),
            ("OldMirror_SouthEast", new Vector2(24f, 800f), 315f),
        };
        // Lenses: position, yaw of the direction light must travel, pitch of its voice.
        static readonly (string name, Vector2 pos, float yaw, float pitch)[] RelayLenses =
        {
            ("Lens_South", new Vector2(-12f, 800f), 270f, 1f),
            ("Lens_West", new Vector2(-24f, 823f), 0f, 1.26f),
            ("Lens_North", new Vector2(0f, 846f), 90f, 1.5f),
        };

        static Mesh RKit(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{RelayKitDir}/{name}.fbx")) if (o is Mesh m) return m;
            Debug.LogError($"[citadel] relay kit mesh missing: {name} (run ArtSource/Blender/Citadel/vanth_light_relay_kit.py)");
            return null;
        }

        static GameObject RPiece(Transform parent, string name, string kit, Material mat, Vector3 localPos, float yaw, bool moving, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = RKit(kit);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!moving) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static void RelayMaterials()
        {
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            mMirror = Own("V_Cit_Mirror", lit, m =>
            {
                m.SetColor("_BaseColor", new Color(0.74f, 0.77f, 0.82f));
                m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 0.9f);
            });
            mLens = Own("V_Cit_Lens", unlit, m => m.SetColor("_BaseColor", new Color(0.015f, 0.016f, 0.02f)));
            var beamShader = AssetDatabase.LoadAssetAtPath<Shader>(BeamShaderPath);
            if (beamShader != null)
                mBeam = Own("V_Cit_RelayBeam", beamShader, m =>
                {
                    m.SetColor("_Color", new Color(0.92f, 0.95f, 1f)); m.SetFloat("_Core", 2.6f); m.SetFloat("_CoreWidth", 70f);
                    m.SetFloat("_Halo", 0.12f); m.SetFloat("_HaloWidth", 4.5f); m.SetFloat("_Dust", 0.45f); m.SetFloat("_Drift", 0.35f);
                });
            else Debug.LogError("[citadel] RelayBeam shader missing at " + BeamShaderPath);
        }

        /// <summary>A dark inlaid line in the floor between two points (x, z): the old paths of the light.
        /// It is drawn with the unlit white-line material, held almost black until the seal opens and fills it.</summary>
        static Renderer Inlay(Transform g, string name, Vector2 a, Vector2 b, float width = 0.38f)
        {
            Vector2 d = b - a;
            float len = d.magnitude, yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            var go = B(g, name, V(width, 0.025f, len), V((a.x + b.x) * 0.5f, RFloor, (a.y + b.y) * 0.5f), mWhite, false, 0f, V(0f, yaw, 0f), true, false);
            return go.GetComponent<Renderer>();
        }

        static LightRelay BuildRelay()
        {
            RelayMaterials();
            var g = Group("LightRelay");

            // ---- The chamber: 60 x 82 m, 44 m high, entered from the landing through the old portal.
            BX(g, "Relay_Floor", V(-30f, -142f, 776f), V(30f, RFloor, 854f), mFloor);
            BX(g, "Relay_Floor_Sill", V(-6f, -142f, 854f), V(6f, RFloor, 855f), mFloor);    // in front of the seal's slot
            BX(g, "Relay_Floor_Back", V(-6f, -142f, 857f), V(6f, RFloor, 858f), mFloor);    // behind it
            BX(g, "Relay_Floor_Wings", V(-30f, -142f, 854f), V(-6f, RFloor, 858f), mFloor);
            BX(g, "Relay_Floor_Wings_E", V(6f, -142f, 854f), V(30f, RFloor, 858f), mFloor);
            BX(g, "Relay_SealSlot_Bottom", V(-6f, -162f, 855f), V(6f, -160f, 857f), mDark, false);
            BX(g, "Relay_SealSlot_S", V(-6.5f, -162f, 854.6f), V(6.5f, -142f, 855f), mDark, false);
            BX(g, "Relay_SealSlot_N", V(-6.5f, -162f, 857f), V(6.5f, -142f, 857.4f), mDark, false);
            BX(g, "Relay_Wall_W", V(-34f, -150f, 776f), V(-30f, -92f, 862f), mDark);
            BX(g, "Relay_Wall_E", V(30f, -150f, 776f), V(34f, -92f, 862f), mDark);
            BX(g, "Relay_Wall_N_W", V(-30f, -150f, 858f), V(-6f, -92f, 862f), mDark);
            BX(g, "Relay_Wall_N_E", V(6f, -150f, 858f), V(30f, -92f, 862f), mDark);
            BX(g, "Relay_Wall_N_Top", V(-6f, -114f, 858f), V(6f, -92f, 862f), mDark);
            BX(g, "Relay_Ceiling", V(-34f, -92f, 770f), V(34f, -88f, 862f), mDark);
            // Pilasters along the side walls (rhythm, and somewhere for the lamps).
            for (int i = 0; i < 6; i++)
            {
                float z = 784f + 14f * i;
                B(g, $"Relay_Pilaster_W_{i}", V(1.4f, 42f, 2.4f), V(-29.3f, RFloor, z), mWall, false, 0.12f);
                B(g, $"Relay_Pilaster_E_{i}", V(1.4f, 42f, 2.4f), V(29.3f, RFloor, z), mWall, false, 0.12f);
            }
            for (int i = 0; i < 4; i++)
                B(g, $"Relay_Beam_{i}", V(59.6f, 1.6f, 2.2f), V(0f, -96f, 790f + 20f * i), mCit, false, 0.15f);

            // ---- Behind the seal: a short passage (6 m, through the wall) into the Lantern Well (BuildWell).
            BX(g, "Exit_Floor", V(-6f, -142f, 858f), V(6f, RFloor, 864f), mFloor);

            // ---- The seal: frame in the wall, slab with rings and core (the slab sinks into the slot).
            var frame = RPiece(g, "Seal_Frame", "VL_SealFrame", mCit, V(0f, RFloor, 856f), 180f, false);
            BoxCol(frame, V(5f, 27.4f, 4f), V(8.5f, 13.7f, 0f));
            BoxCol(frame, V(5f, 27.4f, 4f), V(-8.5f, 13.7f, 0f));
            BoxCol(frame, V(22f, 5.4f, 4f), V(0f, 24.7f, 0f));
            var sealGo = new GameObject("Seal"); sealGo.transform.SetParent(g, false);
            var seal = sealGo.AddComponent<RelaySeal>();
            var slab = RPiece(sealGo.transform, "Seal_Slab", "VL_SealSlab", mWall, V(0f, RFloor, 856f), 180f, true);
            BoxCol(slab, V(11.9f, 22f, 2f), V(0f, 11f, 0f));
            var outer = RPiece(slab.transform, "Seal_RingOuter", "VL_SealRingOuter", mCit, V(0f, 11f, 1.46f), 0f, true);
            var inner = RPiece(slab.transform, "Seal_RingInner", "VL_SealRingInner", mCit, V(0f, 11f, 1.44f), 0f, true);
            var core = RPiece(slab.transform, "Seal_Core", "VL_SealCore", mWall, V(0f, 11f, 1.5f), 0f, true);
            var coreGlow = RPiece(core.transform, "Seal_CoreGlow", "VL_SealCoreGlow", mLens, Vector3.zero, 0f, true, false);
            seal.slab = slab.transform; seal.ringOuter = outer.transform; seal.ringInner = inner.transform; seal.core = core.transform;
            seal.coreGlow = coreGlow.GetComponent<Renderer>();
            seal.coreDepth = -0.7f;            // into the slab (the slab faces the chamber, local +Z toward it)
            seal.sinkDepth = 22.05f;           // its top ends a hand below the floor, never flush with it
            seal.sinkDuration = 9f;

            // ---- The old paths of the light, inlaid in the floor (they fill with light when the seal answers).
            var inl = Group("Inlays", g);
            var ch = new List<Renderer>
            {
                Inlay(inl, "Path_S_to_P1", new Vector2(0f, 821f), new Vector2(0f, 801.6f)),
                Inlay(inl, "Path_P1_West", new Vector2(-1.6f, 800f), new Vector2(-22.4f, 800f)),
                Inlay(inl, "Path_West_Up", new Vector2(-24f, 801.6f), new Vector2(-24f, 844.4f)),
                Inlay(inl, "Path_North_East", new Vector2(-22.4f, 846f), new Vector2(22.4f, 846f)),
                Inlay(inl, "Path_East_Down", new Vector2(24f, 844.4f), new Vector2(24f, 801.6f)),
                Inlay(inl, "Path_South_Back", new Vector2(22.4f, 800f), new Vector2(1.6f, 800f)),
                Inlay(inl, "Path_To_Seal", new Vector2(0f, 847.4f), new Vector2(0f, 853.8f), 0.5f),
            };
            seal.channels = ch.ToArray();

            // ---- The white light.
            var src = new GameObject("WhiteLight"); src.transform.SetParent(g, false);
            src.transform.localPosition = V(0f, RFloor, 823f); src.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var source = src.AddComponent<RelaySource>();
            var ped = RPiece(src.transform, "Pedestal", "VL_SourcePedestal", mCit, Vector3.zero, 0f, false);
            BoxCol(ped, V(4.6f, 0.6f, 4.6f), V(0f, 0.3f, 0f));
            BoxCol(ped, V(2.4f, 2.42f, 2.4f), V(0f, 1.21f, 0f));
            var lantern = RPiece(src.transform, "Lantern", "VL_SourceLantern", mWall, Vector3.zero, 0f, false);
            BoxCol(lantern, V(2.2f, 1.3f, 2.2f), V(0f, 3.07f, 0f));
            RPiece(src.transform, "Straps", "VL_SourceStraps", mIron, Vector3.zero, 0f, false);
            var lens = RPiece(src.transform, "Lens", "VL_SourceLens", mLens, Vector3.zero, 0f, true, false);
            var shutter = RPiece(src.transform, "Shutter", "VL_SourceShutter", mIron, V(0f, 3.66f, 1.34f), 0f, true);
            var emitter = new GameObject("Emitter").transform; emitter.SetParent(src.transform, false);
            emitter.localPosition = V(0f, 3f, 1.32f); emitter.localRotation = Quaternion.identity;
            source.emitter = emitter; source.shutter = shutter.transform; source.shutterAxis = Vector3.right; source.shutterOpenAngle = -112f;
            source.core = lens.GetComponent<Renderer>();
            source.coreLight = PointLight(src.transform, "LanternLight", V(0f, 3f, 2.2f), new Color(0.92f, 0.95f, 1f), 0f, 9f);
            source.coreLight.transform.localPosition = V(0f, 3f, 2.2f);
            source.focus = Marker(src.transform, "Focus", src.transform.TransformPoint(V(0f, 3f, 1.45f)));
            source.reach = 3.8f;
            // A circle cut into the floor round the pedestal.
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f, r = 4.1f;
                B(inl, $"Circle_{i:00}", V(0.14f, 0.031f, 1.1f), V(Mathf.Sin(a * Mathf.Deg2Rad) * r, RFloor - 0.006f, 823f + Mathf.Cos(a * Mathf.Deg2Rad) * r), mRecess, false, 0f, V(0f, a + 90f, 0f), false, false);
            }

            // ---- The turning panels.
            var mirrors = new List<RelayMirror>();
            foreach (var p in RelayPanels)
            {
                var m = Panel(g, p.name, p.pos, p.yaws, p.start, false);
                mirrors.Add(m);
            }
            foreach (var f in RelayFixed) Panel(g, f.name, f.pos, new[] { f.yaw }, 0, true);

            // ---- The lenses.
            var lenses = new List<RelayReceiver>();
            foreach (var l in RelayLenses)
            {
                var root = new GameObject(l.name); root.transform.SetParent(g, false);
                root.transform.localPosition = V(l.pos.x, RFloor, l.pos.y); root.transform.localRotation = Quaternion.Euler(0f, l.yaw, 0f);
                var rec = root.AddComponent<RelayReceiver>();
                var pillar = RPiece(root.transform, "Pillar", "VL_ReceiverPillar", mCit, Vector3.zero, 0f, false);
                BoxCol(pillar, V(1.5f, 2.1f, 1.5f), V(0f, 1.05f, 0f));
                pillar.layer = 2; // Ignore Raycast: the light meets the ring exactly (RelayReceiver.Meet), not this box
                RPiece(root.transform, "Ring", "VL_ReceiverRing", mWall, Vector3.zero, 0f, false);
                var glass = RPiece(root.transform, "Lens", "VL_ReceiverLens", mLens, Vector3.zero, 0f, true, false);
                var ap = new GameObject("Aperture").transform; ap.SetParent(root.transform, false);
                ap.localPosition = V(0f, 3f, 0f); ap.localRotation = Quaternion.identity;
                rec.aperture = ap;
                rec.glows = new[] { glass.GetComponent<Renderer>() };
                rec.glowLight = PointLight(root.transform, "LensLight", V(l.pos.x, RFloor + 3f, l.pos.y), new Color(0.9f, 0.94f, 1f), 0f, 8f);
                rec.glowLight.transform.localPosition = V(0f, 3f, 0.9f);
                rec.pitch = l.pitch;
                PointLight(root.transform, "Fill", V(0f, 6.5f, 0f), new Color(0.74f, 0.8f, 0.92f), 1.2f, 8f);
                lenses.Add(rec);
            }

            // ---- The monoliths in their tracks.
            var obs = new List<RelayObstruction>
            {
                Monolith(g, "Monolith_West", new Vector2(-24f, 836f), 0f, V(-4.4f, 0f, 0f)),
                Monolith(g, "Monolith_North", new Vector2(-12f, 846f), 90f, V(0f, 0f, 6f)),
            };

            // ---- The reset lever, just inside the way in.
            var leverBase = Piece(g, "Reset_LeverBase", "VC_LeverBase", mIron, V(9f, RFloor, 778.6f), Vector3.zero, Vector3.one);
            BoxCol(leverBase, V(1.1f, 1.06f, 0.9f), V(0f, 0.53f, 0f));
            var arm = Piece(g, "Reset_LeverArm", "VC_LeverArm", mIron, V(9f, RFloor + 1.06f, 778.6f), Vector3.zero, Vector3.one, true);
            var reset = leverBase.AddComponent<RelayReset>();
            reset.arm = arm.transform; reset.armAxis = Vector3.right;
            reset.focus = Marker(leverBase.transform, "Focus", V(9f, RFloor + 1.8f, 778.6f));
            B(g, "Reset_Plinth", V(2.2f, 0.12f, 1.8f), V(9f, RFloor, 778.6f), mCit, false, 0.04f);

            // ---- Light in the chamber: slit lamps in the pilasters, cold and low; brighter once the seal has gone
            // down. (PC renderer is Forward+: no per-object light limit, so nothing pops as you move.)
            var lamps = new List<Light>(); var baseI = new List<float>(); var targetI = new List<float>();
            for (int i = 0; i < 6; i++)
            {
                float z = 784f + 14f * i;
                foreach (float s in new[] { -1f, 1f })
                {
                    var slit = B(g, $"Relay_Lamp_{(s < 0 ? "W" : "E")}_{i}", V(0.22f, 1.8f, 0.5f), V(s * 28.52f, RFloor + 9.1f, z), mWhite, false, 0f, default, false, false);
                    GameObjectUtility.SetStaticEditorFlags(slit, 0);
                    slit.AddComponent<Vanth.Environment.HdrTint>().color = new Color(2.2f, 2.35f, 2.6f) * 0.55f;
                    var l = PointLight(g, $"ChamberLight_{lamps.Count}", V(s * 27.4f, RFloor + 10f, z), new Color(0.76f, 0.82f, 0.94f), 13f, 28f);
                    lamps.Add(l); baseI.Add(13f); targetI.Add(24f);
                }
            }
            {
                var l = PointLight(g, $"ChamberLight_{lamps.Count}", V(0f, -124f, 850f), new Color(0.86f, 0.9f, 1f), 2f, 24f);
                lamps.Add(l); baseI.Add(2f); targetI.Add(18f);
            }
            seal.chamberLights = lamps.ToArray(); seal.chamberLightBase = baseI.ToArray(); seal.chamberLightTargets = targetI.ToArray();

            // ---- The beam itself.
            var beamGo = new GameObject("Beam"); beamGo.transform.SetParent(g, false);
            var lr = beamGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 0; lr.widthMultiplier = 0.42f;
            lr.alignment = LineAlignment.View; lr.textureMode = LineTextureMode.Tile;
            lr.numCornerVertices = 0; lr.numCapVertices = 0;
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.sharedMaterial = mBeam; lr.enabled = false;

            var relay = g.gameObject.AddComponent<LightRelay>();
            relay.source = source; relay.mirrors = mirrors.ToArray(); relay.receivers = lenses.ToArray();
            relay.obstructions = obs.ToArray(); relay.seal = seal; relay.resetLever = reset; relay.beam = lr;
            relay.chamber = new Bounds(V(0f, -120f, 815f), V(62f, 40f, 82f));

            Reverb("Reverb_Relay", V(0f, -120f, 816f), 36f, 64f, AudioReverbPreset.Cave);
            return relay;
        }

        static RelayMirror Panel(Transform g, string name, Vector2 pos, float[] yaws, int start, bool fixedInPlace)
        {
            var root = new GameObject(name); root.transform.SetParent(g, false);
            root.transform.localPosition = V(pos.x, RFloor, pos.y);
            var m = root.AddComponent<RelayMirror>();
            if (fixedInPlace)
            {
                var b = RPiece(root.transform, "Base", "VL_FixedMirrorBase", mCit, Vector3.zero, 15f, false);
                BoxCol(b, V(3f, 0.68f, 3f), V(0f, 0.34f, 0f));
            }
            else
            {
                var plinth = RPiece(root.transform, "Plinth", "VL_MirrorPlinth", mCit, Vector3.zero, 0f, false);
                BoxCol(plinth, V(2.9f, 0.6f, 2.9f), V(0f, 0.3f, 0f));
                // The notches it may turn to are inlaid in white on the rim: the range of the panel.
                foreach (float y in yaws)
                {
                    float r = 1.33f;
                    var tick = B(root.transform, $"Range_{y:000.0}", V(0.07f, 0.04f, 0.22f), V(Mathf.Sin(y * Mathf.Deg2Rad) * r, 0.585f, Mathf.Cos(y * Mathf.Deg2Rad) * r), mWhite, false, 0f, V(0f, y, 0f), true, false);
                    tick.AddComponent<Vanth.Environment.HdrTint>().color = new Color(2.2f, 2.35f, 2.6f) * 0.35f;
                }
            }
            var turn = RPiece(root.transform, "Turntable", "VL_MirrorTurntable", mWall, Vector3.zero, yaws[start], true);
            // The plate's collider sits on a mount at the plate's centre (a tilted or twisted plate turns about its
            // own middle); the mesh hangs under a shake pivot there (an unstable plate trembles, its collider not).
            var bc = PlateMount(turn.transform, V(0f, 3f, 0f), "VL_MirrorPlate", RKit("VL_MirrorPlate"), V(0f, -3f, 0f), out var shake);
            m.turntable = turn.transform; m.plate = bc; m.plateVisual = shake; m.yaws = yaws; m.startIndex = start; m.fixedInPlace = fixedInPlace;
            m.focus = Marker(root.transform, "Focus", V(pos.x, RFloor + 1.4f, pos.y));
            // A little cold light over each panel, so the pieces read in the dark (all alike: it shows nothing).
            PointLight(root.transform, "Fill", V(0f, 6.5f, -1.5f), new Color(0.74f, 0.8f, 0.92f), 1.4f, 9f);
            m.reach = 3.6f;
            return m;
        }


        /// <summary>A polished plate: its collider on a mount (the pivot it tilts about) and its mesh under a shake pivot.</summary>
        static BoxCollider PlateMount(Transform parent, Vector3 localCentre, string name, Mesh mesh, Vector3 meshOffset, out Transform shake)
        {
            var mount = new GameObject("Plate"); mount.transform.SetParent(parent, false); mount.transform.localPosition = localCentre;
            var bc = mount.AddComponent<BoxCollider>(); bc.size = V(1.9f, 2.6f, 0.08f); bc.center = Vector3.zero;
            shake = new GameObject("PlateShake").transform; shake.SetParent(mount.transform, false);
            var go = new GameObject(name); go.transform.SetParent(shake, false); go.transform.localPosition = meshOffset;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mMirror;
            return bc;
        }
        static RelayObstruction Monolith(Transform g, string name, Vector2 pos, float yaw, Vector3 travel)
        {
            var go = RPiece(g, name, "VL_Monolith", mWall, V(pos.x, RFloor, pos.y), yaw, true);
            BoxCol(go, V(2.9f, 6.45f, 1.7f), V(0f, 3.225f, 0f));
            var o = go.AddComponent<RelayObstruction>();
            o.travel = travel; o.duration = 3.6f;
            o.focus = Marker(go.transform, "Focus", V(pos.x, RFloor + 1.6f, pos.y));
            o.reach = 3.2f;
            // The track: two dark grooves along the way it can go.
            Vector2 a = pos - new Vector2(travel.x, travel.z).normalized * 1.6f, b = pos + new Vector2(travel.x, travel.z) + new Vector2(travel.x, travel.z).normalized * 1.6f;
            Vector2 side = new Vector2(-(b - a).normalized.y, (b - a).normalized.x) * 0.9f;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 p0 = a + side * s, p1 = b + side * s, d = p1 - p0;
                B(g, $"{name}_Track_{(s < 0 ? "a" : "b")}", V(0.26f, 0.034f, d.magnitude), V((p0.x + p1.x) * 0.5f, RFloor - 0.004f, (p0.y + p1.y) * 0.5f), mRecess, false, 0f, V(0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0f), false, false);
            }
            return o;
        }
    }
}
