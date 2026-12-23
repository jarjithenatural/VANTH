using UnityEngine;

namespace Vanth.Threshold
{
    // Postures: upright, on all fours, the bridge. The torso (hips, spine, chest) is built for each one from a few
    // directions in the body's frame, and the results are blended; the bridge is reached by rolling over in a hop.
    public partial class StalkerBody
    {
        struct Torso { public Vector3 hipPos; public Quaternion hips, spine, chest; }

        float xQuad;                 // 0 upright .. 1 on all fours (or in the bridge)
        float bFlip;                 // 0 belly down .. 1 belly up (the bridge), eased while it rolls
        bool flipping, limbBridge;   // limbBridge: the contacts are placed for the bridge (from the start of a roll to it)
        float flipT, flipSign = 1f, nextFlipOk; int flipDir;

        void UpdatePosture(float dt, float roar)
        {
            Posture want = wantPosture;
            // the poses (listen at a cabinet, reach, roar, found, asleep) belong to the upright body
            bool needUpright = dormant > 0.05f || roar > 0.02f || pose != Pose.None || reachBlend > 0.05f || found > 0.02f || hasReachPoint;
            if (!OnFloor || InAir) want = Posture.Quad;                // on a wall, a ceiling, in the air: all fours
            else if (needUpright) want = Posture.Upright;

            if (flipping)
            {
                flipT += dt / Mathf.Max(0.1f, flipTime);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flipT));
                bFlip = flipDir > 0 ? e : 1f - e;
                if (flipT >= 1f) { flipping = false; bFlip = flipDir > 0 ? 1f : 0f; landing = Mathf.Max(landing, 0.6f); }
                return;
            }
            float tq = want == Posture.Upright ? 0f : 1f;
            if (bFlip > 0.5f && want != Posture.Bridge) { StartFlip(-1); return; }      // out of the bridge first, by rolling back
            if (want == Posture.Bridge && xQuad >= 0.999f && bFlip < 0.5f && OnFloor && Time.time > nextFlipOk) { StartFlip(1); return; }
            xQuad = Mathf.MoveTowards(xQuad, tq, dt / Mathf.Max(0.05f, tq > xQuad ? dropTime : riseTime));
            if (xQuad < 0.5f) limbBridge = false;
        }

        void StartFlip(int dir)
        {
            if (!OnFloor || xQuad < 0.99f) return;
            flipping = true; flipT = 0f; flipDir = dir; Flips++;
            limbBridge = dir > 0;
            flipSign = Random.value < 0.5f ? -1f : 1f;
            nextFlipOk = Time.time + flipTime + 1.2f;
            // a short hop: every contact lets go and reaches for where it lands in the new posture
            float t = Time.time;
            for (int i = 0; i < 4; i++)
            {
                if (limb[i].a == null || !limb[i].down) continue;
                ref Limb L = ref limb[i];
                L.from = LimbPos(i, t); L.fromN = L.swinging ? L.n : L.n;
                L.swinging = true; L.forced = true; L.early = false; L.swingStart = t; L.swingDur = flipTime * 0.95f; L.lift = 0.45f;
            }
        }

        void ComposeTorso(float t, float dt, float moving, float roar, float breathe, float shake, float poseGround, float cyclePhase)
        {
            float xs = Mathf.SmoothStep(0f, 1f, xQuad);
            Torso T;
            if (xs <= 0.0005f) T = UprightTorso(moving, roar, breathe, shake, poseGround, cyclePhase, dt);
            else if (xs >= 0.9995f) T = LowTorso(t, moving, breathe, cyclePhase);
            else
            {
                var a = UprightTorso(moving, roar, breathe, shake, poseGround, cyclePhase, dt);
                var b = LowTorso(t, moving, breathe, cyclePhase);
                T.hipPos = Vector3.Lerp(a.hipPos, b.hipPos, xs);
                // dropping forward, the hips lag a little behind the chest: it pours itself down, chest first
                float xh = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(xQuad * 1.25f - 0.25f));
                T.hips = Quaternion.Slerp(a.hips, b.hips, xh);
                T.spine = Quaternion.Slerp(a.spine, b.spine, xs);
                T.chest = Quaternion.Slerp(a.chest, b.chest, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(xQuad * 1.25f)));
            }
            hips.SetPositionAndRotation(T.hipPos, T.hips);
            spine.rotation = T.spine;
            chest.rotation = T.chest;
        }

        // ------------------------------------------------------------------ upright (the prowl, the poses)
        Torso UprightTorso(float moving, float roar, float breathe, float shake, float poseGround, float cyclePhase, float dt)
        {
            bool running = gait == Gait.Run || gait == Gait.Sprint;
            float bob = moving * (running ? Mathf.Abs(Mathf.Sin(cyclePhase * Mathf.PI * 2f)) * 0.07f : -Mathf.Abs(Mathf.Cos(cyclePhase * Mathf.PI * 2f)) * 0.05f);
            float hipY = hipHeight * (1f - crouch * 0.62f) + bob - skid * 0.12f - stumble * 0.15f - landing * 0.25f;
            float pitchFwd = 8f * runBlend + 14f * sprintBlend + 10f * stalkBlend + 22f * poseGround + 18f * dormant + stumble * 18f - skid * 14f;
            Torso T;
            T.hipPos = Fp + Fr * new Vector3(0f, hipY, -skid * 0.15f);
            T.hips = Fr * E(pitchFwd, Mathf.Sin(cyclePhase * Mathf.PI * 2f) * 7f * moving, turnLean * 9f);
            float spinePitch = 12f + 14f * runBlend + 26f * sprintBlend + 22f * stalkBlend + 10f * searchBlend + 18f * reachBlend + 38f * poseGround + 16f * lean + 52f * dormant
                             + breathe - 26f * roar - 10f * skid + 20f * stumble - 8f * found;
            T.spine = T.hips * E(spinePitch, 0f, -turnLean * 6f);
            // listening, the head goes to the sound at once; the chest follows it late and only part of the way
            float soundYaw = 0f;
            if (listenBlend > 0.01f && listenDir.sqrMagnitude > 0.01f) soundYaw = Mathf.Clamp(Vector3.SignedAngle(Fw, listenDir, Up), -120f, 120f);
            chestTurn = Mathf.MoveTowardsAngle(chestTurn, soundYaw * 0.3f * listenBlend, dt * 14f);
            float chestYaw = Mathf.Sin(cyclePhase * Mathf.PI * 2f) * (4f + 6f * runBlend) * moving + chestTurn;
            T.chest = T.spine * E(8f + 6f * runBlend + 10f * sprintBlend + breathe * 0.5f - 12f * roar + shake * 0.3f + 12f * dormant + 8f * lean, chestYaw, -turnLean * 4f);
            return T;
        }

        // ------------------------------------------------------------------ on all fours / the bridge / rolling between
        Torso LowTorso(float t, float moving, float breathe, float ph)
        {
            Vector3 u = Up, f = Fw, r = Rt;
            float g = gallop;
            float low = Mathf.Max(stalkBlend, searchBlend * 0.5f);
            float tau = Mathf.PI * 2f;

            // ---- belly down
            // gallop: the spine gathers (flexes) as the hind feet come under, and stretches out as the fores reach
            float flex = g * Mathf.Sin((ph - 0.12f) * tau);
            // crawl: a slow sideways snaking, the hips and the shoulders swinging against each other
            float snake = (1f - g) * Mathf.Sin(ph * tau) * moving;
            float hq = Mathf.Lerp(quadCrawlHip, quadGallopHip, g) - low * 0.2f - landing * 0.35f - skid * 0.12f
                     + g * 0.08f * Mathf.Sin((ph + 0.1f) * tau) * moving + (1f - g) * 0.025f * Mathf.Sin(ph * tau * 2f) * moving;
            float aQ = Mathf.Lerp(8f, 16f, g) - low * 6f + breathe * 0.25f;
            Vector3 dirQ = (f * Mathf.Cos(aQ * Mathf.Deg2Rad) + u * Mathf.Sin(aQ * Mathf.Deg2Rad));
            dirQ = Quaternion.AngleAxis(snake * 9f + turnLean * 6f, u) * dirQ;
            Vector3 bellyQ = Vector3.ProjectOnPlane(-u, dirQ).normalized;

            // ---- belly up
            float aB = 7f + breathe * 0.4f;
            Vector3 dirB = f * Mathf.Cos(aB * Mathf.Deg2Rad) + u * Mathf.Sin(aB * Mathf.Deg2Rad);
            float hb = bridgeHip + 0.035f * Mathf.Sin(ph * tau * 2f) * moving - landing * 0.25f;

            // ---- between: roll about the spine (one way or the other), the hips thrown up in the hop
            float bf = bFlip;
            Vector3 dir = Vector3.Slerp(dirQ, dirB, bf).normalized;
            Vector3 belly = Quaternion.AngleAxis(180f * bf * flipSign, dir) * Vector3.ProjectOnPlane(bellyQ, dir).normalized;
            float hop = flipping ? Mathf.Sin(Mathf.Clamp01(flipT) * Mathf.PI) * 0.5f : 0f;
            float h = Mathf.Lerp(hq, hb, bf) + hop;

            Torso T;
            T.hipPos = Fp + u * h - f * Mathf.Lerp(0.38f, 0.3f, bf) + r * snake * 0.05f;
            T.hips = Quaternion.AngleAxis(-turnLean * 10f * (1f - bf), dir) * Quaternion.LookRotation(belly, dir);
            // the back: gathered and stretched with the bound; snaking the other way at the shoulders; arched in the bridge
            float spinePitch = flex * gallopFlex * 0.5f + low * 4f - bf * 6f;
            T.spine = T.hips * E(spinePitch, -snake * 8f, 0f);
            float chestPitch = flex * gallopFlex * 0.6f - Mathf.Lerp(7f, 10f, g) * (1f - bf) - bf * 9f + breathe * 0.3f;
            T.chest = T.spine * E(chestPitch, -snake * 9f, 0f);
            return T;
        }
    }
}
