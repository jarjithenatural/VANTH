using UnityEngine;
using UnityEngine.Audio;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The speed regulator of one machine: a handle in a slotted plate. Hold the key and look left or right, and the hand drags it along,
    /// heavily, from click to click. A short press moves it one click towards the side of the handle that is looked at. It stays where it is left.
    /// </summary>
    public class Regulator : Interactable
    {
        public Transform handle;
        [Tooltip("How far it swings to each side (degrees), and how long the handle is (metres).")] public float swing = 32f, length = 0.34f;
        [Range(0f, 1f)] public float value = 0.5f;
        [Tooltip("Clicks from end to end.")] public int notches = 24;
        [Tooltip("How fast it can be dragged (share of its way per second).")] public float speed = 0.5f;
        public AudioClip[] clicks = new AudioClip[0];
        public AudioMixerGroup output;
        [System.NonSerialized] public bool locked;
        public bool Held { get; private set; }
        /// <summary>For tests: the key is held down.</summary>
        public static bool SimulateHold;

        Transform eye; float since, moved, heard; int notch;

        public override string Verb => "act.adjust";
        public override bool CanInteract(Vector3 from) => !locked;
        // The eyes of the player who is playing, found anew at every grip: the station also holds a preview player, switched off, whose eyes must never be taken.
        public override void Interact() { var it = FindAnyObjectByType<Interactor>(FindObjectsInactive.Exclude); if (locked || !it) return; eye = it.transform; Held = true; since = Time.time; moved = 0f; }

        void Start() { notch = Mathf.RoundToInt(value * notches); Show(); }
        public void Set(float v) { value = Mathf.Clamp01(v); notch = Mathf.RoundToInt(value * notches); Show(); }

        /// <summary>Where on the way of the handle the player looks: 0 left end, 1 right end.</summary>
        float Aim()
        {
            Vector3 o = transform.InverseTransformPoint(eye.position), d = transform.InverseTransformDirection(eye.forward), knob = handle.localPosition + Vector3.up * length;      // the plate faces local -z
            if (d.z < 0.05f) return value; float x = o.x + d.x * (knob.z - o.z) / d.z - handle.localPosition.x; return Mathf.Clamp01(0.5f + x / (2f * length * Mathf.Sin(swing * Mathf.Deg2Rad)));
        }

        void Update()
        {
            if (!Held) return; if (!eye) { Held = false; return; }
            bool down = Down() && !locked && (eye.position - FocusPoint).magnitude < reach + 0.7f; float aim = Aim();
            if (!down)
            {
                Held = false; if (!locked && Time.time - since < 0.25f && moved < 0.6f / notches) Move(Mathf.Clamp01((notch + (aim >= value ? 1 : -1)) / (float)notches));
                return;
            }
            if (Time.time - since < 0.12f) return;      // a short press is a click, not a drag
            float to = Mathf.MoveTowards(value, aim, speed * Time.deltaTime); moved += Mathf.Abs(to - value); Move(to);
        }

        void Move(float v)
        {
            value = v; int n = Mathf.RoundToInt(value * notches);
            if (n != notch)
            {
                notch = n; if (clicks.Length > 0 && Time.time - heard > 0.03f) { heard = Time.time; var s = ThresholdSfx.At(clicks[Random.Range(0, clicks.Length)], FocusPoint, 0.5f, 1.2f, 18f, Random.Range(0.94f, 1.06f)); if (s) s.outputAudioMixerGroup = output; }
            }
            Show();
        }

        void Show() { if (handle) handle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(swing, -swing, value)); }      // seen from the front: right is more

        static bool Down()
        {
            if (SimulateHold) return true;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
            return kb != null && kb.eKey.isPressed || mouse != null && mouse.leftButton.isPressed || pad != null && pad.buttonWest.isPressed;
#else
            return Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
#endif
        }
    }
}
