using UnityEngine;
using Vanth.Citadel;
using Vanth.Health;
using Vanth.TheDouble;

namespace Vanth.Facility
{
    /// <summary>
    /// Something the player works for as long as the key is held: a chain, a valve wheel, a clamp's screw. It keeps what was done when it is let go. The Double has no grip
    /// for these, it only knows levers and cranks.
    /// </summary>
    public abstract class HandWork : Interactable
    {
        [SerializeField] protected string verb = "pla.wheel"; public override string Verb => verb;
        public bool Worked { get; private set; }
        /// <summary>For tests: as if the key were held here.</summary>
        public bool Simulate { get; set; }
        static Interactor eyes; static DoubleTool tool;
        public override bool CanInteract(Vector3 eye) => !Worked && Usable; protected virtual bool Usable => true;
        public override void Interact() { Worked = true; if (!tool) tool = FindAnyObjectByType<DoubleTool>(); if (tool && tool.isActiveAndEnabled && tool.Showing) DoubleHud.Say("pla.nogrip"); Begin(); }
        protected virtual void Begin() { } protected virtual void End() { } protected abstract void Work(float dt, bool on);
        protected override void OnDisable() { base.OnDisable(); if (Worked) { Worked = false; End(); } }
        bool Near() { if (!eyes) eyes = FindAnyObjectByType<Interactor>(); if (!eyes || !eyes.cam) return false; var c = eyes.cam.transform; var d = FocusPoint - c.position; return d.magnitude < reach + 0.35f && Vector3.Angle(c.forward, d) < 58f; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; if (Simulate && !Worked && Usable) { Worked = true; Begin(); } if (Worked && !Simulate && (!HoldKey.Down || !Near()) || Worked && !Usable) { Worked = false; End(); } Work(dt, Worked); if (Worked) PlantStage.Busy();
        }
    }
}
