using System;
using System.Collections.Generic;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Health;

namespace Vanth.TheDouble
{
    /// <summary>
    /// A handle that works only as long as a hand is on it. The player uses it like everything else in the game (look at it, hold the key);
    /// the Double uses the very same handle and can do no more with it than the player.
    /// </summary>
    public abstract class Workable : Interactable, IWorkable
    {
        public static readonly List<Workable> Each = new List<Workable>();
        /// <summary>The player has taken a handle (true) or let go of it (false). This is what the Double learns from.</summary>
        public static event Action<Workable, bool> Shown;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Each.Clear(); Shown = null; }

        [SerializeField] string kind = "lever"; [SerializeField] Transform grip;
        public string Kind => kind; public Transform Grip => grip; public Vector3 Rest { get; private set; } public Vector3 Out => transform.forward;
        public bool ByPlayer { get; private set; } public bool ByDouble { get; private set; } public bool Worked => ByPlayer || ByDouble;
        /// <summary>How many times as fast as a person it is worked at this moment. 1, except for the Double in overdrive.</summary>
        public float Pace => ByDouble ? pace : 1f; float pace = 1f; public void Drive(float times) => pace = Mathf.Max(1f, times);
        static Interactor eyes;

        public void Set(string k, Transform g) { kind = k; grip = g; }
        protected virtual void Awake() { Rest = grip ? grip.position : transform.position; }
        protected override void OnEnable() { base.OnEnable(); if (!Each.Contains(this)) Each.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Each.Remove(this); Leave(Hand.Player); Leave(Hand.Double); }
        public override bool CanInteract(Vector3 eye) => !ByPlayer;
        public override void Interact() => Take(Hand.Player);
        public void Take(Hand who) { if (who == Hand.Double) { ByDouble = true; return; } if (ByPlayer) return; ByPlayer = true; Shown?.Invoke(this, true); }
        public void Leave(Hand who) { if (who == Hand.Double) { ByDouble = false; pace = 1f; return; } if (!ByPlayer) return; ByPlayer = false; Shown?.Invoke(this, false); }

        /// <summary>The player is still close enough and still looks this way.</summary>
        bool Near()
        {
            if (!eyes) eyes = FindAnyObjectByType<Interactor>(); if (!eyes || !eyes.cam) return false; var c = eyes.cam.transform; var d = FocusPoint - c.position; return d.magnitude < reach + 0.35f && Vector3.Angle(c.forward, d) < 58f;
        }
        void Update() { float dt = Time.deltaTime; if (dt <= 0f) return; if (ByPlayer && (!HoldKey.Down || !Near())) Leave(Hand.Player); Work(dt); }
        protected abstract void Work(float dt);
    }
}
