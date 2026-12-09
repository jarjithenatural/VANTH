using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LANTERN WELL, behind the seal of the Light Relay: a shaft of galleries one above another. The light the
    /// relay restored comes through the seal into a conduit and has to be carried up, panel to panel, to a door at
    /// the top. The same light as the relay (RelayOptics): it reflects up and down as well as round, damaged panels
    /// split it, let it slip, let it through; lenses and lumen stone wake the architecture (LightStructure).
    /// Nothing here can be lost for good: every panel turns and every carriage slides back, what is set for good
    /// stays set, and what holds only while lit can always be lit again from below. Progress is saved as it happens.
    /// </summary>
    public class LightWell : MonoBehaviour
    {
        public LightRelay relay;
        public RelaySource conduit;
        public RelayMirror[] mirrors = new RelayMirror[0];
        public RelayObstruction[] carriages = new RelayObstruction[0];
        public RelayReceiver[] rings = new RelayReceiver[0];
        public RelayLumen[] lumens = new RelayLumen[0];
        public LightStructure[] structures = new LightStructure[0];
        [Tooltip("The door at the top. When it is set, the well is done.")]
        public MechanismStructure exitDoor;
        public LineRenderer beam;
        public Bounds hall;
        public float maxLength = 160f;
        [ColorUsage(false, true)] public Color hitLightColor = new Color(0.9f, 0.94f, 1f, 1f);

        public bool Done { get; private set; }
        public bool LightOn => conduit != null && conduit.On;
        public bool InHall(Vector3 p) => hall.Contains(p);
        public RelayOptics.Scene Optics => optics;

        readonly RelayOptics.Scene optics = new RelayOptics.Scene();
        RelayOptics.Painter painter;
        bool restoring;

        void Awake()
        {
            painter = new RelayOptics.Painter(transform, beam, hitLightColor) { maxGlows = 10 };
            optics.maxBounces = 14; optics.maxRays = 10;
        }

        void Start()
        {
            foreach (var m in mirrors) if (m) m.Turned += Save;
            foreach (var c in carriages) if (c) c.Shifted += Save;
            foreach (var s in structures) if (s && s.hold == LightStructure.Hold.Once) s.Woke += Save;
            if (exitDoor) exitDoor.Woke += () => { Done = true; CitadelSave.Add(CitadelSave.Flag.WellDone); Save(); };
            Restore();
        }

        // ------------------------------------------------------------------ saving
        void Save()
        {
            if (restoring) return;
            var s = new System.Text.StringBuilder();
            for (int i = 0; i < mirrors.Length; i++) { if (i > 0) s.Append(','); s.Append(mirrors[i] ? mirrors[i].Index : 0); }
            s.Append(';');
            for (int i = 0; i < carriages.Length; i++) { if (i > 0) s.Append(','); s.Append(carriages[i] && carriages[i].Moved ? 1 : 0); }
            s.Append(';');
            for (int i = 0; i < structures.Length; i++) { if (i > 0) s.Append(','); s.Append(structures[i] && structures[i].Latched ? 1 : 0); }
            CitadelSave.WellState = s.ToString();
        }

        void Restore()
        {
            restoring = true;
            string state = CitadelSave.WellState;
            if (!string.IsNullOrEmpty(state))
            {
                var parts = state.Split(';');
                var m = parts[0].Split(',');
                for (int i = 0; i < mirrors.Length && i < m.Length; i++) if (mirrors[i] && int.TryParse(m[i], out int v)) mirrors[i].SetIndexInstant(v);
                if (parts.Length > 1)
                {
                    var c = parts[1].Split(',');
                    for (int i = 0; i < carriages.Length && i < c.Length; i++) if (carriages[i]) carriages[i].SetMovedInstant(c[i] == "1");
                }
                if (parts.Length > 2)
                {
                    var l = parts[2].Split(',');
                    for (int i = 0; i < structures.Length && i < l.Length; i++) if (structures[i] && l[i] == "1") structures[i].SetLatchedInstant();
                }
            }
            if (CitadelSave.Has(CitadelSave.Flag.WellDone)) { Done = true; if (exitDoor) exitDoor.SetLatchedInstant(); }
            if (CitadelSave.Has(CitadelSave.Flag.RelayDone) && conduit) conduit.SetOnInstant();
            restoring = false;
        }

        // ------------------------------------------------------------------ the light
        void Update()
        {
            // The conduit wakes as the seal goes down: the restored light comes through.
            if (conduit != null && !conduit.On && relay != null && relay.seal != null && relay.seal.IsOpen) conduit.Kindle();
        }

        void LateUpdate()
        {
            Trace();
            for (int i = 0; i < rings.Length; i++) if (rings[i]) rings[i].Report(optics.states[i]);
        }

        public void Trace()
        {
            optics.receivers = rings; optics.lumens = lumens; optics.maxLength = maxLength;
            optics.Begin();
            float level = conduit != null ? conduit.Level : 0f;
            if (conduit == null || conduit.emitter == null || !conduit.On || level <= 0.001f) { painter?.Hide(); return; }
            RelayOptics.Shine(optics, conduit.emitter.position, conduit.emitter.forward, 1f);
            painter?.Draw(optics, level);
        }

        /// <summary>Testing: set every part at once (notches, carriages) and trace.</summary>
        public void Arrange(int[] notches, bool[] slid)
        {
            for (int i = 0; i < mirrors.Length && i < notches.Length; i++) if (mirrors[i] && notches[i] >= 0) mirrors[i].SetIndexInstant(notches[i]);
            for (int i = 0; i < carriages.Length && slid != null && i < slid.Length; i++) if (carriages[i]) carriages[i].SetMovedInstant(slid[i]);
            Physics.SyncTransforms();
        }
    }
}
