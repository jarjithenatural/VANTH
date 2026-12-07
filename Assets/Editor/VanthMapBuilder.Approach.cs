using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Vanth.Relay;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// THE APPROACH: the journey from the Sanctum to the citadel's sealed gate.
    /// Built after everything else, so the existing map (and the random placement of its scenery) is untouched.
    ///
    ///   Sanctum ─ 9 The Narrows (narrow bridge, slide yokes) ─ 10 THE COURT (vessel 5)
    ///     ├─ A  Low Gallery: slide ramp, slide tunnel, momentum gap, stones, the Ward passage, a lift
    ///     ├─ B  High Blades: wall-jump chimney, the high line, the Cleft (wall-kick gap), rising beams
    ///     └─ C  The Overlook: a dead end with an unlit basin, facing the citadel
    ///   14 THE HINGE (vessel 6) ─ 15 The Drift: unstable stones, a ferry between the Ward and the citadel's podium
    ///   16 The Cairn
    ///     ├─ 17 The Spur: a dead end, a bridge broken off toward the gate
    ///     ├─ 18 The Low Way: stones and a slide bridge
    ///     └─ 19 The Stack: a tower climb (spiral steps, a chimney), then a high walkway down
    ///   20 The Junction (both meet) ─ 21 The Last Bridge ─ 22 THE LAST LANDING (vessel 7)
    ///   23 The broken causeway: unstable stones, a lift, stones across its gaps ─ THE SEALED GATE (vessel 8)
    ///
    /// Every challenge is sized from the movement numbers: running jump ~9.7 m, slide jump ~15 m,
    /// step-up 1.2 m (2 m with a crouch-jump), wall kick +1.6 m per kick in a 3.6 m chimney.
    /// </summary>
    public static partial class VanthMapBuilder
    {
        static Transform tApproach;
        static ApproachCourse course;
        static readonly List<ApproachCourse.Route> courseRoutes = new List<ApproachCourse.Route>();
        static float CitadelYaw => citadelRoot.eulerAngles.y;
        static Vector3 CL(float x, float y, float z) => citadelRoot.TransformPoint(new Vector3(x, y, z));

        static void BuildApproach()
        {
            tApproach = Group("Approach", tRoute.parent);
            courseRoutes.Clear();
            var courseGo = new GameObject("ApproachCourse");
            courseGo.transform.SetParent(tApproach, false);
            course = courseGo.AddComponent<ApproachCourse>();

            // ================================================================ 9 THE NARROWS
            var n = Group("9_Narrows", tApproach);
            Floor(n, "Narrows_Bridge", new Vector3(-28.5f, SanctumY, 1226), 47, 3, 1.6f, mFloor, 0.1f);
            Block(n, "Narrows_Keel", new Vector3(44, 2.5f, 1.2f), new Vector3(-28.5f, SanctumY - 4.1f, 1226), mDark, -1f, false);
            foreach (float x in new[] { -17f, -33f })
            {
                // A yoke: you can only pass it low. 1.2 m under the lintel.
                Block(n, $"Yoke_{-x}_PostN", new Vector3(1.4f, 10, 1.4f), new Vector3(x, SanctumY - 7, 1228.4f), mWall);
                Block(n, $"Yoke_{-x}_PostS", new Vector3(1.4f, 10, 1.4f), new Vector3(x, SanctumY - 7, 1223.6f), mWall);
                Block(n, $"Yoke_{-x}_Lintel", new Vector3(1.6f, 3.4f, 6.4f), new Vector3(x, SanctumY + SlideClearance, 1226), mWall);
                GlowStrip(n, $"Yoke_{-x}_Glow", new Vector3(1.0f, 0.04f, 3.2f), new Vector3(x, SanctumY + SlideClearance - 0.06f, 1226));
            }

            // ================================================================ 10 THE COURT
            var c = Group("10_Court", tApproach);
            float cy = SanctumY;
            Floor(c, "Court", new Vector3(-74, cy, 1226), 44, 48, 6, mFloor, 0.3f);
            Block(c, "Court_Under_1", new Vector3(34, 14, 38), new Vector3(-74, cy - 20, 1226), mDark);
            Block(c, "Court_Under_2", new Vector3(20, 26, 22), new Vector3(-74, cy - 46, 1226), mWarm);
            Block(c, "Court_Spire", new Vector3(5, 60, 5), new Vector3(-74, cy - 106, 1226), mDark);
            Block(c, "Court_Pillar_NW", new Vector3(3, 34, 3), new Vector3(-93, cy, 1247), mWall);
            Block(c, "Court_Pillar_NE", new Vector3(3, 34, 3), new Vector3(-55, cy, 1247), mWall);
            Block(c, "Court_Pillar_SE", new Vector3(3, 34, 3), new Vector3(-55, cy, 1205), mWall);
            Block(c, "Court_Stele", new Vector3(4, 12, 1.2f), new Vector3(-80, cy, 1244), mDark);
            Vessel(c, 5, "THE COURT", new Vector3(-58, cy, 1240));
            AddCheckpoint(5, new Vector3(-62, cy, 1226), 270f, new Vector3(44, 16, 48), "CP5_Court");

            // ================================================================ A  THE LOW GALLERY (Court -> Hinge, low)
            var a = Group("11_LowGallery", tApproach);
            SlopedSlab(a, "A_Ramp", new Vector3(-62, cy, 1202), 180f, 20f, 6f, 1.5f, Mathf.Atan2(4f, 20f) * Mathf.Rad2Deg, mFloor);
            const float gy = 122f;
            Floor(a, "A_Gallery", new Vector3(-62, gy, 1153), 7, 58, 2, mFloor, 0.1f);
            Block(a, "A_Gallery_Roof", new Vector3(9.6f, 1.6f, 58), new Vector3(-62, gy + 5, 1153), mDark);
            foreach (float sx in new[] { -1f, 1f })
            {
                Block(a, $"A_Gallery_Wall_{(sx < 0 ? "W" : "E")}", new Vector3(1.2f, 5, 58), new Vector3(-62 + sx * 4.1f, gy, 1153), mWall);
                for (float zz = 1128; zz <= 1178; zz += 5f)
                    Block(a, $"A_Gallery_Slot_{(sx < 0 ? "W" : "E")}_{zz}", new Vector3(0.3f, 2.6f, 1.1f), new Vector3(-62 + sx * 4.75f, gy + 1.2f, zz), mRecess, 0.03f, false);
            }
            foreach (float zz in new[] { 1170f, 1152f, 1134f })
            {
                Block(a, $"A_LowBeam_{zz}", new Vector3(7, 5 - SlideClearance - 0f, 1.2f), new Vector3(-62, gy + SlideClearance, zz), mDark);
                GlowStrip(a, $"A_LowBeam_{zz}_Glow", new Vector3(5.5f, 0.04f, 0.5f), new Vector3(-62, gy + SlideClearance - 0.06f, zz));
            }
            // The momentum gap: 14 m, 2 m down. A running jump falls just short; a slide carries you over.
            Floor(a, "A_Landing", new Vector3(-62, 120, 1103), 10, 14, 3, mFloor, 0.15f);
            Block(a, "A_Landing_Under", new Vector3(6, 12, 8), new Vector3(-62, 105, 1103), mDark);
            Stone(a, "A_Stone_1", new Vector3(-70, 120.4f, 1086), 4.5f, 2f, false, mWarm);
            Stone(a, "A_Stone_2", new Vector3(-79, 120.8f, 1077.5f), 4.5f, 2f, false, mWarm);
            Stone(a, "A_Stone_3", new Vector3(-88, 121f, 1070.5f), 4.5f, 2f, false, mWarm);
            // The Ward passage: a narrow bridge between the old slab tower and a new wall of a building.
            Floor(a, "A_Passage_1", new Vector3(-107, 121, 1068), 26, 1.6f, 1, mFloor, 0.05f);
            Floor(a, "A_Passage_2", new Vector3(-135.5f, 121, 1068), 23, 1.6f, 1, mFloor, 0.05f);
            Block(a, "A_Passage_Keel_1", new Vector3(24, 2, 0.8f), new Vector3(-107, 118, 1068), mDark, -1f, false);
            Block(a, "A_Passage_Keel_2", new Vector3(21, 2, 0.8f), new Vector3(-135.5f, 118, 1068), mDark, -1f, false);
            Block(a, "TheWard", new Vector3(46, 150, 12), new Vector3(-120, 70, 1052), mDark);
            for (int i = 0; i < 6; i++)
                Block(a, $"TheWard_Slot_{i}", new Vector3(1.4f, 70, 0.4f), new Vector3(-138 + i * 7.2f, 135, 1058.2f), mRecess, 0.03f, false);
            Block(a, "TheWard_Crown", new Vector3(30, 8, 16), new Vector3(-114, 220, 1052), mWall);
            // The lift: up 19 m to the Hinge level.
            var liftA = Lift(a, "A_Lift", new Vector3(-150, 121, 1068), 6, 6, new Vector3(0, 19, 0), 6f, 2f, 0f);
            Span(a, "A_Rise_1", new Vector3(-150, 140, 1071.5f), new Vector3(-151, 140, 1091), 2.4f, 1.2f, mFloor);
            Span(a, "A_Rise_2", new Vector3(-151.4f, 140, 1094), new Vector3(-157.5f, 140, 1124), 2.4f, 1.2f, mFloor);

            // ================================================================ B  THE HIGH BLADES (Court -> Hinge, high)
            var b = Group("12_HighBlades", tApproach);
            // The chimney: two pale blades 3.6 m apart. Kick from one to the other to climb 6 m.
            Block(b, "B_Blade_S", new Vector3(8, 24, 1.5f), new Vector3(-100, 118, 1219.45f), mWarm);
            Block(b, "B_Blade_N", new Vector3(8, 24, 1.5f), new Vector3(-100, 118, 1224.55f), mWarm);
            Floor(b, "B_Chimney_Floor", new Vector3(-100, cy, 1222), 8, 3.6f, 3, mFloor, 0.05f);
            Block(b, "B_Chimney_Back", new Vector3(8, 32, 16), new Vector3(-108, 100, 1222), mDark);
            Floor(b, "B_HighLine", new Vector3(-131.5f, 132, 1222), 39, 1.4f, 1.2f, mFloor, 0.05f);
            Block(b, "B_HighLine_Keel", new Vector3(37, 1.6f, 0.6f), new Vector3(-131.5f, 129.2f, 1222), mDark, -1f, false);
            Floor(b, "B_Pylon", new Vector3(-156, 132, 1222), 10, 10, 4, mFloor, 0.15f);
            Block(b, "B_Pylon_Column", new Vector3(4, 58, 4), new Vector3(-156, 70, 1222), mDark);
            // The Cleft: a 20 m gap between two walls. Jump toward one wall and kick off it to make the far side.
            Block(b, "B_Cleft_W", new Vector3(2, 32, 20), new Vector3(-160, 118, 1207), mWarm);
            Block(b, "B_Cleft_E", new Vector3(2, 32, 20), new Vector3(-152, 118, 1207), mWarm);
            Floor(b, "B_CleftFoot", new Vector3(-156, 131, 1190), 14, 14, 4, mFloor, 0.15f);
            Block(b, "B_CleftFoot_Under", new Vector3(9, 10, 9), new Vector3(-156, 117, 1190), mDark);
            Span(b, "B_Beam_1", new Vector3(-157, 131, 1183), new Vector3(-163, 135.5f, 1167), 1.6f, 1f, mFloor);
            Floor(b, "B_Pillar", new Vector3(-164.5f, 135.5f, 1162), 4, 4, 3, mFloor, 0.1f);
            Block(b, "B_Pillar_Column", new Vector3(2.2f, 40, 2.2f), new Vector3(-164.5f, 92.5f, 1162), mDark);
            Span(b, "B_Beam_2", new Vector3(-165, 135.5f, 1160), new Vector3(-170, 140, 1153.2f), 1.6f, 1f, mFloor);

            // ================================================================ C  THE OVERLOOK (dead end)
            var o = Group("13_Overlook", tApproach);
            Span(o, "C_Span_1", new Vector3(-90, cy, 1250), new Vector3(-101, cy + 0.4f, 1265), 1.8f, 1.2f, mFloor);
            Span(o, "C_Span_2", new Vector3(-102.8f, cy + 0.5f, 1267.4f), new Vector3(-125, cy + 1, 1283), 1.8f, 1.2f, mFloor);
            Floor(o, "C_Overlook", new Vector3(-133, cy + 1, 1287), 16, 12, 4, mFloor, 0.15f);
            Block(o, "C_Overlook_Under", new Vector3(10, 12, 7), new Vector3(-133, cy - 15, 1287), mDark);
            // Someone's light went out here: an unlit basin, and a stele no one reads.
            var basin = Group("C_UnlitBasin", o);
            basin.position = new Vector3(-136, cy + 1, 1289);
            Block(basin, "Base", new Vector3(3.2f, 0.6f, 3.2f), Vector3.zero, mDark, 0.08f);
            Block(basin, "Stem", new Vector3(1.5f, 1.2f, 1.5f), new Vector3(0, 0.6f, 0), mDark, 0.06f);
            Block(basin, "Basin", new Vector3(2.6f, 0.35f, 2.6f), new Vector3(0, 1.8f, 0), mDark, 0.05f);
            Block(o, "C_Stele", new Vector3(2, 18, 1), new Vector3(-140, cy + 1, 1292), mDark);
            Block(o, "C_FallenSlab", new Vector3(1.2f, 0.8f, 5), new Vector3(-128, cy + 1, 1290), mWarm, -1f, true, new Vector3(0, 30, 0));

            // ================================================================ 14 THE HINGE
            var h = Group("14_Hinge", tApproach);
            const float hy = 140f;
            Floor(h, "Hinge", new Vector3(-175, hy, 1135), 36, 36, 6, mFloor, 0.3f);
            Block(h, "Hinge_Under_1", new Vector3(28, 12, 28), new Vector3(-175, hy - 18, 1135), mDark);
            Block(h, "Hinge_Under_2", new Vector3(14, 30, 14), new Vector3(-175, hy - 48, 1135), mWarm);
            Block(h, "Hinge_Leaf_1", new Vector3(2.5f, 30, 14), new Vector3(-191.5f, hy, 1130), mWall);
            Block(h, "Hinge_Leaf_2", new Vector3(2.5f, 22, 9), new Vector3(-191.5f, hy, 1146), mWall, -1f, true, new Vector3(0, 12, 0));
            Vessel(h, 6, "THE HINGE", new Vector3(-185, hy, 1147));
            AddCheckpoint(6, new Vector3(-172, hy, 1128), 180f, new Vector3(36, 16, 36), "CP6_Hinge");

            // ================================================================ 15 THE DRIFT (Hinge -> Cairn)
            var d = Group("15_Drift", tApproach);
            var drift = new[]
            {
                new Vector3(-172, 140.6f, 1111), new Vector3(-170, 141.3f, 1102), new Vector3(-168, 142f, 1093),
                new Vector3(-165, 142.7f, 1084), new Vector3(-163, 143.4f, 1075),
            };
            for (int i = 0; i < drift.Length; i++) Stone(d, $"D_Stone_{i}", drift[i], 4.4f, 1.6f, true, mWarm, i * 7f, 0.3f + 0.03f * i, 5f + i * 0.4f);
            Floor(d, "D_Dock_N", new Vector3(-162, 144, 1066), 6, 6, 2.5f, mFloor, 0.1f);
            Block(d, "D_Dock_N_Under", new Vector3(3, 14, 3), new Vector3(-162, 127.5f, 1066), mDark);
            // The ferry crosses the narrow gulf between the Ward and the citadel's podium.
            var ferry = Lift(d, "D_Ferry", new Vector3(-161, 144, 1058), 5, 5, new Vector3(2, 0, -20), 5f, 2f, 0.25f);
            Floor(d, "D_Dock_S", new Vector3(-158, 144, 1031), 6, 6, 2.5f, mFloor, 0.1f);
            Block(d, "D_Dock_S_Under", new Vector3(3, 14, 3), new Vector3(-158, 127.5f, 1031), mDark);
            var drift2 = new[] { new Vector3(-156, 145f, 1022), new Vector3(-154, 146.2f, 1013.5f), new Vector3(-152, 147.4f, 1005) };
            for (int i = 0; i < drift2.Length; i++)
                Stone(d, $"D_Stone_{drift.Length + i}", drift2[i], 4.4f, 1.6f, true, mWarm, 10f + i * 9f, 0.4f, 6f, new Vector3(i % 2 == 0 ? 0.8f : -0.8f, 0, 0));

            // ================================================================ 16 THE CAIRN
            var m = Group("16_Cairn", tApproach);
            const float my = 148.5f;
            Floor(m, "Cairn", new Vector3(-150, my, 990), 16, 16, 5, mFloor, 0.2f);
            Block(m, "Cairn_Under", new Vector3(10, 16, 10), new Vector3(-150, my - 21, 990), mDark);
            Block(m, "Cairn_Stone_1", new Vector3(2.4f, 0.8f, 2.4f), new Vector3(-145, my, 994), mWarm);
            Block(m, "Cairn_Stone_2", new Vector3(1.8f, 0.7f, 1.8f), new Vector3(-145, my + 0.8f, 994), mDark, -1f, true, new Vector3(0, 20, 0));
            Block(m, "Cairn_Stone_3", new Vector3(1.2f, 0.6f, 1.2f), new Vector3(-145, my + 1.5f, 994), mWarm, -1f, true, new Vector3(0, 47, 0));

            // ================================================================ 17 THE SPUR (dead end)
            var s = Group("17_Spur", tApproach);
            Span(s, "Spur_1", new Vector3(-158, my, 987), new Vector3(-176, my, 980), 1.6f, 1f, mFloor);
            Span(s, "Spur_2", new Vector3(-178.8f, my, 979), new Vector3(-193, my, 973.5f), 1.6f, 1f, mFloor);
            // The bridge was meant to reach the gate. It stops here, pointing at it.
            Block(s, "Spur_Stub", new Vector3(0.8f, 2.2f, 0.8f), new Vector3(-192.5f, my, 973.6f), mDark);

            // ================================================================ 18 THE LOW WAY (Cairn -> Junction)
            var lw = Group("18_LowWay", tApproach);
            Stone(lw, "LW_Stone_1", new Vector3(-163, 149.3f, 975), 3.5f, 1.5f, false, mWarm, 12f);
            Stone(lw, "LW_Stone_2", new Vector3(-170, 150.1f, 968), 3.5f, 1.5f, false, mWarm, 33f);
            Stone(lw, "LW_Stone_3", new Vector3(-177, 150.9f, 961), 3.5f, 1.5f, false, mWarm, 5f);
            var slotA = new Vector3(-181, 151.5f, 957); var slotB = new Vector3(-224, 157, 905);
            Span(lw, "LW_SlideBridge", slotA, slotB, 2.2f, 1.2f, mFloor);
            float slotYaw = Mathf.Atan2(slotB.x - slotA.x, slotB.z - slotA.z) * Mathf.Rad2Deg;
            foreach (float t in new[] { 0.38f, 0.72f })
            {
                Vector3 p = Vector3.Lerp(slotA, slotB, t);
                Block(lw, $"LW_LowSlab_{t}", new Vector3(5, 3, 2.6f), p + Vector3.up * SlideClearance, mDark, -1f, true, new Vector3(0, slotYaw, 0));
                GlowStrip(lw, $"LW_LowSlab_{t}_Glow", new Vector3(1.6f, 0.04f, 0.4f), p + Vector3.up * (SlideClearance - 0.06f));
            }

            // ================================================================ 19 THE STACK (Cairn -> Junction, high)
            var st = Group("19_Stack", tApproach);
            Span(st, "E_Bridge", new Vector3(-142.5f, my, 983), new Vector3(-126, my, 966), 1.8f, 1f, mFloor);
            Vector3 core = new Vector3(-120, my, 958);
            Floor(st, "E_Plinth", core, 16, 16, 4, mFloor, 0.15f);
            Block(st, "E_Plinth_Under", new Vector3(10, 20, 10), core + Vector3.down * 24f, mDark);
            Block(st, "E_Core", new Vector3(8, 24, 8), core, mDark);                       // top 172.5
            Block(st, "E_ChimneyBlade", new Vector3(9, 10.5f, 1.2f), new Vector3(core.x, 163, core.z - 8.2f), mWarm);
            // 17 steps spiral up the core (1.2 m up, 4.35 m apart), ending in the chimney on its south side.
            var stackSteps = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                Vector3 p = SquarePerimeter(core, 5.8f, i * 69.6f / 16f) + Vector3.up * (1.2f * (i + 1));
                stackSteps.Add(p);
                Stone(st, $"E_Step_{i:00}", p, 3f, 0.8f, false, i % 2 == 0 ? mWarm : mFloor);
            }
            Vector3 coreTop = core + Vector3.up * 24f;
            Span(st, "E_High_1", new Vector3(-124.3f, coreTop.y, 956), new Vector3(-161, 170, 929.5f), 1.6f, 1f, mFloor);
            Floor(st, "E_Perch", new Vector3(-163, 170, 927.5f), 5, 5, 2, mFloor, 0.1f);
            Span(st, "E_High_2", new Vector3(-165.5f, 170, 926), new Vector3(-190, 166, 908), 1.6f, 1f, mFloor);
            Span(st, "E_High_3", new Vector3(-194, 164, 905), new Vector3(-221, 157, 898), 1.6f, 1f, mFloor);

            // ================================================================ 20 THE JUNCTION
            var j = Group("20_Junction", tApproach);
            Floor(j, "Junction", new Vector3(-228, 157, 896), 14, 14, 4, mFloor, 0.15f);
            Block(j, "Junction_Under", new Vector3(8, 18, 8), new Vector3(-228, 135, 896), mDark);
            Block(j, "Junction_Monolith", new Vector3(1.6f, 16, 4), new Vector3(-233.5f, 157, 900), mWall);

            // ================================================================ 21 THE LAST BRIDGE
            var lb = Group("21_LastBridge", tApproach);
            Span(lb, "LB_1", new Vector3(-233.5f, 157, 890.5f), new Vector3(-256, 161, 866), 2f, 1.2f, mFloor);
            var lbA = new Vector3(-259, 161.5f, 862.5f); var lbB = CL(-13, 170, 320);
            Span(lb, "LB_2", lbA, lbB, 2f, 1.2f, mFloor);
            float lbYaw = Mathf.Atan2(lbB.x - lbA.x, lbB.z - lbA.z) * Mathf.Rad2Deg;
            foreach (float t in new[] { 0.45f, 0.78f })
            {
                Vector3 p = Vector3.Lerp(lbA, lbB, t);
                Block(lb, $"LB_LowSlab_{t}", new Vector3(4.6f, 3, 2.4f), p + Vector3.up * SlideClearance, mDark, -1f, true, new Vector3(0, lbYaw, 0));
                GlowStrip(lb, $"LB_LowSlab_{t}_Glow", new Vector3(1.6f, 0.04f, 0.4f), p + Vector3.up * (SlideClearance - 0.06f));
            }

            // ================================================================ 22 THE LAST LANDING + 23 THE CAUSEWAY (citadel frame)
            var cf = Group("22_LastLanding", tApproach);
            cf.SetPositionAndRotation(citadelRoot.position, citadelRoot.rotation);
            Floor(cf, "LastLanding", new Vector3(0, 170, 320), 26, 24, 5, mFloor, 0.25f);
            Block(cf, "LastLanding_Under_1", new Vector3(18, 12, 16), new Vector3(0, 153, 320), mDark);
            Block(cf, "LastLanding_Under_2", new Vector3(8, 30, 8), new Vector3(0, 123, 320), mWarm);
            Vessel(cf, 7, "THE LAST LANDING", CL(9, 170, 327));
            AddCheckpoint(7, CL(0, 170, 318), CitadelYaw + 180f, new Vector3(26, 16, 24), "CP7_LastLanding");

            var cw = Group("23_Causeway", cf);
            Stone(cw, "F_Stone_1", new Vector3(1.5f, 171, 302), 4, 1.5f, true, mWarm, 0f, 0.3f, 5f);
            Stone(cw, "F_Stone_2", new Vector3(-1f, 172, 293), 4, 1.5f, true, mWarm, 0f, 0.35f, 6f);
            Stone(cw, "F_Stone_3", new Vector3(1.2f, 173, 284), 4, 1.5f, true, mWarm, 0f, 0.35f, 6f);
            var liftF = Lift(cw, "F_Lift", new Vector3(0, 173, 273), 6, 6, new Vector3(0, 8, 0), 4f, 2f, 0f);
            Stone(cw, "F_GapStone_1", new Vector3(2f, 180.8f, 239), 3.5f, 1.2f, true, mWarm, 0f, 0.2f, 4f);
            Stone(cw, "F_GapStone_2", new Vector3(-1.5f, 181.7f, 233), 3.5f, 1.2f, true, mWarm, 0f, 0.2f, 4f);
            Stone(cw, "F_GapStone_3", new Vector3(0.5f, 183.75f, 188), 3.5f, 1.2f, true, mWarm, 0f, 0.2f, 4f);
            Vessel(cw, 8, "THE SEALED GATE", CL(-18, 185, 112));
            AddCheckpoint(8, CL(0, 185, 120), CitadelYaw + 180f, new Vector3(60, 14, 46), "CP8_SealedGate");

            ClearAroundApproach();
            WriteCourse(liftA, ferry, liftF, stackSteps, coreTop);
        }

        // ---------------------------------------------------------------- pieces
        /// <summary>A square stepping stone with its TOP centred at topCentre. Unstable stones sink and tilt under you.</summary>
        static GameObject Stone(Transform parent, string name, Vector3 topCentre, float size, float thick, bool unstable, Material mat,
            float yaw = 0f, float sink = 0.35f, float tilt = 5f, Vector3 drift = default)
        {
            var go = Block(parent, name, new Vector3(size, thick, size), topCentre - Vector3.up * thick, mat, 0.12f, true, new Vector3(0, yaw, 0));
            Block(go.transform, "Keel", new Vector3(size * 0.45f, thick * 2.2f, size * 0.45f), new Vector3(0, -thick * 2.2f, 0), mDark, -1f, false);
            if (unstable)
            {
                foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)0);
                var mp = go.AddComponent<MovingPlatform>();
                mp.mode = MovingPlatform.Mode.Unstable;
                mp.sinkDepth = sink;
                mp.maxTilt = tilt;
                mp.landingDip = 1.6f;
                mp.driftWhileLoaded = parent.TransformVector(drift);
                mp.driftTime = 3f;
            }
            return go;
        }

        /// <summary>A moving platform (lift or ferry) with its TOP at topAtRest; it travels by 'travel' (world) and back.</summary>
        static MovingPlatform Lift(Transform parent, string name, Vector3 topAtRest, float w, float dd, Vector3 travel, float time, float pause, float phase)
        {
            const float thick = 1.2f;
            var go = Block(parent, name, new Vector3(w, thick, dd), topAtRest - Vector3.up * thick, mWarm, 0.1f);
            Block(go.transform, "Keel", new Vector3(w * 0.5f, 2.2f, dd * 0.5f), new Vector3(0, -2.2f, 0), mDark, -1f, false);
            GlowStrip(go.transform, "Edge", new Vector3(w * 0.9f, 0.04f, 0.15f), new Vector3(0, thick, dd * 0.5f - 0.2f));
            foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)0);
            var mp = go.AddComponent<MovingPlatform>();
            mp.mode = MovingPlatform.Mode.Path;
            mp.travel = travel;
            mp.travelTime = time;
            mp.pause = pause;
            mp.phase = phase;
            return mp;
        }

        /// <summary>A straight walkable slab from a to b (tops), any slope.</summary>
        static Transform Span(Transform parent, string name, Vector3 a, Vector3 b, float w, float thick, Material mat)
        {
            Vector3 dv = b - a;
            float horiz = new Vector2(dv.x, dv.z).magnitude;
            float yaw = Mathf.Atan2(dv.x, dv.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(dv.y, horiz) * Mathf.Rad2Deg;
            return SlopedSlab(parent, name, a, yaw, horiz, w, thick, pitch, mat);
        }

        /// <summary>A point on the square of half-size h around c, s metres along it from the north-middle, going east first.</summary>
        static Vector3 SquarePerimeter(Vector3 c, float hs, float s)
        {
            float per = 8f * hs;
            s = Mathf.Repeat(s, per);
            Vector3 p;
            if (s < hs) p = new Vector3(-s, 0, hs);
            else if (s < 3 * hs) p = new Vector3(-hs, 0, hs - (s - hs));
            else if (s < 5 * hs) p = new Vector3(-hs + (s - 3 * hs), 0, -hs);
            else if (s < 7 * hs) p = new Vector3(hs, 0, -hs + (s - 5 * hs));
            else p = new Vector3(hs - (s - 7 * hs), 0, hs);
            return new Vector3(c.x - p.x, c.y, c.z + p.z); // mirrored: from the north-middle the steps go EAST first
        }

        /// <summary>
        /// Scenery that would stand in the new routes: floating fragments and distant silhouettes (no collision) are removed
        /// where they come close to new walkable geometry; near towers within reach get solid colliders.
        /// </summary>
        static void ClearAroundApproach()
        {
            var walk = new List<Bounds>();
            foreach (var col in tApproach.GetComponentsInChildren<MeshCollider>()) { var r = col.GetComponent<Renderer>(); if (r != null) walk.Add(r.bounds); }
            bool Near(Transform t, float dist)
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    var rb = r.bounds;
                    rb.Expand(dist * 2f);
                    foreach (var wb in walk) if (rb.Intersects(wb)) return true;
                }
                return false;
            }
            var doomed = new List<GameObject>();
            foreach (Transform t in tFloating) if (Near(t, 30f)) doomed.Add(t.gameObject);
            foreach (Transform t in tDistant) if (t.name != "TheCitadel" && Near(t, 30f)) doomed.Add(t.gameObject);
            foreach (var g in doomed) Object.DestroyImmediate(g);
            int solid = 0;
            foreach (Transform t in tNear)
            {
                if (!Near(t, 20f)) continue;
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.GetComponent<Collider>() != null || mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = true;
                    solid++;
                }
            }
            Debug.Log($"[VANTH] Approach: removed {doomed.Count} floating/distant scenery pieces in the new routes, made {solid} nearby tower blocks solid.");
        }

        // ---------------------------------------------------------------- the test plan
        static ApproachCourse.Step S(ApproachCourse.Kind k, Vector3 p, MovingPlatform mp = null, float progress = 0f)
            => new ApproachCourse.Step { kind = k, point = p, platform = mp, progress = progress };
        static ApproachCourse.Step Run(float x, float y, float z) => S(ApproachCourse.Kind.Run, new Vector3(x, y, z));
        static ApproachCourse.Step Run(Vector3 p) => S(ApproachCourse.Kind.Run, p);
        static ApproachCourse.Step Slide(float x, float y, float z) => S(ApproachCourse.Kind.Slide, new Vector3(x, y, z));
        static ApproachCourse.Step Slide(Vector3 p) => S(ApproachCourse.Kind.Slide, p);

        static void AddRoute(string name, int from, bool deadEnd, params ApproachCourse.Step[] steps)
            => courseRoutes.Add(new ApproachCourse.Route { name = name, fromCheckpoint = from, deadEnd = deadEnd, steps = steps });

        static void WriteCourse(MovingPlatform liftA, MovingPlatform ferry, MovingPlatform liftF, List<Vector3> stackSteps, Vector3 coreTop)
        {
            const ApproachCourse.Kind Climb = ApproachCourse.Kind.Climb, Kick = ApproachCourse.Kind.Kick, Board = ApproachCourse.Kind.Board, Ride = ApproachCourse.Kind.Ride;
            AddRoute("Narrows", 4, false,
                Run(20, 126, 1222), Run(-3, 126, 1226), Slide(-49, 126, 1226), Run(-66, 126, 1226));
            AddRoute("A: Low Gallery", 5, false,
                Run(-62, 126, 1228), Run(-62, 126, 1210), Slide(-62, 122, 1182), Slide(-62, 122, 1165), Run(-62, 122, 1157), Slide(-62, 122, 1147), Run(-62, 122, 1141), Slide(-62, 122, 1127), Slide(-62, 120, 1104),
                Run(-70, 120.4f, 1086), Run(-79, 120.8f, 1077.5f), Run(-88, 121, 1070.5f), Run(-96, 121, 1068),
                Run(-118.5f, 121, 1068), Run(-146, 121, 1068),
                S(Board, new Vector3(-150, 121, 1068), liftA, 0f), S(Ride, new Vector3(-150, 140, 1068), liftA, 1f),
                Run(-150, 140, 1073), Run(-151, 140, 1090), Run(-157, 140, 1123), Run(-172, 140, 1130));
            AddRoute("B: High Blades", 5, false,
                Run(-90, 126, 1222), Run(-99.5f, 126, 1220.7f),
                S(Climb, new Vector3(-108, 132, 1222)),
                Run(-150, 132, 1222), Run(-156, 132, 1222), Run(-158.2f, 132, 1226),
                S(Kick, new Vector3(-156, 131, 1192)),
                Run(-157, 131, 1184), Run(-163, 135.5f, 1167), Run(-164.5f, 135.5f, 1161.5f), Run(-170, 140, 1152), Run(-175, 140, 1140));
            AddRoute("C: Overlook (dead end)", 5, true,
                Run(-90, 126, 1249), Run(-101, 126.4f, 1265), Run(-124, 127, 1282.5f), Run(-134, 127, 1287),
                Run(-124, 127, 1282.5f), Run(-102.8f, 126.5f, 1267.4f), Run(-90, 126, 1250), Run(-74, 126, 1232));
            AddRoute("Drift", 6, false,
                Run(-172, 140, 1128), Run(-172, 140, 1119), Run(-172, 140.6f, 1111), Run(-170, 141.3f, 1102), Run(-168, 142, 1093), Run(-165, 142.7f, 1084), Run(-163, 143.4f, 1075),
                Run(-162, 144, 1067),
                S(Board, new Vector3(-161, 144, 1058), ferry, 0f), S(Ride, new Vector3(-159, 144, 1038), ferry, 1f),
                Run(-158, 144, 1032), Run(-156, 145, 1022), Run(-154, 146.2f, 1013.5f), Run(-152, 147.4f, 1005), Run(-150, 148.5f, 993));
            AddRoute("Spur (dead end)", 6, true,
                Run(-152, 148.5f, 989), Run(-176, 148.5f, 980), Run(-192, 148.5f, 974),
                Run(-178.8f, 148.5f, 979), Run(-158, 148.5f, 987), Run(-150, 148.5f, 990));
            AddRoute("Low Way", 6, false,
                Run(-155, 148.5f, 984), Run(-163, 149.3f, 975), Run(-170, 150.1f, 968), Run(-177, 150.9f, 961),
                Run(-181, 151.5f, 957), Slide(-222, 156.8f, 907), Run(-228, 157, 896));
            var stack = new List<ApproachCourse.Step> { Run(-143, 148.5f, 983), Run(-127, 148.5f, 966), Run(-124.6f, 148.5f, 963.8f) };
            for (int i = 0; i < stackSteps.Count; i++) stack.Add(Run(stackSteps[i]));
            stack.Add(S(Climb, coreTop + new Vector3(0, 0, -2.5f)));
            stack.AddRange(new[] { Run(-124, 172.5f, 956), Run(-161, 170, 929.5f), Run(-165.5f, 170, 926), Run(-190, 166, 908), Run(-194, 164, 905), Run(-221, 157, 898), Run(-228, 157, 896) });
            AddRoute("Stack", 6, false, stack.ToArray());
            var land = CL(0, 170, 318);
            AddRoute("Last Bridge", 6, false,
                Run(-233.5f, 157, 890.5f), Run(-256, 161, 866), Run(-259, 161.5f, 862.5f), Slide(CL(-13, 170, 320)), Run(land));
            var liftTop = CL(0, 181, 273);
            AddRoute("Causeway", 7, false,
                Run(CL(0, 170, 310)), Run(CL(1.5f, 171, 302)), Run(CL(-1f, 172, 293)), Run(CL(1.2f, 173, 284)),
                S(Board, CL(0, 173, 273), liftF, 0f), S(Ride, liftTop, liftF, 1f),
                Run(CL(0, 180, 262)), Run(CL(0, 180, 247)), Run(CL(2f, 180.8f, 239)), Run(CL(-1.5f, 181.7f, 233)), Run(CL(0, 182.5f, 224)),
                Run(CL(0, 182.5f, 196)), Run(CL(0.5f, 183.75f, 188)), Run(CL(0, 185, 178)), Run(CL(0, 185, 112)));
            course.routes = courseRoutes.ToArray();
        }
    }
}
