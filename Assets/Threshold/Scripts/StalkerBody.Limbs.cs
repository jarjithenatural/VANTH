using UnityEngine;

namespace Vanth.Threshold
{
    // The limbs: up to four contacts (two feet, two hands), each planted while it bears weight and swung along an arc
    // to where the body will be when it lands. Two-bone IK bends hip and knee, shoulder and elbow.
    public partial class StalkerBody
    {
        struct Limb
        {
            public Transform a, b, c;          // upper, middle, end (thigh, shin, foot / upper arm, forearm, hand)
            public float l1, l2;
            public Vector3 restB, restC;       // child offsets at rest (the bones' rest rotation is zero)
            public int side;                   // -1 left, +1 right, of the body's own rest frame
            public bool isHand;
            public Vector3 plant, from, target, n, fromN;
            public Vector3 bend;               // last frame's bend direction (knee / elbow), for continuity
            public bool swinging, early, forced, down;   // down: on the stone (planted or stepping); otherwise free (FK)
            public float swingStart, swingDur, lift;
        }

        readonly Limb[] limb = new Limb[4];
        float cycle, ankleRest = 0.1f, wristRest = 0.06f;
        Vector3 thighRestL, thighRestR;
        float curDuty = 0.6f, curCycleTime = 0.9f, curLead, curLift;
        float gallop, handW;
        bool hasArms;
        Vector3 restElbowL, restElbowR, restWristL, restWristR;
        float A1, A2;

        void InitLimbs()
        {
            if (!(footL && thighL && shinL && footR && thighR && shinR && hips && spine && chest)) return;
            limb[0] = MakeLimb(thighL, shinL, footL, -1, false);
            limb[1] = MakeLimb(thighR, shinR, footR, 1, false);
            ankleRest = Mathf.Max(0.02f, Mathf.Min(footL.position.y, footR.position.y) - transform.position.y);
            thighRestL = transform.InverseTransformPoint(thighL.position); thighRestR = transform.InverseTransformPoint(thighR.position);
            hasArms = upperArmL && foreArmL && handL && upperArmR && foreArmR && handR;
            if (hasArms)
            {
                limb[2] = MakeLimb(upperArmL, foreArmL, handL, -1, true);
                limb[3] = MakeLimb(upperArmR, foreArmR, handR, 1, true);
                A1 = limb[2].l1; A2 = limb[2].l2;
                restElbowL = foreArmL.localPosition; restWristL = handL.localPosition;
                restElbowR = foreArmR.localPosition; restWristR = handR.localPosition;
            }
            ready = true;
            ReplantAll();
        }

        static Limb MakeLimb(Transform a, Transform b, Transform c, int side, bool hand)
        {
            return new Limb
            {
                a = a, b = b, c = c, side = side, isHand = hand,
                l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position),
                restB = b.localPosition, restC = c.localPosition,
            };
        }

        /// <summary>Every contact down where it stands now (a teleport, a reset).</summary>
        void ReplantAll()
        {
            for (int i = 0; i < 4; i++)
            {
                if (limb[i].a == null) continue;
                bool hand = limb[i].isHand;
                limb[i].swinging = false; limb[i].early = false; limb[i].forced = false;
                limb[i].down = !hand || xQuad > 0.55f;
                limb[i].plant = Neutral(i, 0f, out limb[i].n);
                limb[i].target = limb[i].plant; limb[i].from = limb[i].plant; limb[i].fromN = limb[i].n;
            }
        }

        // ------------------------------------------------------------------ where a contact belongs
        /// <summary>Its resting place in the body's frame (x across, z along; on the surface), for the blended posture.</summary>
        Vector3 NeutralLocal(int i)
        {
            bool hand = limb[i].isHand; int side = limb[i].side;
            Vector3 up;
            if (!hand)
            {
                Vector3 hipLocal = side < 0 ? thighRestL : thighRestR;
                float w = Mathf.Lerp(footWidth, footWidth * 0.55f, sprintBlend) * (1f + crouch * 0.8f);
                up = new Vector3(side * w + hipLocal.x * 0.2f, 0f, hipLocal.z);
            }
            else up = new Vector3(side * 0.34f, 0f, 0.55f);
            float g = gallop, low = Mathf.Max(stalkBlend, 1f - g);
            Vector3 q = hand
                ? new Vector3(side * Mathf.Lerp(0.3f, 0.5f, low), 0f, Mathf.Lerp(0.82f, 0.6f, low))
                : new Vector3(side * Mathf.Lerp(0.22f, 0.4f, low), 0f, Mathf.Lerp(-0.74f, -0.6f, low));
            Vector3 b = hand ? new Vector3(-side * 0.47f, 0f, 0.6f) : new Vector3(-side * 0.42f, 0f, -0.96f);   // rolled over: sides swap
            return Vector3.Lerp(up, limbBridge ? b : q, xQuad);
        }

        /// <summary>Where the contact goes, `lead` metres ahead along the frame, on the surface (at ankle or wrist height).</summary>
        Vector3 Neutral(int i, float lead, out Vector3 normal)
        {
            Vector3 local = NeutralLocal(i);
            Vector3 p = Fp + Fr * new Vector3(local.x, 0f, local.z + lead);
            p = OnSurface(p, out normal);
            return p + normal * (limb[i].isHand ? wristRest : ankleRest);
        }

        /// <summary>The point on the stone under p (along the body's up): the floor plane, or a ray onto a wall or ceiling.</summary>
        Vector3 OnSurface(Vector3 p, out Vector3 normal)
        {
            Vector3 u = Up;
            normal = u;
            Vector3 plane = p - u * Vector3.Dot(p - Fp, u);
            if (OnFloor) return plane;
            if (Physics.Raycast(plane + u * 0.9f, -u, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore) && Vector3.Dot(hit.normal, u) > 0.35f)
            { normal = hit.normal; return hit.point; }
            return plane;
        }

        // ------------------------------------------------------------------ the clock
        float Offset(int i)
        {
            float u = i == 0 ? 0f : i == 1 ? 0.5f + gaitLimp * 0.3f : i == 2 ? 0.5f : 0f;
            float crawl = i == 0 ? 0f : i == 1 ? 0.5f : i == 2 ? 0.25f : 0.75f;     // lateral sequence: hind L, fore L, hind R, fore R
            float gal = i == 0 ? 0f : i == 1 ? 0.1f : i == 2 ? 0.6f : 0.5f;        // rotary gallop: hinds, then fores
            float q = Mathf.Lerp(crawl, gal, gallop);
            float b = i == 0 ? 0f : i == 1 ? 0.5f : i == 2 ? 0.5f : 0f;            // bridge: diagonal pairs, a skitter
            return Mathf.Lerp(u, limbBridge ? b : q, xQuad);
        }

        void Clock(float dt)
        {
            float spd = velocity.magnitude;
            float gTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gallopSpeed * 0.4f, gallopSpeed, spd));
            gallop = Mathf.Lerp(gallop, gTarget, 1f - Mathf.Exp(-dt * 5f));
            float strideU = Mathf.Min(strideMax, strideBase + stridePerSpeed * spd) * (1f - 0.25f * stalkBlend) * (1f - 0.15f * searchBlend);
            float strideQ = Mathf.Min(4.7f, 1.1f + 0.3f * spd) * (1f - 0.2f * stalkBlend);   // a quick, scuttling bound: the limbs stay in reach
            float strideB = Mathf.Min(3.6f, 1.0f + 0.26f * spd);
            float stride = Mathf.Lerp(strideU, limbBridge ? strideB : strideQ, xQuad);
            float dutyU = Mathf.Lerp(Mathf.Lerp(0.62f, 0.72f, stalkBlend), Mathf.Lerp(0.38f, 0.3f, sprintBlend), runBlend);
            float dutyQ = Mathf.Lerp(0.74f, 0.3f, gallop);
            float dutyB = Mathf.Lerp(0.62f, 0.38f, gallop);
            curDuty = Mathf.Lerp(dutyU, limbBridge ? dutyB : dutyQ, xQuad);
            curCycleTime = spd > 0.2f ? stride / spd : 0.9f;
            // a limb needs a moment in the air to get where it is going: the time on the stone gives way to it as the
            // pace rises (never a foot flung forward in a hundredth of a second)
            float minSwing = Mathf.Lerp(Mathf.Lerp(0.3f, 0.2f, runBlend), Mathf.Lerp(0.24f, 0.17f, gallop), xQuad);
            curDuty = Mathf.Clamp(Mathf.Min(curDuty, 1f - minSwing / Mathf.Max(0.05f, curCycleTime)), 0.22f, 0.85f);
            float advance = spd * dt / stride;
            // standing, it keeps stepping until every contact is down and the stance is sound
            bool unsettled = false;
            for (int i = 0; i < 4; i++)
            {
                if (limb[i].a == null || !limb[i].down) continue;
                if (limb[i].swinging) { unsettled = true; break; }
                Vector3 home = Neutral(i, 0f, out _);
                if (Vector3.ProjectOnPlane(limb[i].plant - home, Up).sqrMagnitude > 0.3f * 0.3f) { unsettled = true; break; }
            }
            if (spd < 0.25f && unsettled) advance = Mathf.Max(advance, dt / 0.8f);
            // the uneven rhythm: one step comes a little late, the next hurries
            advance *= 1f + 0.12f * Mathf.Sin(cycle * Mathf.PI * 2f - 0.6f) * (1f - runBlend * 0.5f) * (1f - xQuad * 0.6f);
            cycle += advance;
            curLead = spd * curCycleTime * curDuty * 0.5f;
            float liftU = Mathf.Lerp(liftWalk, liftRun, runBlend) * (1f - stalkBlend * 0.5f) * (1f + stumble);
            float liftQ = Mathf.Lerp(0.14f, 0.36f, gallop) * (1f - stalkBlend * 0.4f);
            curLift = Mathf.Lerp(liftU, limbBridge ? 0.24f : liftQ, xQuad);
        }

        // ------------------------------------------------------------------ plans and solves
        float hipDrop;
        void Limbs(float dt, float t)
        {
            bool airborne = InAir || flipping;
            // hands on the stone when it is (mostly) on all fours or in the bridge
            // (rising, they push off the stone early: the hands leave first, the body comes up off them)
            bool rising = wantPosture == Posture.Upright && OnFloor;
            bool handsOn = hasArms && xQuad > (rising ? 0.88f : 0.55f);
            handW = Mathf.MoveTowards(handW, handsOn ? 1f : 0f, dt / 0.22f);
            if (hasArms)
                for (int i = 2; i < 4; i++)
                {
                    if (handsOn && !limb[i].down)
                    {
                        // a hand comes down from wherever it is
                        limb[i].down = true; limb[i].swinging = true; limb[i].forced = true; limb[i].early = false;
                        limb[i].from = limb[i].c.position; limb[i].fromN = Up; limb[i].swingStart = t; limb[i].swingDur = 0.22f;
                        limb[i].target = Neutral(i, curLead * 0.5f, out limb[i].n);
                    }
                    else if (!handsOn && limb[i].down && handW <= 0f) limb[i].down = false;
                }

            // skidding, the planted contacts really slide on the stone with the body
            if (skid > 0.3f)
            {
                Vector3 slide = Vector3.ProjectOnPlane(velocity * dt, Up);
                for (int i = 0; i < 4; i++) if (limb[i].down && !limb[i].swinging) limb[i].plant += slide;
            }

            for (int i = 0; i < 4; i++)
            {
                if (limb[i].a == null || !limb[i].down) continue;
                UpdateLimb(i, Mathf.Repeat(cycle + Offset(i), 1f), t, airborne);
            }

            // the hips come down if a leg cannot reach (never a straight, locked leg); hands pull the chest down less
            float drop = 0f;
            for (int i = 0; i < 4; i++)
            {
                if (limb[i].a == null || !limb[i].down || airborne || limb[i].swinging) continue;   // (only what stands on the stone: a limb in the air just reaches short)
                float o = Overreach(limb[i].a.position, LimbPos(i, t), limb[i].l1 + limb[i].l2);
                drop = Mathf.Max(drop, limb[i].isHand ? o * 0.6f * handW : o);
            }
            // (quickly but never in one frame, and back up slowly)
            drop = Mathf.Min(drop, 0.9f);
            hipDrop = drop > hipDrop ? Mathf.Max(Mathf.Lerp(hipDrop, drop, 1f - Mathf.Exp(-dt * 30f)), drop - 0.03f) : Mathf.Lerp(hipDrop, drop, 1f - Mathf.Exp(-dt * 6f));   // (never more than 3 cm short: the foot would slide)
            if (hipDrop > 1e-4f) hips.position -= Up * hipDrop;

            // legs
            Vector3 u = Up, f = Fw, r = Rt;
            for (int i = 0; i < 2; i++)
            {
                int s = limb[i].side;
                Vector3 poleU = f + u * 0.1f + r * s * 0.15f;
                Vector3 poleQ = f * 0.85f - u * 0.3f + r * s * 0.3f;
                Vector3 poleB = u + f * 0.2f - r * s * 0.35f;
                Vector3 pole = Vector3.Lerp(poleU, limbBridge ? poleB : poleQ, xQuad);
                if (flipping) pole = Vector3.Slerp(poleQ, poleB, bFlip);
                SolveLimb(i, pole, 1f, t);
            }
        }

        void UpdateLimb(int i, float ph, float t, bool airborne)
        {
            ref Limb L = ref limb[i];
            float duty = curDuty, cycleTime = curCycleTime, lead = curLead;
            bool stance = ph < duty;
            float reachLimit = (L.l1 + L.l2) * 0.58f;
            Vector3 home = Neutral(i, 0f, out _);
            Vector3 rel = Vector3.ProjectOnPlane(L.plant - home, Up);

            if (L.swinging && t >= L.swingStart + L.swingDur * (L.early || L.forced ? 1f : 0.9f) && (stance || L.forced || L.early || t >= L.swingStart + L.swingDur) && !airborne)
            {
                // lands (the swing always finishes first: nothing snaps down)
                L.swinging = false; L.early = false; L.forced = false; L.plant = L.target;
                float hard = Mathf.Clamp01(0.45f + runBlend * 0.4f + sprintBlend * 0.15f + gallop * 0.3f + landing * 0.6f);
                PlantSound(L.plant, L.isHand, hard);
            }
            else if (!L.swinging && airborne)
            {
                // in the air: every contact lets go and reaches for where it will land
                L.swinging = true; L.forced = true; L.early = false; L.from = L.plant; L.fromN = L.n; L.swingStart = t;
                L.swingDur = flipping ? Mathf.Max(0.1f, (1f - flipT) * flipTime * 0.95f) : Mathf.Max(0.1f, AirRemaining());
            }
            // (out of reach in 3D too: rising off all fours, the feet left behind step in under it)
            else if (!L.swinging && (!stance || rel.magnitude > reachLimit || Overreach(L.a.position, L.plant, L.l1 + L.l2) > 0.3f))
            {
                // lifts off: swing to where the body will be when it lands. A contact left out of reach (a sudden burst,
                // a hard turn) lifts early: a quick extra step, never a stretched limb or one dragged over the stone
                L.early = stance; L.forced = false;
                L.swinging = true; L.from = L.plant; L.fromN = L.n; L.swingStart = t;
                L.swingDur = L.early ? Mathf.Clamp((1f - duty) * cycleTime, 0.13f, 0.2f) : Mathf.Max(0.08f, (1f - duty) * cycleTime);
            }
            if (L.swinging)
            {
                float remain = Mathf.Max(0f, L.swingStart + L.swingDur - t);
                Vector3 ahead = Vector3.ProjectOnPlane(velocity, Up) * remain;
                L.target = Neutral(i, lead, out L.n) + ahead;
                if (!airborne)
                {
                    // never aim a step further than the limb will reach when it lands
                    Vector3 landHome = home + ahead;
                    Vector3 off = Vector3.ProjectOnPlane(L.target - landHome, Up);
                    if (off.magnitude > reachLimit * 0.92f) L.target = landHome + off.normalized * reachLimit * 0.92f;
                }
                L.lift = airborne ? (flipping ? 0.45f : 0.3f) : curLift;
            }
        }

        Vector3 LimbPos(int i, float t)
        {
            ref Limb L = ref limb[i];
            if (!L.swinging) return L.plant;
            float s = Mathf.Clamp01((t - L.swingStart) / Mathf.Max(1e-3f, L.swingDur));
            float e = s * s * (3f - 2f * s);
            Vector3 p = Vector3.Lerp(L.from, L.target, e);
            Vector3 n = Vector3.Slerp(L.fromN, L.n, e);
            p += n * Mathf.Sin(s * Mathf.PI) * L.lift * Mathf.Clamp01(Vector3.Distance(L.from, L.target) / 0.4f + (L.forced ? 0.6f : 0f));
            return p;
        }

        float Overreach(Vector3 root, Vector3 end, float len)
        {
            Vector3 u = Up;
            float max = len * 0.985f;
            Vector3 d = end - root;
            float down = -Vector3.Dot(d, u);
            float horiz = Vector3.ProjectOnPlane(d, u).magnitude;
            if (horiz >= max) return d.magnitude - max;
            float allowed = Mathf.Sqrt(max * max - horiz * horiz);
            return Mathf.Max(0f, down - allowed);
        }

        /// <summary>Bends the limb to its contact (weight w over whatever pose it had), and turns the foot or hand onto the stone.</summary>
        void SolveLimb(int i, Vector3 pole, float w, float t)
        {
            ref Limb L = ref limb[i];
            if (L.a == null || w <= 0f) return;
            Vector3 end = LimbPos(i, t);
            Vector3 a = L.a.position;
            float wHand = w; Quaternion fkHand = L.c.rotation;
            if (w < 0.999f)
            {
                // part way between its own pose and the contact: blend where it reaches and which way the joint bends
                // (never the rotations themselves, which can turn the long way round), then solve fully
                Vector3 fkEnd = L.c.position, fkMid = L.b.position;
                Vector3 line = fkEnd - a;
                Vector3 fkBend = line.sqrMagnitude > 1e-6f ? Vector3.ProjectOnPlane(fkMid - a, line.normalized) : Vector3.zero;
                end = Vector3.Lerp(fkEnd, end, w);
                if (fkBend.sqrMagnitude > 1e-6f) { pole = Vector3.Slerp(fkBend.normalized, pole.normalized, w); if (w < 0.05f) L.bend = fkBend.normalized; }
                w = 1f;
            }
            Vector3 mid = KneeFor(a, end, L.l1, L.l2, pole, ref L.bend, out Vector3 reached, out Vector3 hinge);
            if (L.isHand) hinge = -hinge;   // an elbow juts out behind the arm's front (a knee in front of the leg's)
            Quaternion ra = AimHinge(L.restB, mid - a, hinge);
            if (w >= 0.999f) L.a.rotation = ra; else L.a.rotation = Quaternion.Slerp(L.a.rotation, ra, w);
            Quaternion rb = AimHinge(L.restC, reached - L.b.position, hinge);
            if (w >= 0.999f) L.b.rotation = rb; else L.b.rotation = Quaternion.Slerp(L.b.rotation, rb, w);

            float s = L.swinging ? Mathf.Clamp01((t - L.swingStart) / Mathf.Max(1e-3f, L.swingDur)) : 0f;
            Vector3 n = L.swinging ? Vector3.Slerp(L.fromN, L.n, s) : L.n;
            if (!L.isHand)
            {
                // the sole on the stone while planted (on its toes when on all fours); toes down as it lifts, up as it reaches
                // (rolling over, the feet turn round with the body, smoothly)
                Vector3 toes = Vector3.ProjectOnPlane(Quaternion.AngleAxis(180f * Bridgeness * flipSign, n) * Fw, n);
                if (toes.sqrMagnitude < 1e-4f) toes = Vector3.ProjectOnPlane(Fw, n);
                float heel = 32f * xQuad * (1f - Bridgeness);
                float toe = L.swinging ? Mathf.Lerp(35f, -15f, s) * Mathf.Sin(s * Mathf.PI) * (0.5f + runBlend) : 0f;
                L.c.rotation = Basis(Vector3.forward, Vector3.up, toes.normalized, n) * E(heel + toe + stumble * 10f, 0f, 0f);
            }
            else
            {
                // the hand: palm to the stone, long fingers splayed out (forward and outward; sideways and back in the bridge)
                Vector3 fingers = Vector3.Lerp(Fw * 0.8f + Rt * L.side * 0.6f, -Rt * L.side * 0.85f - Fw * 0.35f, Bridgeness);
                fingers = Vector3.ProjectOnPlane(fingers, n);
                if (fingers.sqrMagnitude < 1e-4f) fingers = Vector3.ProjectOnPlane(Fw, n);
                Quaternion flat = Basis(Vector3.down, Vector3.right * -L.side, fingers.normalized, -n);
                // lifting, the fingers curl under
                if (L.swinging) flat = flat * E(Mathf.Sin(s * Mathf.PI) * 40f, 0f, 0f);
                L.c.rotation = wHand >= 0.999f ? flat : Quaternion.Slerp(fkHand, flat, wHand);
            }
            if (!L.swinging && skid <= 0.3f && wHand >= 0.999f) MaxPlantedSlip = Mathf.Max(MaxPlantedSlip, Vector3.Distance(L.c.position, L.plant));
        }

        /// <summary>Two-bone solve: where the middle joint goes so the chain reaches the target, bending toward `pole`.</summary>
        const float BendSpeed = 720f;
        static float BendStep => BendSpeed * Mathf.Deg2Rad * Mathf.Max(Time.deltaTime, 1e-4f);

        static Vector3 KneeFor(Vector3 a, Vector3 target, float l1, float l2, Vector3 pole, ref Vector3 bend, out Vector3 reached, out Vector3 hinge)
        {
            Vector3 d = target - a; float dist = d.magnitude;
            Vector3 dn = dist > 1e-4f ? d / dist : Vector3.down;
            float D = Mathf.Clamp(dist, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            reached = a + dn * D;
            float along = (l1 * l1 - l2 * l2 + D * D) / (2f * D);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
            // the bend: toward the pole, but where the pole runs nearly along the limb (its sideways part tiny and
            // swinging about) it holds the way it bent last frame instead, so a knee or an elbow never spins round
            float pm = pole.magnitude;
            Vector3 po = pole - Vector3.Dot(pole, dn) * dn;
            Vector3 prev = bend - Vector3.Dot(bend, dn) * dn;
            Vector3 b;
            if (prev.sqrMagnitude < 1e-6f) b = po.sqrMagnitude > 1e-8f ? po.normalized : Vector3.Cross(dn, Vector3.right).normalized;
            else
            {
                float wq = pm > 1e-5f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.45f, po.magnitude / pm)) : 0f;
                Vector3 want = po.sqrMagnitude > 1e-8f ? Vector3.Slerp(prev.normalized, po.normalized, wq).normalized : prev.normalized;
                // and a joint's bend never swings round faster than bendSpeed (a roll, a sudden new pole): no pops
                b = Vector3.RotateTowards(prev.normalized, want, BendStep, 0f);
                b = (b - Vector3.Dot(b, dn) * dn).normalized;
            }
            bend = b;
            hinge = Vector3.Cross(b, dn).normalized;
            return a + dn * along + b * h;
        }

        /// <summary>
        /// World rotation for a bone whose rest pose is zero rotation, so its child (at restChild, local) points along
        /// worldDir and its rest sideways axis lies on the joint's hinge: both bones of a limb share the hinge, so the
        /// lower one can never roll over on its own, however straight or folded the limb.
        /// </summary>
        static Quaternion AimHinge(Vector3 restChild, Vector3 worldDir, Vector3 hinge)
        {
            Vector3 rd = restChild.sqrMagnitude > 1e-8f ? restChild.normalized : Vector3.down;
            Vector3 rf = Vector3.forward - Vector3.Dot(Vector3.forward, rd) * rd;
            if (rf.sqrMagnitude < 1e-6f) rf = Vector3.right;
            Vector3 wd = worldDir.sqrMagnitude > 1e-8f ? worldDir.normalized : Vector3.down;
            Vector3 wf = Vector3.Cross(hinge, -wd);
            if (wf.sqrMagnitude < 1e-6f) wf = Vector3.Cross(Vector3.right, -wd);
            return Quaternion.LookRotation(wf.normalized, -wd) * Quaternion.Inverse(Quaternion.LookRotation(rf.normalized, -rd));
        }

        /// <summary>
        /// World rotation for a bone whose rest pose is zero rotation, so that its child (at restChild, local) points
        /// along worldDir, and its rest forward (+Z) turns toward worldPole.
        /// </summary>
        Quaternion Aim(Vector3 restChild, Vector3 worldDir, Vector3 worldPole)
        {
            Vector3 rd = restChild.sqrMagnitude > 1e-8f ? restChild.normalized : Vector3.down;
            Vector3 rf = Vector3.forward - Vector3.Dot(Vector3.forward, rd) * rd;
            if (rf.sqrMagnitude < 1e-6f) rf = Vector3.right;
            Vector3 wd = worldDir.sqrMagnitude > 1e-8f ? worldDir.normalized : Fr * rd;
            Vector3 wf = worldPole - Vector3.Dot(worldPole, wd) * wd;
            if (wf.sqrMagnitude < 1e-6f) wf = Fw;
            var qRest = Quaternion.LookRotation(rf.normalized, -rd);
            var qWorld = Quaternion.LookRotation(wf.normalized, -wd);
            return qWorld * Quaternion.Inverse(qRest);
        }

        /// <summary>The rotation taking restA exactly onto worldA, and restB as near worldB as it can.</summary>
        static Quaternion Basis(Vector3 restA, Vector3 restB, Vector3 worldA, Vector3 worldB)
        {
            Vector3 rb = Vector3.ProjectOnPlane(restB, restA); if (rb.sqrMagnitude < 1e-6f) rb = Vector3.Cross(restA, Vector3.right);
            Vector3 wb = Vector3.ProjectOnPlane(worldB, worldA); if (wb.sqrMagnitude < 1e-6f) wb = Vector3.Cross(worldA, Vector3.right);
            return Quaternion.LookRotation(worldA, wb) * Quaternion.Inverse(Quaternion.LookRotation(restA, rb));
        }

        // ------------------------------------------------------------------ arms
        void Arms(float t, float dt, float roar, Vector3 jerk, float cyclePhase, float moving)
        {
            float wU = 1f - xQuad;
            float s = Mathf.Sin(cyclePhase * Mathf.PI * 2f);
            float amp = Mathf.Lerp(18f, 45f, runBlend) * moving;
            ArmFK(upperArmL, foreArmL, handL, -s * amp * 0.55f, 1f, 0f, roar, jerk.z * 0.4f);
            ArmFK(upperArmR, foreArmR, handR, s * amp * 0.55f, -1f, reachBlend, roar, -jerk.z * 0.25f);
            if (!hasArms) return;

            if (wU > 0.01f)
            {
                // upright: hands on the floor sprinting off a burst (a bounding push, both hands), stalking (knuckles
                // skimming), getting down to look (one hand), asleep (both hang to the stone), bracing in a skid (one)
                Vector3 p = Fp, f = Fw, r = Rt;
                bool burst = sprintBlend > 0.4f && (accel > handPlantAccel || handMode > 0.5f);
                if (Mathf.Floor(cycle) != handCycle) { handCycle = Mathf.Floor(cycle); handMode = sprintBlend > 0.4f && Random.value < handPlantChance ? 1f : 0f; }
                float ph = Mathf.Repeat(cycle, 1f);
                bool contact = burst && ph > 0.52f && ph < 0.72f;
                if (contact && !burstDown)
                {
                    burstDown = true;
                    Vector3 ahead = p + f * (0.7f + speed * 0.06f);
                    burstL = Floor(ahead - r * 0.32f); burstR = Floor(ahead + r * 0.32f);
                    PlantSound(ahead, true, 0.9f);
                }
                else if (!contact) burstDown = false;
                float burstW = burst ? Mathf.Clamp01(1f - Mathf.Abs(ph - 0.62f) / 0.16f) * wU : 0f;
                if (burstW > 0.01f && burstDown) { HandIK(2, burstL, burstW); HandIK(3, burstR, burstW); }
                float floorW = Mathf.Max(dormant, stalkBlend * 0.55f) * wU;
                if (floorW > 0.01f)
                {
                    float swing = stalkBlend * moving * 0.35f;
                    Vector3 baseL = p + f * (0.55f + s * swing) - r * 0.34f;
                    Vector3 baseR = p + f * (0.55f - s * swing) + r * 0.34f;
                    HandIK(2, Floor(baseL) + Up * 0.05f * (1f - dormant), floorW);
                    if (reachBlend < 0.5f) HandIK(3, Floor(baseR) + Up * 0.05f * (1f - dormant), floorW);
                }
                float groundW = pose == Pose.Ground ? Mathf.Clamp01(crouch / 0.5f) * wU : 0f;
                if (groundW > 0.01f) HandIK(2, Floor(Vector3.Lerp(p, poseTarget, 0.5f) - r * 0.3f), groundW);
                if (skid > 0.05f) HandIK(2, Floor(p - r * 0.6f + f * 0.2f), Mathf.Clamp01(skid * 1.6f) * wU);
                // reaching to a point (a door's edge), or found: both arms come up at it
                if (hasReachPoint && reachBlend > 0.01f) HandIK(3, reachPoint, reachBlend * wU);
                if (found > 0.01f)
                {
                    Vector3 at = poseTarget + Vector3.up * 1.2f;
                    HandIK(2, at - r * 0.3f, found * 0.8f * wU);
                    HandIK(3, at + r * 0.3f, found * 0.8f * wU);
                }
            }

            // on all fours / in the bridge: the hands are contacts like the feet
            if (handW > 0.001f)
            {
                Vector3 u = Up, f = Fw, r = Rt;
                for (int i = 2; i < 4; i++)
                {
                    if (!limb[i].down) continue;
                    int sd = limb[i].side;
                    Vector3 poleU = -f * 0.6f + r * sd * 0.7f + u * 0.2f;
                    Vector3 poleQ = -f * 0.25f + r * sd * 0.95f + u * 0.5f;        // elbows out and up: a spider's
                    Vector3 poleB = u * 0.9f - r * sd * 0.55f + f * 0.15f;
                    Vector3 pole = Vector3.Lerp(poleU, limbBridge ? poleB : poleQ, xQuad);
                    if (flipping) pole = Vector3.Slerp(poleQ, poleB, bFlip);
                    SolveLimb(i, pole, Mathf.SmoothStep(0f, 1f, handW), t);
                }
            }
        }

        float handMode, handCycle = -1f; bool burstDown; Vector3 burstL, burstR;

        Vector3 Floor(Vector3 p) { p = p - Up * Vector3.Dot(p - Fp, Up); return p + Up * 0.06f; }

        void HandIK(int i, Vector3 target, float w)
        {
            if (w <= 0f || !hasArms) return;
            ref Limb L = ref limb[i];
            Quaternion u0 = L.a.rotation, f0 = L.b.rotation, h0 = L.c.rotation;
            Vector3 a = L.a.position;
            Vector3 pole = -Fw * 0.6f + Rt * L.side * 0.7f + Up * 0.2f;   // elbows back and out: wrong
            Vector3 elbow = KneeFor(a, target, L.l1, L.l2, pole, ref L.bend, out Vector3 reached, out Vector3 hinge);
            hinge = -hinge;
            L.a.rotation = Quaternion.Slerp(u0, AimHinge(L.restB, elbow - a, hinge), w);
            L.b.rotation = Quaternion.Slerp(f0, AimHinge(L.restC, reached - L.b.position, hinge), w);
            // the hand: palm down, fingers spread forward and splayed
            Quaternion h1 = Basis(Vector3.down, Vector3.right * -L.side, Vector3.ProjectOnPlane(Fw * 0.8f + Rt * L.side * 0.5f, Up).normalized, -Up);
            L.c.rotation = Quaternion.Slerp(h0, h1, w * 0.8f);
        }

        void ArmFK(Transform upper, Transform fore, Transform hand, float swing, float side, float reach, float roar, float twitchRoll)
        {
            if (!upper) return;
            float chase = runBlend * (1f - reach);
            // running upright: they claw forward and back, wide, out of step with each other by a little
            float pitch = Mathf.Lerp(Mathf.Lerp(swing - 4f, swing * 0.9f - 42f, chase), -88f, reach);
            pitch = Mathf.Lerp(pitch, pitch - 25f * sprintBlend, chase);
            pitch = Mathf.Lerp(pitch, -55f, searchBlend * 0.5f * (1f - chase));   // searching: raised, feeling ahead
            pitch = Mathf.Lerp(pitch, -32f, roar);
            float splay = Mathf.Lerp(Mathf.Lerp(7f, 2f, reach), -48f, roar) - 14f * sprintBlend - 10f * searchBlend;
            upper.localRotation = E(pitch, 0f, side * splay + twitchRoll);
            float elbow = Mathf.Lerp(-14f - Mathf.Abs(swing) * 0.3f, -4f, reach);
            elbow = Mathf.Lerp(elbow, -34f, chase * 0.7f);
            elbow = Mathf.Lerp(elbow, -40f, searchBlend * 0.5f);
            if (fore) fore.localRotation = E(Mathf.Lerp(elbow, -24f, roar), 0f, 0f);
            float grasp = Mathf.Sin(Time.time * (6f + 10f * roar + 8f * searchBlend)) * (8f + 10f * roar + 6f * searchBlend);
            float ht = Time.time - handTwitchAt;
            float twitchCurl = side == handTwitchSide && ht > 0f ? Mathf.Exp(-ht * 3f) * Mathf.Clamp01(ht * 12f) * 26f : 0f;
            if (hand) hand.localRotation = E(Mathf.Lerp(Mathf.Lerp(-10f, 10f + grasp, reach), 20f + grasp, roar) + twitchCurl + 25f * sprintBlend, 0f, twitchCurl * 0.3f * side);
        }
    }
}
