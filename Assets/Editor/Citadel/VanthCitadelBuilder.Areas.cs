using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Flow;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>The five areas of the Threshold, the formations, the checkpoints and the systems.</summary>
    public static partial class VanthCitadelBuilder
    {
        static readonly string[] FragKit = { "VC_FragTri", "VC_FragRing", "VC_FragSquare" };
        // The throat's floor (z ranges) and, between them, the three voids.
        static readonly Vector2[] throatFloors = { new Vector2(70f, 92f), new Vector2(97f, 112f), new Vector2(118.5f, 134f), new Vector2(141.5f, 164f) };
        static readonly List<Bounds> killZones = new List<Bounds>();
        static readonly List<CitadelLight.Zone> burnZones = new List<CitadelLight.Zone>();
        static SlidingStone stoneRef;
        static Fragment frag1Ref;
        static LightRelay relayRef;
        static Transform tCheckpoints;

        // The light of the sun travels down and back toward the way in (see Environment()).
        static Vector3 SunDir => Quaternion.Euler(78f, 180f, 0f) * Vector3.forward;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Burn(string name, Vector3 centre, Vector3 size, float life) =>
            burnZones.Add(new CitadelLight.Zone { name = name, centre = centre, size = size, life = life });

        static void Kinematic(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.None;
        }

        static Transform Marker(Transform parent, string name, Vector3 worldPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = worldPos;
            return t;
        }

        // =====================================================================
        // 1. ENTRANCE: forecourt, gate, frames, throat
        // =====================================================================
        static void BuildExterior()
        {
            var g = Group("Exterior");
            BX(g, "Forecourt", V(-30f, -24f, -70f), V(30f, 0f, 0f), mFloor);
            B(g, "Forecourt_Footing", V(40f, 300f, 50f), V(0f, -323f, -35f), mCit, false);
            BX(g, "Causeway", V(-6f, -9f, -150f), V(6f, 0f, -70f), mFloor);
            B(g, "Causeway_Footing", V(8f, 260f, 10f), V(0f, -268f, -110f), mCit, false);
            // The way back is gone: what is left of the causeway, falling away into the fog.
            B(g, "Causeway_Broken_0", V(12f, 9f, 14f), V(0.6f, -9.8f, -160f), mFloor, false, -1f, V(4f, 2f, -3f));
            B(g, "Causeway_Broken_1", V(11f, 9f, 10f), V(-1.4f, -18f, -178f), mFloor, false, -1f, V(-6f, -4f, 7f));
            B(g, "Causeway_Broken_2", V(10f, 8f, 9f), V(2.5f, -31f, -196f), mFloor, false, -1f, V(9f, 6f, -11f));
            // Low kerbs: the forecourt's edges read from far away.
            foreach (float s in new[] { -1f, 1f })
                B(g, $"Kerb_{(s < 0 ? "L" : "R")}", V(1.2f, 0.5f, 70f), V(s * 29.2f, 0f, -35f), mDark, false, 0.08f);

            // Far masses in the fog on both sides: the citadel goes on beyond what can be seen.
            var far = Group("FarMasses", g);
            var masses = new[]
            {
                (V(-330f, -300f, 120f), V(140f, 980f, 160f)), (V(-260f, -300f, 420f), V(110f, 1200f, 120f)),
                (V(320f, -300f, 160f), V(150f, 900f, 140f)), (V(280f, -300f, 480f), V(120f, 1100f, 150f)),
                (V(-520f, -300f, -40f), V(160f, 700f, 200f)), (V(540f, -300f, -20f), V(180f, 760f, 180f)),
            };
            int n = 0;
            foreach (var (pos, size) in masses) B(far, $"Mass_{n++}", size, pos, mCit, false);

            // Below the forecourt: falling is over at y -40.
            killZones.Add(new Bounds(new Vector3(0f, -80f, -60f), new Vector3(1200f, 80f, 440f)));
        }

        static void BuildEntrance()
        {
            var g = Group("Entrance");

            // ---- the facade: 280 m wide, 480 m high, one opening of 36 x 260 m
            var f = Group("Facade", g);
            BX(f, "Mass_L", V(-140f, -200f, 0f), V(-18f, 480f, 30f), mCit);
            BX(f, "Mass_R", V(18f, -200f, 0f), V(140f, 480f, 30f), mCit);
            BX(f, "Lintel", V(-18f, 260f, 0f), V(18f, 480f, 30f), mCit);
            BX(f, "Sill", V(-18f, -200f, 0f), V(18f, 0f, 30f), mFloor);
            // Vertical ribs in an even rhythm, banded twice above the lintel.
            for (float x = 26f; x <= 134f; x += 12f)
                foreach (float s in new[] { -1f, 1f })
                {
                    bool overVoid = x > 30f;
                    float y0 = overVoid ? -200f : 0f;
                    B(f, $"FacadeRib_{(s < 0 ? "L" : "R")}{x:000}", V(3.2f, 470f - y0, 1.6f), V(s * x, y0, -0.7f), mCit, false, 0.2f);
                }
            B(f, "Band_300", V(280f, 2.4f, 2.4f), V(0f, 300f, -1f), mCit, false, 0.2f);
            B(f, "Band_380", V(280f, 2.4f, 2.4f), V(0f, 380f, -1f), mCit, false, 0.2f);
            for (int i = 0; i < 7; i++)
                B(f, $"LintelSlot_{i}", V(1.1f, 150f, 0.3f), V(-14.4f + i * 4.8f, 290f, -0.05f), mRecess, false, 0f);
            // Two cold lines on the jambs: the only light on the face of the citadel.
            foreach (float s in new[] { -1f, 1f })
                WhiteLine(f, $"JambLine_{(s < 0 ? "L" : "R")}", V(0.35f, 250f, 0.35f), V(s * 17.85f, 4f, 2.5f), 0.5f);

            // ---- five frames, each smaller and deeper than the last
            var fr = Group("Frames", g);
            Vector2[] openings = { new Vector2(32f, 200f), new Vector2(28f, 150f), new Vector2(24f, 110f), new Vector2(21f, 80f), new Vector2(20f, 62f) };
            for (int i = 0; i < openings.Length; i++)
            {
                float z0 = 30f + 8f * i, z1 = z0 + 8f, hw = openings[i].x * 0.5f, h = openings[i].y;
                BX(fr, $"Frame{i}_L", V(-30f, -40f, z0), V(-hw, 270f, z1), mDark);
                BX(fr, $"Frame{i}_R", V(hw, -40f, z0), V(30f, 270f, z1), mDark);
                BX(fr, $"Frame{i}_Top", V(-hw, h, z0), V(hw, 270f, z1), mDark);
                BX(fr, $"Frame{i}_Floor", V(-hw, -40f, z0), V(hw, 0f, z1), mFloor);
            }

            // ---- the throat: ribs, ceiling slits, three voids in the floor
            var th = Group("Throat", g);
            BX(th, "Wall_L", V(-30f, -200f, 70f), V(-10f, 66f, 164f), mDark);
            BX(th, "Wall_R", V(10f, -200f, 70f), V(30f, 66f, 164f), mDark);
            BX(th, "PitFloor", V(-10f, -205f, 70f), V(10f, -200f, 164f), mVoid, false, 0f);
            float[] slits = { 79f, 90f, 104f, 115f, 124f, 138f, 151f, 160f };
            float zc = 70f;
            foreach (float s in slits)
            {
                BX(th, $"Ceiling_{zc:000}", V(-10f, 60f, zc), V(10f, 64f, s - 0.7f), mDark);
                zc = s + 0.7f;
            }
            BX(th, $"Ceiling_{zc:000}", V(-10f, 60f, zc), V(10f, 64f, 164f), mDark);
            for (int i = 0; i < throatFloors.Length; i++)
            {
                var s = throatFloors[i];
                BX(th, $"Floor_{i}", V(-10f, -30f, s.x), V(10f, 0f, s.y), mFloor);
                if (i > 0) WhiteLine(th, $"Edge_{i}_Near", V(20f, 0.05f, 0.35f), V(0f, -0.02f, s.x + 0.2f), 0.6f);
                if (i < throatFloors.Length - 1)
                {
                    WhiteLine(th, $"Edge_{i}_Far", V(20f, 0.05f, 0.35f), V(0f, -0.02f, s.y - 0.2f), 0.6f);
                    float a = s.y, b = throatFloors[i + 1].x;
                    killZones.Add(new Bounds(new Vector3(0f, -40f, (a + b) * 0.5f), new Vector3(20f, 60f, b - a)));
                }
            }
            float[] ribZ = { 74f, 84f, 99f, 108f, 120f, 127f, 132f, 143f, 148f, 152f, 156f, 160f };
            foreach (float z in ribZ)
            {
                var rib = Piece(th, $"Rib_{z:000}", "VC_Rib", mCit, V(0f, 0f, z), Vector3.zero, Vector3.one);
                BoxCol(rib, V(2.4f, 56f, 2f), V(-9.6f, 28f, 0f));
                BoxCol(rib, V(2.4f, 56f, 2f), V(9.6f, 28f, 0f));
            }
            Burn("Throat", V(0f, 25f, 121f), V(20f, 90f, 102f), 40f);

            // ---- the near wall of the hall and the balcony
            var he = Group("HallEntrance", g);
            BX(he, "NearWall_L", V(-74f, -60f, 164f), V(-10f, 130f, 170f), mWall);
            BX(he, "NearWall_R", V(10f, -60f, 164f), V(74f, 130f, 170f), mWall);
            BX(he, "NearWall_Top", V(-10f, 60f, 164f), V(10f, 130f, 170f), mWall);
            BX(he, "NearWall_Sill", V(-10f, -60f, 164f), V(10f, 0f, 170f), mFloor);
            BX(he, "Balcony", V(-12f, -3f, 170f), V(12f, 0f, 186f), mFloor);
            foreach (float s in new[] { -1f, 1f })
            {
                string side = s < 0 ? "L" : "R";
                BX(he, $"Bridge_{side}", V(s < 0 ? -57f : 12f, -1.2f, 176f), V(s < 0 ? -12f : 57f, 0f, 180f), mFloor);
                B(he, $"BalconyCorbel_{side}", V(4f, 6f, 10f), V(s * 9f, -9f, 178f), mCit, false, 0.3f);
            }
            WhiteLine(he, "BalconyEdge", V(14f, 0.05f, 0.35f), V(0f, -0.02f, 185.8f), 0.35f);
        }

        // =====================================================================
        // 2. HALL OF ARRIVAL
        // =====================================================================
        static void BuildHall()
        {
            var g = Group("Hall");
            BX(g, "Floor", V(-60f, -46f, 170f), V(60f, -40f, 466f), mFloor);

            // ---- walls (the left wall is in pieces: the niche of the first fragment, the shaft of the third)
            var w = Group("Walls", g);
            BX(w, "Wall_R", V(60f, -60f, 170f), V(74f, 120f, 466f), mWall);
            BX(w, "Wall_L_A", V(-74f, -60f, 170f), V(-60f, 120f, 266f), mWall);
            BX(w, "Wall_L_NicheBack", V(-74f, -60f, 266f), V(-66f, 120f, 274f), mWall);
            BX(w, "Wall_L_NicheBelow", V(-66f, -60f, 266f), V(-60f, -40f, 274f), mFloor);
            BX(w, "Wall_L_NicheAbove", V(-66f, -32f, 266f), V(-60f, 120f, 274f), mWall);
            BX(w, "Wall_L_C", V(-74f, -60f, 274f), V(-60f, 120f, 341f), mWall);
            BX(w, "Wall_L_ShaftOuter", V(-74f, -60f, 341f), V(-73f, 120f, 351f), mWall);
            BX(w, "Wall_L_ShaftFloor", V(-73f, -60f, 341f), V(-63f, 0f, 351f), mFloor);
            BX(w, "Wall_L_ShaftCeiling", V(-73f, 40f, 341f), V(-63f, 120f, 351f), mWall);
            BX(w, "Wall_L_D_Sliver", V(-63f, -60f, 341f), V(-60f, 120f, 341.5f), mWall);
            BX(w, "Wall_L_D_Pocket", V(-63f, -60f, 346.5f), V(-60f, 120f, 351f), mWall);
            BX(w, "Wall_L_D_Below", V(-63f, -60f, 341.5f), V(-60f, 0f, 346.5f), mFloor);
            BX(w, "Wall_L_D_Between", V(-63f, 8f, 341.5f), V(-60f, 35.2f, 346.5f), mWall);
            BX(w, "Wall_L_D_Above", V(-63f, 41.2f, 341.5f), V(-60f, 120f, 346.5f), mWall);
            BX(w, "Wall_L_E", V(-74f, -60f, 351f), V(-60f, 120f, 466f), mWall);
            BX(w, "FarWall_L", V(-74f, -60f, 466f), V(-11f, 130f, 476f), mWall);
            BX(w, "FarWall_R", V(11f, -60f, 466f), V(74f, 130f, 476f), mWall);
            BX(w, "FarWall_Top", V(-11f, 40f, 466f), V(11f, 130f, 476f), mWall);
            BX(w, "FarWall_Below", V(-11f, -60f, 466f), V(11f, -16f, 476f), mFloor);
            // Recessed bands along both walls.
            foreach (float y in new[] { -20f, 30f, 62f, 94f })
                foreach (float s in new[] { -1f, 1f })
                    B(w, $"WallBand_{(s < 0 ? "L" : "R")}_{y:000}", V(0.2f, 0.5f, 295.6f), V(s * 59.95f, y, 318f), mRecess, false, 0f);

            // ---- ceiling, 160 m up, cut by slits and one square opening (over the third fragment)
            var c = Group("Ceiling", g);
            float[] slitZ = { 195f, 225f, 255f, 285f, 315f, 375f, 405f, 443f };
            float z0 = 170f;
            foreach (float s in slitZ)
            {
                float z1 = s - 1f;
                if (z0 < 361f && z1 >= 374f)
                {
                    BX(c, $"Ceiling_{z0:000}", V(-74f, 120f, z0), V(74f, 130f, 361f), mWall);
                    BX(c, "Ceiling_Opening_L", V(-74f, 120f, 361f), V(-8f, 130f, 374f), mWall);
                    BX(c, "Ceiling_Opening_R", V(8f, 120f, 361f), V(74f, 130f, 374f), mWall);
                    // the stretch from 374 to the next slit at 375 is the slit itself (1 m short): leave it open
                }
                else BX(c, $"Ceiling_{z0:000}", V(-74f, 120f, z0), V(74f, 130f, z1), mWall);
                z0 = s + 1f;
            }
            BX(c, $"Ceiling_{z0:000}", V(-74f, 120f, z0), V(74f, 130f, 466f), mWall);
            // Deep beams under the ceiling over the pillar rows.
            foreach (float s in new[] { -1f, 1f })
                B(c, $"CeilingBeam_{(s < 0 ? "L" : "R")}", V(8f, 6f, 296f), V(s * 31.6f, 114f, 318f), mCit, false, 0.4f);
            // Light shafts: a few slits and the opening.
            foreach (float s in new[] { 225f, 405f })
                foreach (float x in new[] { -30f, 30f })
                    Shaft(c, $"Shaft_{s:000}_{x:+00;-00;0}", V(x, 119.5f, s), SunDir, 8f, 170f, 0.12f);
            Shaft(c, "Shaft_Opening", V(0f, 119.5f, 367.5f), SunDir, 4.6f, 112f, 0.9f);

            // ---- walkways at y 0 along both walls, and the balcony stair down to the floor
            var wk = Group("Walkways", g);
            foreach (float s in new[] { -1f, 1f })
            {
                string side = s < 0 ? "L" : "R";
                BX(wk, $"Walkway_{side}", V(s < 0 ? -60f : 57f, -1.5f, 170f), V(s < 0 ? -57f : 60f, 0f, 466f), mFloor);
                for (float z = 182f; z < 466f; z += 12f)
                    B(wk, $"Corbel_{side}_{z:000}", V(2.6f, 3f, 1.2f), V(s * 58.7f, -4.5f, z), mCit, false, 0.15f);
                WhiteLine(wk, $"WalkwayEdge_{side}", V(0.3f, 0.05f, 296f), V(s * 57.2f, -0.02f, 318f), 0.22f);
            }
            Stair(g, "GrandStair", 0f, 14f, 186f, 0f, 40, 1f, 2f, 1, mFloor);

            // ---- panels and pilasters at walkway level (one panel on the left is not like the others)
            var pn = Group("WallPanels", g);
            for (float z = 176f; z < 462f; z += 6f)
                foreach (float s in new[] { -1f, 1f })
                {
                    if (s < 0 && z > 336f && z < 352f) continue;
                    B(pn, $"Panel_{(s < 0 ? "L" : "R")}_{z:000}", V(0.3f, 7f, 4.4f), V(s * 59.9f, 0.6f, z), mRecess, false, 0.03f);
                }
            for (float z = 179f; z < 464f; z += 6f)
                foreach (float s in new[] { -1f, 1f })
                {
                    if (s < 0 && z > 338f && z < 350f) continue;
                    B(pn, $"Pilaster_{(s < 0 ? "L" : "R")}_{z:000}", V(0.6f, 9f, 1f), V(s * 59.75f, 0f, z), mWall, false, 0.05f);
                }

            // ---- the pillars: two rows converging toward the door
            var pl = Group("Pillars", g);
            for (int i = 0; i < 9; i++)
            {
                float z = 210f + 30f * i, x = 34f - 0.6f * i;
                foreach (float s in new[] { -1f, 1f })
                {
                    var p = Piece(pl, $"Pillar_{(s < 0 ? "L" : "R")}{i}", "VC_Pillar", mCit, V(s * x, -40f, z), Vector3.zero, Vector3.one);
                    BoxCol(p, V(12.5f, 160f, 12.5f), V(0f, 80f, 0f));
                }
            }

            // ---- sealed doors at floor level, repeated, none of them for the player
            var sd = Group("SealedDoors", g);
            foreach (var (s, z) in new[] { (1f, 225f), (1f, 255f), (1f, 375f), (1f, 405f), (1f, 435f), (-1f, 225f), (-1f, 315f), (-1f, 405f), (-1f, 435f) })
            {
                string id = $"{(s < 0 ? "L" : "R")}_{z:000}";
                B(sd, $"SealedDoor_{id}", V(0.6f, 26f, 7f), V(s * 59.8f, -40f, z), mRecess, false, 0.04f);
                B(sd, $"SealedDoorLintel_{id}", V(1.2f, 1.6f, 10f), V(s * 59.5f, -14f, z), mCit, false, 0.1f);
                foreach (float e in new[] { -1f, 1f })
                    B(sd, $"SealedDoorJamb_{id}_{(e < 0 ? "a" : "b")}", V(1.2f, 26f, 1.4f), V(s * 59.5f, -40f, z + e * 4.3f), mCit, false, 0.1f);
            }

            // Pale light where the third fragment waits (the ceiling opening), seen from the floor.
            PointLight(g, "OpeningBounce", V(0f, 16f, 344f), new Color(0.78f, 0.84f, 0.95f), 2.2f, 18f);
        }

        // =====================================================================
        // 3a. FRAGMENT I: behind a stone that moves
        // =====================================================================
        static void BuildFragmentOne()
        {
            var g = Group("Fragment_I_Stone");
            B(g, "Plinth", V(1.8f, 1.2f, 1.8f), V(-63.5f, -40f, 270f), mCit, true, 0.1f);
            frag1Ref = MakeFragment(g, 0, "Fragment_Triangle", V(-63.5f, -38.15f, 270f));
            var stone = B(g, "SlidingStone", V(6f, 10f, 12f), V(-56.6f, -40f, 270f), mCit, true, 0.25f, default, true);
            Kinematic(stone);
            stoneRef = stone.AddComponent<SlidingStone>();
            stoneRef.travel = V(0f, 0f, 13f);
            stoneRef.duration = 7f;
            stoneRef.focus = Marker(stone.transform, "Focus", V(-56.6f, -38.4f, 263.6f));
            // The stone has moved before: two worn grooves in the floor run on past it.
            foreach (float x in new[] { -58.6f, -54.6f })
                B(g, $"Groove_{x:00.0}", V(0.35f, 0.04f, 27f), V(x, -40.01f, 276.5f), mRecess, false, 0f);
        }

        static Fragment MakeFragment(Transform parent, int kind, string name, Vector3 worldPos)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = worldPos;
            var vis = Piece(root, "Visual", FragKit[kind], mFrag, Vector3.zero, Vector3.zero, Vector3.one * 1.6f, true, false);
            var glow = PointLight(root, "Glow", V(0f, 0.25f, 0f), new Color(0.93f, 0.9f, 0.86f), 2.2f, 3.2f);
            var f = root.gameObject.AddComponent<Fragment>();
            f.kind = kind; f.visual = vis.transform; f.glow = glow;
            return f;
        }

        // =====================================================================
        // 3b. FRAGMENT II: held in a cage high up; a lever on a gallery lowers it
        // =====================================================================
        static (Lever, CounterweightLift, Fragment) BuildFragmentTwo()
        {
            var g = Group("Fragment_II_Counterweight");

            // The way up to the gallery: stones along the right wall, each a little higher (the light burns here).
            for (int k = 0; k <= 10; k++)
            {
                float z = 340f - 2.6f * k, top = -38.9f + k;
                float x = (k % 2 == 0) ? 58.5f : 57.5f;
                B(g, $"ClimbStone_{k:00}", V(3f, 1.2f, 2f), V(x, top - 1.2f, z), mCit, true, 0.08f);
            }
            Burn("Gallery climb", V(57.5f, -32.25f, 326.5f), V(7f, 12.5f, 29f), 30f);
            BX(g, "Gallery", V(54f, -29.5f, 299f), V(60f, -28f, 311f), mFloor);
            for (float z = 300.5f; z < 311f; z += 4.5f)
                B(g, $"GalleryCorbel_{z:000.0}", V(4f, 2.4f, 1f), V(58f, -31.9f, z), mCit, false, 0.12f);

            // The lever.
            var leverBase = Piece(g, "LeverBase", "VC_LeverBase", mIron, V(57.5f, -28f, 305f), Vector3.zero, Vector3.one);
            BoxCol(leverBase, V(1.1f, 1.06f, 0.9f), V(0f, 0.53f, 0f));
            var arm = Piece(g, "LeverArm", "VC_LeverArm", mIron, V(57.5f, -26.94f, 305f), Vector3.zero, Vector3.one, true);
            var lever = leverBase.AddComponent<Lever>();
            lever.arm = arm.transform;
            lever.armAxis = Vector3.right;
            lever.focus = Marker(leverBase.transform, "Focus", V(57.5f, -26.2f, 305f));

            // The wheel under the ceiling, its beam and plates.
            var wheel = Piece(g, "Sheave", "VC_Sheave", mIron, V(50f, 64f, 290f), Vector3.zero, Vector3.one, true);
            B(g, "SheaveBeam", V(16f, 2f, 2f), V(52f, 67.2f, 290f), mCit, false, 0.15f);
            foreach (float s in new[] { -1f, 1f })
                B(g, $"SheavePlate_{(s < 0 ? "a" : "b")}", V(0.4f, 5.6f, 2.2f), V(50f + s * 1.1f, 61.6f, 290f), mIron, false, 0.04f);

            // The cage (fragment inside), its plinth on the floor, the counterweight, the chains.
            B(g, "CagePlinth", V(4.4f, 1f, 4.4f), V(50f, -40f, 286.8f), mCit, true, 0.1f);
            var cage = Piece(g, "Cage", "VC_Cage", mIron, V(50f, -6f, 286.8f), Vector3.zero, Vector3.one, true);
            Kinematic(cage);
            BoxCol(cage, V(4f, 0.3f, 4f), V(0f, 0.15f, 0f));           // floor plate
            BoxCol(cage, V(4f, 0.3f, 4f), V(0f, 4.35f, 0f));           // roof: nothing gets in from above
            foreach (float s in new[] { -1f, 1f })
            {
                BoxCol(cage, V(4f, 2.75f, 0.25f), V(0f, 2.975f, s * 1.875f)); // sides above the lower rail:
                BoxCol(cage, V(0.25f, 2.75f, 4f), V(s * 1.875f, 2.975f, 0f)); // the fragment is reached under them
            }
            var frag = MakeFragment(cage.transform, 1, "Fragment_Ring", V(50f, -5.05f, 286.8f));
            var weight = B(g, "Counterweight", V(3f, 6f, 3f), V(50f, -40f, 293.2f), mIron, true, 0.15f, default, true);
            Kinematic(weight);
            var cageChain = Chain(g, "CageChain", V(50f, 64f, 286.8f), 64.1f);
            var weightChain = Chain(g, "WeightChain", V(50f, 64f, 293.2f), 98f);

            var lift = g.gameObject.AddComponent<CounterweightLift>();
            lift.cage = cage.transform; lift.cageTravel = V(0f, -33f, 0f);
            lift.weight = weight.transform; lift.weightTravel = V(0f, 33f, 0f);
            lift.wheel = wheel.transform; lift.wheelAxis = Vector3.right; lift.wheelRadius = 3.2f;
            lift.cageChain = cageChain; lift.weightChain = weightChain;
            lift.duration = 13f;
            lever.lift = lift;
            return (lever, lift, frag);
        }

        /// <summary>A chain hanging from 'top': its local Y scale is its length (the pivot is at the top).</summary>
        static Transform Chain(Transform parent, string name, Vector3 top, float length)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = top;
            t.localScale = new Vector3(1f, length, 1f);
            var links = new GameObject("Links");
            links.transform.SetParent(t, false);
            links.transform.localPosition = new Vector3(0f, -1f, 0f);
            links.AddComponent<MeshFilter>().sharedMesh = BoxMesh(V(0.26f, 1f, 0.26f), 0f);
            var mr = links.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mIron;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        // =====================================================================
        // 3c. FRAGMENT III: in plain sight on a hovering slab; the way is behind a panel
        // =====================================================================
        static (HiddenPanel, Fragment) BuildFragmentThree()
        {
            var g = Group("Fragment_III_Hidden");

            // The panel that is not like the others: wider, taller, standing a little further out, breathing.
            var panelGo = B(g, "OddPanel", V(1.2f, 8f, 5f), V(-60.1f, 0f, 344f), mWall, true, 0.06f, default, true);
            Kinematic(panelGo);
            var panel = panelGo.AddComponent<HiddenPanel>();
            panel.sink = V(-0.65f, 0f, 0f);
            panel.slide = V(0f, 0f, 5.6f);
            panel.focus = Marker(panelGo.transform, "Focus", V(-59.4f, 1.6f, 344f));
            panel.seamDust = SeamDust(panelGo.transform);
            var air = new GameObject("Air");
            air.transform.SetParent(panelGo.transform, false);
            air.transform.localPosition = new Vector3(0.7f, 4f, 0f);
            var src = air.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.volume = 0.32f;
            src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 1.5f; src.maxDistance = 16f;
            src.dopplerLevel = 0f;
            panel.airLoop = src;

            // The shaft behind it: ledges round its four walls, a landing, the way out onto the beam.
            var sh = Group("Shaft", g);
            Vector2[] ring =
            {
                new Vector2(-71.8f, 342.2f), new Vector2(-68f, 342.2f), new Vector2(-64.2f, 342.2f), new Vector2(-64.2f, 346f),
                new Vector2(-64.2f, 349.8f), new Vector2(-68f, 349.8f), new Vector2(-71.8f, 349.8f), new Vector2(-71.8f, 346f),
            };
            for (int k = 0; k <= 30; k++)
            {
                var p = ring[(k + 2) % ring.Length];
                float top = 1.1f * (k + 1);
                B(sh, $"Ledge_{k:00}", V(2.2f, 0.6f, 2.2f), V(p.x, top - 0.6f, p.y), mCit, true, 0.06f);
            }
            BX(sh, "Landing", V(-69f, 34.7f, 341f), V(-63f, 35.2f, 346.5f), mCit);
            PointLight(sh, "ShaftLight_Low", V(-68f, 12f, 346f), new Color(0.7f, 0.78f, 0.92f), 3f, 14f);
            PointLight(sh, "ShaftLight_High", V(-68f, 31f, 346f), new Color(0.7f, 0.78f, 0.92f), 2.4f, 12f);
            Burn("Shaft", V(-68f, 20f, 346f), V(10f, 40f, 10f), 55f);

            // The beam across the hall, held at its end from the ceiling, and the hovering slab under the opening.
            BX(g, "Beam", V(-60f, 34f, 343.3f), V(-4f, 35.2f, 344.7f), mCit);
            foreach (float z in new[] { 342.9f, 345.1f })
                B(g, $"Hanger_{z:000.0}", V(0.25f, 84.8f, 0.25f), V(-10f, 35.2f, z), mIron, false, 0f);
            Burn("Beam", V(-32f, 39f, 344f), V(58f, 8f, 6f), 25f);
            B(g, "HoveringSlab", V(10f, 2.5f, 10f), V(0f, 9.5f, 344f), mCit, true, 0.2f);
            var frag = MakeFragment(g, 2, "Fragment_Square", V(0f, 12.85f, 344f));
            return (panel, frag);
        }

        static ParticleSystem SeamDust(Transform panel)
        {
            var go = new GameObject("SeamDust");
            go.transform.SetParent(panel, false);
            go.transform.localPosition = new Vector3(0.62f, 4f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new Color(0.86f, 0.9f, 0.96f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 7f;
            var shp = ps.shape; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(0.05f, 8f, 5.1f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.08f, 0.22f); vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.03f); vel.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.sharedMaterial = mMote;
            return ps;
        }

        // =====================================================================
        // 4. THE DAIS AND THE DOOR OF THREE RECESSES
        // =====================================================================
        static FragmentDoor BuildDoor()
        {
            var g = Group("Door");
            BX(g, "Dais", V(-36f, -40f, 420f), V(36f, -16f, 466f), mFloor);
            Stair(g, "DaisStair", 0f, 24f, 420f, -16f, 24, 1f, 2f, -1, mFloor, false, -40.4f);
            WhiteLine(g, "DaisEdge", V(72f, 0.05f, 0.35f), V(0f, -16.02f, 420.2f), 0.25f);

            // Frame of the opening.
            foreach (float s in new[] { -1f, 1f })
                B(g, $"DoorPilaster_{(s < 0 ? "L" : "R")}", V(4f, 60f, 2.5f), V(s * 13.2f, -16f, 464.85f), mCit, true, 0.2f);
            B(g, "DoorLintel", V(32f, 4f, 2.8f), V(0f, 42f, 464.75f), mCit, false, 0.2f);
            foreach (float x in new[] { -40f, -24f, 24f, 40f })
                WhiteLine(g, $"FarWallLine_{x:+00;-00}", V(0.35f, 110f, 0.12f), V(x, 2f, 465.95f), 0.3f);

            // The door: a single slab, 22 x 56 m. Three recesses in a band at the height of a hand.
            var slab = B(g, "DoorSlab", V(22f, 56f, 4f), V(0f, -16f, 468f), mCit, true, 0.12f, default, true);
            Kinematic(slab);
            var door = slab.AddComponent<FragmentDoor>();
            door.slab = slab.transform;
            B(slab.transform, "SocketBand", V(16f, 2.8f, 0.3f), V(0f, 0f, -2.1f), mRecess, false, 0.02f, default, true, false);
            float[] sx = { -4.5f, 0f, 4.5f };
            for (int k = 0; k < 3; k++)
            {
                var socket = Piece(slab.transform, $"Socket_{k}", FragKit[k], mSocket, V(sx[k], 1.4f, -2.15f), Vector3.zero, Vector3.one * 1.85f, true, false);
                var set = Piece(slab.transform, $"Set_{k}", FragKit[k], mFrag, V(sx[k], 1.4f, -2.4f), Vector3.zero, Vector3.one * 1.6f, true, false);
                set.SetActive(false);
                door.sockets[k] = set.transform;
                door.socketGlows[k] = socket.GetComponent<Renderer>();
                door.setVisuals[k] = set;
            }
            door.focus = Marker(slab.transform, "Focus", V(0f, -14.6f, 465.6f));
            door.sinkDepth = 60f; door.sinkDuration = 16f;
            return door;
        }

        // =====================================================================
        // 5. BEHIND THE DOOR: the threshold room and the stair into the dark
        // =====================================================================
        static void BuildDescent()
        {
            var g = Group("Descent");
            BX(g, "Threshold_Floor", V(-14f, -22f, 476f), V(14f, -16f, 496f), mFloor);
            BX(g, "Threshold_Wall_L", V(-34f, -150f, 476f), V(-14f, 40f, 496f), mDark);
            BX(g, "Threshold_Wall_R", V(14f, -150f, 476f), V(34f, 40f, 496f), mDark);
            BX(g, "Threshold_Ceiling", V(-34f, 40f, 476f), V(34f, 50f, 494f), mDark);
            BX(g, "Threshold_Header", V(-34f, 40f, 494f), V(34f, 84f, 496f), mDark);
            BX(g, "Stair_Wall_L", V(-31f, -150f, 496f), V(-11f, 80f, 766f), mDark);
            BX(g, "Stair_Wall_R", V(11f, -150f, 496f), V(31f, 80f, 766f), mDark);
            BX(g, "Stair_Ceiling", V(-31f, 80f, 496f), V(31f, 84f, 766f), mDark);
            Stair(g, "DescentStair", 0f, 22f, 496f, -16f, 120, 1f, 2f, 1, mDark, false);
            BX(g, "Landing", V(-11f, -142f, 736f), V(11f, -136f, 766f), mFloor);
            BX(g, "End_L", V(-31f, -150f, 766f), V(-7f, 84f, 776f), mDark);
            BX(g, "End_R", V(7f, -150f, 766f), V(31f, 84f, 776f), mDark);
            BX(g, "End_Top", V(-7f, -114f, 766f), V(7f, 84f, 776f), mDark);
            BX(g, "End_Below", V(-7f, -150f, 766f), V(7f, -136f, 776f), mDark);
            // (The way on from the landing is the Light Relay's chamber: see VanthCitadelBuilder.Relay.cs.)

            // Lines along both walls, a little above the steps, fading as they go down.
            const int segs = 12;
            float ang = Mathf.Atan2(1f, 2f) * Mathf.Rad2Deg;
            for (int j = 0; j < segs; j++)
            {
                float zA = 496f + 20f * j, yA = -16f - 10f * j;
                float b = Mathf.Pow(1f - j / (float)segs, 1.6f) * 0.9f + 0.02f;
                foreach (float s in new[] { -1f, 1f })
                {
                    // pivot at the segment's lower-middle; rotated to the slope of the stair
                    WhiteLine(g, $"StairLine_{(s < 0 ? "L" : "R")}_{j:00}", V(0.25f, 0.2f, 22.2f), V(s * 10.88f, yA - 5f + 0.9f, zA + 10f), b, V(ang, 0f, 0f));
                }
            }
            WhiteLine(g, "ThresholdLine", V(22f, 0.05f, 0.35f), V(0f, -16.02f, 476.25f), 0.4f);
            killZones.Add(new Bounds(new Vector3(0f, -200f, 620f), new Vector3(80f, 40f, 400f)));
        }

        // =====================================================================
        // FORMATIONS: suspended, slowly turning; things that do nothing
        // =====================================================================
        static void BuildFormations()
        {
            var g = Group("Formations");
            var cube = Piece(g, "Form_Cube", "VC_FormCube", mCit, V(0f, 70f, 236f), V(18f, 30f, 8f), Vector3.one, true);
            Drift(cube, new Vector3(0.25f, 1f, 0.15f), 1.1f, 1.4f, 46f, 0f);
            var ring = Piece(g, "Form_Ring", "VC_FormRing", mCit, V(0f, 86f, 285f), V(0f, 0f, 12f), Vector3.one, true);
            Drift(ring, Vector3.forward, -0.8f, 1.1f, 52f, 1.7f);
            var tetra = Piece(g, "Form_Tetra", "VC_FormTetra", mCit, V(0f, 70f, 405f), V(10f, 20f, 0f), Vector3.one * 0.7f, true);
            Drift(tetra, new Vector3(0.1f, 1f, -0.3f), 0.9f, 1.8f, 38f, 3.1f);

            B(g, "HoveringSlab_A", V(10f, 1.5f, 6f), V(-45f, 60f, 300f), mCit, false, 0.15f, V(0f, 8f, 2f));
            B(g, "HoveringSlab_B", V(14f, 1.5f, 5f), V(46f, 82f, 360f), mCit, false, 0.15f, V(0f, -5f, -3f));
            B(g, "HoveringSlab_C", V(8f, 1.2f, 8f), V(-42f, 30f, 445f), mCit, false, 0.15f, V(4f, 12f, 0f));
            B(g, "BrokenBridge", V(24f, 2f, 5f), V(40f, 48f, 230f), mCit, false, 0.2f);
            // A stair that climbs into the ceiling.
            for (int i = 0; i < 15; i++)
                B(g, $"CeilingStair_{i:00}", V(12f, 3f, 2.2f), V(47f, 60f + 4f * i, 431f + 2f * i), mCit, false, 0.12f);
            // Two great wheels high on the left, turning for no reason that can be seen.
            foreach (var (z, ph) in new[] { (380f, 0f), (410f, 2.2f) })
            {
                var w = Piece(g, $"GreatSheave_{z:000}", "VC_Sheave", mIron, V(-46f, 100f, z), Vector3.zero, Vector3.one * 4f, true);
                Drift(w, Vector3.right, z < 400f ? 2.4f : -1.7f, 0f, 30f, ph);
            }
        }

        static void Drift(GameObject go, Vector3 axis, float degPerSec, float bob, float period, float phase)
        {
            var d = go.AddComponent<CitadelDrift>();
            d.axis = axis.normalized; d.degreesPerSecond = degPerSec;
            d.bobAmplitude = bob; d.bobPeriod = period; d.phase = phase;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr) mr.shadowCastingMode = ShadowCastingMode.On;
        }

        // =====================================================================
        // CHECKPOINTS
        // =====================================================================
        static void BuildCheckpoints()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointPrefabPath);
            tCheckpoints = Group("Checkpoints");
            AddCheckpoint(prefab, 0, V(0f, 0f, -38f), 0f, V(20f, 6f, 14f), "CP0_Forecourt");
            AddCheckpoint(prefab, 1, V(0f, 0f, 180f), 0f, V(20f, 6f, 10f), "CP1_Balcony");
            AddCheckpoint(prefab, 2, V(0f, -40f, 272f), 0f, V(16f, 6f, 8f), "CP2_HallFloor");
            AddCheckpoint(prefab, 3, V(-66f, 35.2f, 343.7f), 90f, V(5.6f, 5f, 5f), "CP3_ShaftTop");
            AddCheckpoint(prefab, 4, V(0f, -16f, 486f), 0f, V(24f, 8f, 16f), "CP4_InnerThreshold");
            AddCheckpoint(prefab, 5, V(0f, -136f, 752f), 0f, V(20f, 8f, 16f), "CP5_RelayLanding");
            AddCheckpoint(prefab, 6, V(0f, -136f, 866f), 0f, V(14f, 8f, 6f), "CP6_LanternWell");
        }

        static void AddCheckpoint(GameObject prefab, int index, Vector3 pos, float yaw, Vector3 volume, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, tCheckpoints);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var cp = go.GetComponent<Checkpoint>();
            cp.index = index;
            cp.volumeSize = volume;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cp);
            checkpoints.Add(cp);
        }

        // =====================================================================
        // SYSTEMS: player, checkpoints, the light, the director, flow, audio
        // =====================================================================
        static void BuildSystems(SlidingStone stone, Lever lever, CounterweightLift lift, HiddenPanel panel, Fragment[] frags, FragmentDoor door)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var spawn = checkpoints[0].SpawnTransform;
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var movement = player.GetComponent<PlayerMovement>();
            var input = player.GetComponent<PlayerInputReader>();
            var look = player.GetComponent<PlayerCameraController>();
            var cam = player.GetComponentInChildren<Camera>();
            var pivot = player.transform.Find("CameraPivot");

            var systems = new GameObject("GameSystems");
            var fader = systems.AddComponent<RespawnFader>();
            var mgr = systems.AddComponent<CheckpointManager>();
            mgr.player = movement; mgr.input = input; mgr.fader = fader;
            mgr.checkpoints = checkpoints.ToArray();
            mgr.fallHeight = -300f;
            mgr.fallDepthBelowCheckpoint = 0f;
            systems.AddComponent<VanthType>();

            var audioGo = new GameObject("Audio");
            audioGo.transform.SetParent(systems.transform, false);
            var sound = audioGo.AddComponent<VanthAudio>();
            sound.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMusicPath);
            var amb = audioGo.AddComponent<CitadelAmbience>();
            amb.listener = cam.transform;

            var amberGo = new GameObject("AmberHeld");
            amberGo.transform.SetParent(pivot, false);
            amberGo.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f);
            var amber = amberGo.AddComponent<AmberHeld>();
            amber.coreMaterial = mEmber;
            amber.haloMaterial = Map("V_LightColumn");
            amber.pointLight = pivot.Find("EmberLight")?.GetComponent<Light>();

            var flow = systems.AddComponent<GameFlow>();
            flow.player = movement; flow.input = input; flow.cameraController = look; flow.playerCamera = cam;
            flow.relay = null; flow.sound = sound; flow.amber = amber;
            flow.startPlaying = true;
            flow.titleScene = "VANTH_Suspended";
            flow.menuPosition = new Vector3(0f, 14f, -120f);
            flow.menuLookAt = new Vector3(0f, 120f, 30f);

            var lightRun = systems.AddComponent<CitadelLight>();
            lightRun.zones = burnZones.ToArray();
            lightRun.player = movement; lightRun.checkpoints = mgr; lightRun.amber = amber;

            var interactor = cam.gameObject.AddComponent<Interactor>();
            interactor.cam = cam;

            var stage = systems.AddComponent<CitadelStage>();
            stage.player = movement; stage.input = input; stage.checkpoints = mgr; stage.lightRun = lightRun; stage.interactor = interactor;
            stage.stone = stone; stage.lever = lever; stage.lift = lift; stage.panel = panel;
            stage.fragments = frags; stage.door = door; stage.sun = sun;
            stage.killZones = killZones.ToArray();
            stage.relay = relayRef; stage.well = wellRef;
            // The way out is at the top of the Lantern Well, behind its door.
            stage.exitZone = new Bounds(wellExit + new Vector3(0f, 2f, 0f), new Vector3(4f, 6f, 6f));
            foreach (var f in frags) if (f != null) f.stage = stage;
            door.stage = stage;

            // Reverb: stone corridor in the throat, a vast hall, a cave on the way down.
            Reverb("Reverb_Throat", V(0f, 20f, 118f), 30f, 62f, AudioReverbPreset.StoneCorridor);
            Reverb("Reverb_Hall", V(0f, 20f, 318f), 120f, 175f, AudioReverbPreset.Hangar);
            Reverb("Reverb_Descent", V(0f, -76f, 630f), 110f, 150f, AudioReverbPreset.Cave);
            AirMotes();
        }

        static void Reverb(string name, Vector3 pos, float min, float max, AudioReverbPreset preset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.position = pos;
            var z = go.AddComponent<AudioReverbZone>();
            z.minDistance = min; z.maxDistance = max; z.reverbPreset = preset;
        }

        static void AirMotes()
        {
            var go = new GameObject("AirMotes");
            go.transform.SetParent(world, false);
            go.AddComponent<Vanth.Environment.FollowActiveCamera>();
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = new Color(0.86f, 0.9f, 0.97f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.gravityModifier = -0.002f;
            var em = ps.emission; em.rateOverTime = 30f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44f, 18f, 44f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.12f; noise.scrollSpeed = 0.05f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.maxParticleSize = 0.02f;
            r.sharedMaterial = mMote;
        }
    }
}
