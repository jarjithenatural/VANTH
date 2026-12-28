using System.Collections;
using Parkour.Player;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.District
{
    /// <summary>
    /// The slide in the yard: use the ladder, sit down at the top and go. The player is moved from outside, as on the station's ladder, so
    /// the movement controller knows nothing of it; the view stays free all the way.
    /// </summary>
    public class PlaygroundSlide : Interactable
    {
        [Tooltip("Before the ladder, half way up, on the edge, on the platform.")] public Vector3[] up = new Vector3[0];
        [Tooltip("The chute from its top to its end, then the ground after it.")] public Vector3[] down = new Vector3[0];
        [Tooltip("Metres per second on the ladder.")] public float climb = 1.9f;
        [Tooltip("Friction of clothes on the sheet.")] public float friction = 0.17f;
        [Tooltip("Height of the eyes above the sheet when sitting.")] public float sit = 0.72f;
        public static bool Riding { get; private set; }
        /// <summary>For tests: rides taken to the end, fastest speed of the last one.</summary>
        public int Rides { get; private set; } public float Fastest { get; private set; }
        AudioSource rub;

        public override string Verb => "act.slide";
        public override bool CanInteract(Vector3 eye) => !Riding && up.Length > 1 && down.Length > 2 && eye.y > up[0].y && eye.y < up[0].y + 2.4f;
        public override void Interact() { var p = FindAnyObjectByType<PlayerMovement>(); if (!Riding && p) StartCoroutine(Go(p)); }
        protected override void OnDisable() { base.OnDisable(); Riding = false; if (rub) Destroy(rub.gameObject); }

        IEnumerator Go(PlayerMovement player)
        {
            Riding = true; player.enabled = false; float eye = player.EyeHeight, low = 0f; Vector3 at = player.SimulatedPosition; float rung = 0f; bool Gone() => !player || (player.transform.position - Feet(at, low)).sqrMagnitude > 0.3f; Vector3 Feet(Vector3 v, float l) => v - Vector3.up * (l * (eye - sit));
            foreach (var to in up)
                while (player && (to - at).sqrMagnitude > 1e-5f)
                {
                    if (Gone()) { Let(player); yield break; } var next = Vector3.MoveTowards(at, to, climb * Time.deltaTime); rung += Mathf.Abs(next.y - at.y); at = next; player.transform.position = at;
                    if (rung > 0.28f) { rung = 0f; CitadelSfx.At(CitadelSfx.Clank(), at, 0.06f, 1.5f, 16f, Random.Range(1.7f, 2.0f)); } yield return null;
                }
            // sits down and turns to the chute
            var way = down[down.Length - 1] - down[0]; way.y = 0f; float yaw = Quaternion.LookRotation(way).eulerAngles.y; Vector3 from = at;
            for (float t = 0f; t < 1f;)
            {
                if (Gone()) { Let(player); yield break; } t = Mathf.Min(1f, t + Time.deltaTime / 0.6f); low = Mathf.SmoothStep(0f, 1f, t); at = Vector3.Lerp(from, down[0], low); player.transform.position = Feet(at, low);
                float a = Mathf.DeltaAngle(player.transform.eulerAngles.y, yaw); player.transform.rotation = Quaternion.Euler(0f, player.transform.eulerAngles.y + a * (1f - Mathf.Exp(-7f * Time.deltaTime)), 0f); yield return null;
            }
            rub = new GameObject("Chute").AddComponent<AudioSource>(); rub.clip = DistrictSfx.Chute(); rub.loop = true; rub.spatialBlend = 1f; rub.minDistance = 1.5f; rub.maxDistance = 30f; rub.dopplerLevel = 0f; rub.volume = 0f; rub.Play(); Fastest = 0f;
            float speed = 0.8f; int end = down.Length - 2;           // the last leg is getting up on the ground
            for (int i = 0; i < end;)
            {
                if (Gone()) { Let(player); yield break; } var leg = down[i + 1] - at; float left = leg.magnitude; if (left < 1e-4f) { i++; continue; } var dir = leg / left; float slope = -dir.y; speed = Mathf.Clamp(speed + (9.81f * (slope - friction * Mathf.Sqrt(Mathf.Max(0f, 1f - slope * slope)))) * Time.deltaTime, 0.9f, 7f); Fastest = Mathf.Max(Fastest, speed);
                float step = speed * Time.deltaTime; if (step >= left) { at = down[i + 1]; i++; } else at += dir * step; player.transform.position = Feet(at, 1f); rub.transform.position = at; rub.volume = Mathf.Clamp01(speed / 5f) * 0.5f; rub.pitch = 0.75f + speed * 0.09f; yield return null;
            }
            // feet on the ground, up again, with what is left of the speed
            from = at; var goal = down[down.Length - 1]; float need = Mathf.Clamp(Vector3.Distance(from, goal) / Mathf.Max(1.2f, speed), 0.25f, 0.6f);
            for (float t = 0f; t < 1f;) { if (Gone()) { Let(player); yield break; } t = Mathf.Min(1f, t + Time.deltaTime / need); low = 1f - Mathf.SmoothStep(0f, 1f, t); at = Vector3.Lerp(from, goal, t); player.transform.position = Feet(at, low); if (rub) rub.volume *= Mathf.Exp(-14f * Time.deltaTime); yield return null; }
            Rides++; if (player) { player.enabled = true; player.Teleport(goal, player.transform.rotation); } Let(null);
        }
        void Let(PlayerMovement player) { if (player) player.enabled = true; Riding = false; if (rub) Destroy(rub.gameObject); }
    }
}
