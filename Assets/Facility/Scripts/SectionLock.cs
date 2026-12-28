using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>
    /// A lock: a small room with two doors, and one of them is always shut. Behind the far door lies the next section, a scene that is loaded while the player stands between the doors.
    /// Space of this object: the middle of the floor, z points out of the section it belongs to. "Near" is the door to that section.
    /// </summary>
    public class SectionLock : MonoBehaviour
    {
        public string letter; [Tooltip("Path of the scene behind the far door. Empty: nothing is connected.")] public string next; [Tooltip("The far door leads on inside this scene.")] public bool passage;
        public Transform nearLeaf, farLeaf; [Tooltip("Metres, along x.")] public float slide = 1.5f; public float half = 1.6f, wide = 1.1f; public Renderer signal; public AudioClip runs, shuts;
        public float Near { get; private set; } public float Far { get; private set; } public bool Busy { get; private set; }
        Vector3 nearHome, farHome; PlayerMovement player; MaterialPropertyBlock block; static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        void Awake() { nearHome = nearLeaf.localPosition; farHome = farLeaf.localPosition; block = new MaterialPropertyBlock(); Signal(); }
        PlayerMovement Player => player ? player : player = FindAnyObjectByType<PlayerMovement>();
        Vector3 Here(Vector3 p) => transform.InverseTransformPoint(p);
        /// <summary>The player stands between the doors and clear of both.</summary>
        public bool Inside(float clear = 0.45f) { if (!Player) return false; var p = Here(Player.transform.position); return Mathf.Abs(p.x) < wide && Mathf.Abs(p.z) < half - clear && p.y > -0.5f && p.y < 2f; }
        bool InDoor(bool far) { if (!Player) return false; var p = Here(Player.transform.position); return Mathf.Abs(p.x) < 1.2f && Mathf.Abs(p.z - (far ? half : -half)) < 0.52f && p.y > -0.5f && p.y < 2.2f; }
        public bool Leads(bool far) => !far || passage || !string.IsNullOrEmpty(next);
        /// <summary>Can this door be opened now?</summary>
        public bool Can(bool far) => !Busy && (far ? Far : Near) <= 0f && Leads(far) && (!far || passage || Inside());
        public void Use(bool far) { if (Can(far)) StartCoroutine(far && !passage ? Go() : Open(far)); }
        /// <summary>First the other door shuts, then this one opens.</summary>
        public IEnumerator Open(bool far) { Busy = true; yield return Move(!far, 0f); yield return Move(far, 1f); Busy = false; }
        IEnumerator Go() { Busy = true; yield return Move(false, 0f); if (Inside(0.3f)) SectionRide.Begin(this); else Busy = false; }
        IEnumerator Move(bool far, float to)
        {
            if (Mathf.Approximately(far ? Far : Near, to)) yield break; var leaf = far ? farLeaf : nearLeaf; if (to <= 0f) while (InDoor(far)) yield return null; if (runs) ThresholdSfx.At(runs, leaf.position + Vector3.up, 0.45f, 1.6f, 30f, 1f);
            while (true) { float v = far ? Far : Near; if (to <= 0f && InDoor(far)) { yield return null; continue; } v = Mathf.MoveTowards(v, to, Time.deltaTime / 0.95f); if (far) Far = v; else Near = v; leaf.localPosition = (far ? farHome : nearHome) + Vector3.right * (slide * Mathf.SmoothStep(0f, 1f, v)); if (Mathf.Approximately(v, to)) break; yield return null; }
            if (to <= 0f && shuts) ThresholdSfx.At(shuts, leaf.position + Vector3.up, 0.5f, 1.6f, 30f, 1f); Signal();
        }
        void Signal() { if (!signal) return; signal.GetPropertyBlock(block); block.SetColor(Emission, Near > 0f || Far > 0f ? new Color(0.25f, 2.2f, 0.7f) : new Color(2.6f, 0.22f, 0.12f)); signal.SetPropertyBlock(block); }
        /// <summary>Nobody near an open door: it shuts by itself.</summary>
        void Update() { if (Busy || Near <= 0f && Far <= 0f || !Player) return; if (Here(Player.transform.position).magnitude > 6f) StartCoroutine(Rest()); }
        IEnumerator Rest() { Busy = true; yield return Move(false, 0f); yield return Move(true, 0f); Busy = false; }
    }
}
