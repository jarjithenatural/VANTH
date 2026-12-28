using UnityEngine;
using UnityEngine.InputSystem;
using Vanth.Carry;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.Health
{
    /// <summary>
    /// The folded plan in the hand. Right mouse button unfolds it before the eyes. The player marks it in pencil: rooms they have been in, and places
    /// where there is no way through. It does not show where they stand and it solves nothing.
    /// </summary>
    public class PlanHeld : HeldItem
    {
        const int Panels = 4;
        [Header("Before the eyes")] public Vector3 readAt = new Vector3(0f, -0.006f, 0.27f); public Vector3 readTurn = new Vector3(3f, 0f, 0f); public float openTime = 0.55f;
        [Tooltip("The sheet: folded like a street map, four panels side by side. Its mesh is made here.")] public MeshFilter sheet; public Vector2 size = new Vector2(0.40f, 0.2105f);
        [Tooltip("One tick for each room, in the order of HealthStage.rooms. Hidden until the player has been there.")] public Renderer[] ticks = new Renderer[0];
        [Tooltip("Crosses, and what must have been seen for each.")] public Renderer[] crosses = new Renderer[0]; public string[] seen = new string[0];
        public AudioClip unfold, fold;
        public static bool SimulateOpen; public bool Open { get; private set; }
        float near, told, drawn = -1f; GUIStyle small; float styledFor = -1f; Mesh mesh; readonly Vector3[] v = new Vector3[Panels * 4], n = new Vector3[Panels * 4]; bool marked;

        protected override void OnEnable() { base.OnEnable(); near = 0f; Open = false; drawn = -1f; Fold(0f); Marks(false); }
        void Marks(bool on)
        {
            marked = on; var s = HealthStage.Instance; for (int i = 0; i < ticks.Length; i++) if (ticks[i]) ticks[i].enabled = on && s && i < s.rooms.Length && HealthSave.Did("room." + s.rooms[i].name); for (int i = 0; i < crosses.Length; i++) if (crosses[i]) crosses[i].enabled = on && HealthSave.Did(seen[i]);
        }
        /// 0: a packet as wide as one panel. 1: a flat sheet.
        void Fold(float k)
        {
            if (Mathf.Approximately(k, drawn) || !sheet) return; drawn = k;
            if (!mesh) { mesh = new Mesh { name = "Plan" }; mesh.MarkDynamic(); var uv = new Vector2[v.Length]; var t = new int[Panels * 6]; for (int i = 0; i < Panels; i++) { int a = i * 4; uv[a] = new Vector2(i / (float)Panels, 0); uv[a + 1] = new Vector2(i / (float)Panels, 1); uv[a + 2] = new Vector2((i + 1) / (float)Panels, 1); uv[a + 3] = new Vector2((i + 1) / (float)Panels, 0); int q = i * 6; t[q] = a; t[q + 1] = a + 1; t[q + 2] = a + 2; t[q + 3] = a; t[q + 4] = a + 2; t[q + 5] = a + 3; } mesh.vertices = v; mesh.uv = uv; mesh.triangles = t; sheet.sharedMesh = mesh; }
            float angle = (1f - k) * 87.5f * Mathf.Deg2Rad, w = size.x / Panels, dx = Mathf.Cos(angle) * w, dz = Mathf.Sin(angle) * w, x = -dx * Panels * 0.5f, h = size.y * 0.5f;
            for (int i = 0; i < Panels; i++) { float z0 = (i & 1) == 0 ? 0f : -dz, z1 = (i & 1) == 0 ? -dz : 0f; int a = i * 4; v[a] = new Vector3(x, -h, z0); v[a + 1] = new Vector3(x, h, z0); v[a + 2] = new Vector3(x + dx, h, z1); v[a + 3] = new Vector3(x + dx, -h, z1); var m = Vector3.Cross(v[a + 1] - v[a], v[a + 2] - v[a]).normalized; n[a] = n[a + 1] = n[a + 2] = n[a + 3] = m; x += dx; }
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.RecalculateBounds();
        }
        void Update()
        {
            var mouse = Mouse.current; if (Up && Inventory.Playing && !HealthHud.Reading && (SimulateOpen || mouse != null && mouse.rightButton.wasPressedThisFrame)) { Open = !Open; var c = Open ? unfold : fold; if (c) Threshold.ThresholdSfx.At(c, transform.position, 0.4f, 1f, 10f, Random.Range(0.95f, 1.05f)); } SimulateOpen = false; if (!Up) Open = false; if (told < 6f && Up && !Open) told += Time.deltaTime;
        }
        protected override void Pose(out Vector3 at, out Quaternion turn, out float calm)
        {
            near = Mathf.MoveTowards(near, Open ? 1f : 0f, Time.deltaTime / openTime); float k = near * near * (3f - 2f * near); at = Vector3.Lerp(carryAt, readAt, k); turn = Quaternion.Slerp(Quaternion.Euler(carryTurn), Quaternion.Euler(readTurn), k); calm = Mathf.Lerp(1f, 0.12f, k);
            Fold(Mathf.Clamp01((k - 0.15f) / 0.85f)); bool flat = near > 0.985f; if (flat != marked) Marks(flat);
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !Inventory.Playing || !Up || Open || told >= 6f) return; float h = Screen.height, u = h / 1080f; if (small == null || !Mathf.Approximately(styledFor, u)) { styledFor = u; small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * u), alignment = TextAnchor.MiddleLeft }; } small.font = VanthType.Get(VanthType.Kind.Display);
            string T(string k) { var w = PostArtifactText.Verb(k); return Loc.IsGeorgian ? w : w.ToUpperInvariant(); } var old = GUI.color; float a = 0.8f * Mathf.Clamp01(6f - told); GUI.color = new Color(0.86f, 0.88f, 0.9f, a); GUI.Label(new Rect(48f * u, h - 152f * u, 420f * u, 24f * u), T("msg.read") + "   ·   " + T("msg.rmb"), small); GUI.color = old;
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
