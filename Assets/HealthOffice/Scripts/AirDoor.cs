using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.PostArtifact;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>
    /// A sealed door between two wings. It opens when both sides are equal; if not, the air presses it into its frame and it only groans.
    /// Each side has a lever and a gauge with two needles: black for this side, red for the other one. Needles together: it opens.
    /// It falls shut when the two sides become unequal, but never on somebody.
    /// </summary>
    public class AirDoor : MonoBehaviour
    {
        [Tooltip("Wings on the two sides (0 = A). Side A is the one the first lever stands on.")] public int a; public int b;
        public Transform leaf; [Tooltip("How far the leaf goes up (metres).")] public float travel = 2.22f; public float openSeconds = 2.6f;
        public ThrowLever[] levers = new ThrowLever[2];
        [Tooltip("For each side: this side's needle, the other side's needle.")] public Transform[] needles = new Transform[4];
        public AudioClip lift, slam, refuse;
        public float Open { get; private set; }
        public bool IsOpen => Open > 0.98f;
        public int Refusals { get; private set; }
        public int Slams { get; private set; }
        bool wanted, moving; float shiver; Vector3 rest; Transform player; float look; readonly float[] shown = new float[4];
        Vector3 Middle => transform.position + Vector3.up * 1.1f;

        void Awake() { rest = leaf.localPosition; }
        void Start()
        {
            for (int i = 0; i < 2; i++) { int side = i; levers[i].Ready = () => Ready(side); levers[i].Thrown += _ => { if (!wanted) StartCoroutine(Go(true)); }; levers[i].Refused += () => { Refusals++; shiver = 1f; StartCoroutine(Groan());  }; }
            for (int i = 0; i < 4; i++) shown[i] = Want(i); if (AirSystem.Instance) AirSystem.Instance.Died += Free;
        }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Died -= Free; }
       
        bool Ready(int side) { return AirSystem.Instance && AirSystem.Instance.Equal(a, b); }
        void Free() { StartCoroutine(Late()); IEnumerator Late() { yield return new WaitForSeconds(4f + Vector3.Distance(transform.position, Player()) * 0.05f); if (!wanted) yield return Go(true); } }

        Vector3 Player() { if (!player && Time.unscaledTime > look) { look = Time.unscaledTime + 0.4f; var p = FindAnyObjectByType<Parkour.Player.PlayerMovement>(); if (p) player = p.transform; } return player ? player.position : Vector3.one * 9999f; }
        bool InTheWay() { var d = transform.InverseTransformPoint(Player()); return Mathf.Abs(d.x) < 1.25f && Mathf.Abs(d.z) < 1.2f; }

        IEnumerator Groan()
        {
            ThresholdSfx.At(refuse, Middle, 0.9f, 2.2f, 45f, Random.Range(0.96f, 1.04f)); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { leaf.localPosition = rest + Vector3.up * (travel * Open) + new Vector3(Mathf.Sin(t * 90f), 0f, Mathf.Sin(t * 71f)) * (0.0016f * (1f - t)); yield return null; }
            leaf.localPosition = rest + Vector3.up * (travel * Open);
        }
        IEnumerator Go(bool open)
        {
            wanted = open; if (moving) yield break; moving = true;
            while (true)
            {
                float to = wanted ? 1f : 0f; if (Mathf.Approximately(Open, to)) break; bool up = wanted;
                if (!up) { while (InTheWay() && !wanted) yield return null; if (wanted) continue; }
                ThresholdSfx.At(up ? lift : slam, Middle, up ? 0.85f : 1f, up ? 2.2f : 3.5f, up ? 45f : 90f, Random.Range(0.97f, 1.03f)); if (!up) Slams++;
                float from = Open, seconds = up ? openSeconds : 0.42f; for (float t = 0f; t < 1f && wanted == up;) { t += Time.deltaTime / seconds; float k = Mathf.Clamp01(t); k = up ? k * k * (3f - 2f * k) : k * k; Show(Mathf.Lerp(from, to, k)); yield return null; }
            }
            moving = false;
        }
        void Show(float k) { Open = k; leaf.localPosition = rest + Vector3.up * (travel * k); }
        /// <summary>For tests and for coming back to a checkpoint.</summary>
        public void SetInstant(bool open) { StopAllCoroutines(); moving = false; wanted = open; Show(open ? 1f : 0f); }

        float Want(int i) { var s = AirSystem.Instance; if (!s) return 0f; bool sideA = i < 2, own = i % 2 == 0; return s.Level(sideA == own ? a : b); }
        void Update()
        {
            float dt = Time.deltaTime; var s = AirSystem.Instance; if (dt <= 0f || !s) return;
            if (s.Blower && wanted && !s.Equal(a, b)) StartCoroutine(Go(false));
            shiver = Mathf.MoveTowards(shiver, 0f, dt / 0.9f); if ((Player() - transform.position).sqrMagnitude > 200f) { for (int i = 0; i < 4; i++) shown[i] = Want(i); return; }
            for (int i = 0; i < 4; i++) { shown[i] = Mathf.Lerp(shown[i], Want(i), 1f - Mathf.Exp(-dt * 5f)); if (needles[i]) needles[i].localRotation = Quaternion.Euler(0f, 0f, -(Mathf.Lerp(-104f, 98f, shown[i]) + (i % 2) * 5f + Mathf.Sin(Time.time * 23f + i) * 0.5f * shown[i] + Mathf.Sin(Time.time * 60f) * 5f * shiver)); }
        }
    }
}
