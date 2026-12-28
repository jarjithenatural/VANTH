using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.District;
using Vanth.PostArtifact;

namespace Vanth.Health
{
    /// <summary>A room of the building on its plan (metres; x away from the lift, y towards the offices).</summary>
    [System.Serializable]
    public struct HealthRoom
    {
        public string name; [Tooltip("0 = A ... 5 = F")] public int wing; public float x0, x1, y0, y1, h;
        public bool Has(Vector2 p, float pad = 0f) => p.x > x0 - pad && p.x < x1 + pad && p.y > y0 - pad && p.y < y1 + pad;
        public float Away(Vector2 p) => new Vector2(Mathf.Max(x0 - p.x, 0f, p.x - x1), Mathf.Max(y0 - p.y, 0f, p.y - y1)).magnitude;
    }

    /// <summary>
    /// The Office of Public Health, level B1: what this scene is, where its rooms are, and how a player comes into it (by the lift from the
    /// Memory Station, from "Continue" on the title, or alone in the Editor).
    /// </summary>
    [DefaultExecutionOrder(-250)]
    public class HealthStage : MonoBehaviour
    {
        public const string SceneName = "Health_Office", ScenePath = "Assets/Scenes/Citadel/" + SceneName + ".unity";
        /// <summary>Where the plan's corner lies in the world. The plan is turned by half a turn, so that the lift is the same one as in the station.</summary>
        public const float OriginX = 106.4f, OriginZ = 294.5f;
        public static Vector3 World(float x, float y, float z) => new Vector3(OriginX - x, z, OriginZ - y);
        public static Vector2 Plan(Vector3 w) => new Vector2(OriginX - w.x, OriginZ - w.z);

        [Tooltip("Everything that is seen or stood on.")] public GameObject world;
        [Tooltip("Player and systems for beginning in this scene. Off in the saved scene.")] public GameObject preview;
        public ArrivalLift lift; public HealthRoom[] rooms = new HealthRoom[0]; public Checkpoint[] checkpoints = new Checkpoint[0];
        public float fallHeight = -4f; public int cameraRenderer = 4; [Tooltip("How the carried amber is drawn: the station's.")] public Material heldAmber;
        [Tooltip("Where the messages of this chapter begin.")] public HealthTalk talk;

        public static HealthStage Instance { get; private set; }
        /// <summary>Played alone in the Editor: nothing is saved.</summary>
        public static bool Preview => Instance && Instance.previewed;
        public PlayerMovement Player { get; private set; }
        public PlayerCameraController Look { get; private set; }
        public CheckpointManager Manager { get; private set; }
        /// <summary>Index of the room the player is in, and its wing. Kept through doorways.</summary>
        public int Room { get; private set; }
        public int Wing => rooms.Length > 0 ? rooms[Room].wing : 0;
        public string RoomName => rooms.Length > 0 ? rooms[Room].name : "";
        bool previewed;

        // a scene was played before this one: then this is the journey, and it is saved
        static int loads; static bool hooked;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Hook() { loads = 0; if (!hooked) { hooked = true; SceneManager.sceneLoaded += (_, m) => { if (m == LoadSceneMode.Single) loads++; }; } }

        void Awake()
        {
            Instance = this;
            if (HealthRide.Riding) { previewed = HealthRide.FromPreview; world.SetActive(false); }
            else { previewed = loads == 0; if (preview) preview.SetActive(true); }
        }
        void OnDestroy() { if (Instance == this) Instance = null; if (Player) Player.Teleported -= Find; }

        IEnumerator Start()
        {
            if (HealthRide.Riding) yield break;
            Receive(FindAnyObjectByType<PlayerMovement>(), FindAnyObjectByType<CheckpointManager>());
            var core = preview.transform.GetComponentInChildren<Vanth.Flow.AmberHeld>(true)?.transform.Find("AmberCore"); if (core && heldAmber) core.GetComponent<Renderer>().sharedMaterial = heldAmber;
            int at = HealthSave.Checkpoint; yield return null;
            if (at > checkpoints[0].index) { lift.StartCoroutine(lift.Arrive(0.2f)); Manager.ResumeFrom(at); Find(); if (HealthSave.Has(HealthSave.Flag.Case)) { var end = FindAnyObjectByType<HealthFinale>(); if (end) end.Resume(); } }
            else lift.StartCoroutine(lift.Arrive(2.5f));
        }

        public void Receive(PlayerMovement player, CheckpointManager manager)
        {
            if (HealthRide.Riding) StartCoroutine(Fill()); else world.SetActive(true);
            CarLight(); Player = player; Manager = manager; HealthSave.Add(HealthSave.Flag.Entered);
            if (manager) { manager.checkpoints = checkpoints; manager.fallHeight = fallHeight; manager.fallDepthBelowCheckpoint = 0f; manager.CheckpointActivated += c => HealthSave.Checkpoint = c.index; }
            if (!player) return; Look = player.GetComponent<PlayerCameraController>(); player.Teleported += Find; Find();
            var feel = GetComponent<HealthPlayer>(); if (feel) feel.Take(player); var feet = GetComponentInChildren<HealthFootsteps>(); if (feet) feet.Listen(player);
            var cam = player.GetComponentInChildren<Camera>(true); if (!cam) return; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.farClipPlane = 140f; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(cameraRenderer); look.renderPostProcessing = true;
        }
        /// During the ride the building is switched on a few pieces in each picture.
        IEnumerator Fill()
        {
            var parts = new List<GameObject>(); foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true)) if (r.gameObject.activeSelf && !r.GetComponentInParent<ArrivalLift>(true) && r.transform.childCount == 0) { r.gameObject.SetActive(false); parts.Add(r.gameObject); }
            world.SetActive(true); yield return null; yield return null; for (int i = 0; i < parts.Count; i++) { if (parts[i]) parts[i].SetActive(true); if (i % 6 == 5) yield return null; }
        }

        /// <summary>The light that was baked on the lift's car in the station goes with it. It is added to this scene's own maps, not put in their place.</summary>
        public void CarLight()
        {
            if (!lift || !lift.map) return; var maps = new List<LightmapData>(LightmapSettings.lightmaps); int at = maps.FindIndex(m => m.lightmapColor == lift.map);
            if (at < 0) { at = maps.Count; maps.Add(new LightmapData { lightmapColor = lift.map, lightmapDir = lift.mapDirection }); LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional; LightmapSettings.lightmaps = maps.ToArray(); }
            for (int i = 0; i < lift.mapped.Length; i++) { lift.mapped[i].lightmapIndex = at; lift.mapped[i].lightmapScaleOffset = lift.mapPlace[i]; }
            if (lift.probe.Length != 27 * lift.probed.Length) return; var b = new MaterialPropertyBlock();
            for (int i = 0; i < lift.probed.Length; i++) { var r = lift.probed[i]; var sh = new SphericalHarmonicsL2(); for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) sh[c, k] = lift.probe[i * 27 + c * 9 + k]; r.GetPropertyBlock(b); b.CopySHCoefficientArraysFrom(new[] { sh }); r.lightProbeUsage = LightProbeUsage.CustomProvided; r.SetPropertyBlock(b); }
        }

        void Find() { if (Player) Room = RoomAt(Plan(Player.transform.position)); }
        /// <summary>The room at a place on the plan, or the nearest one.</summary>
        public int RoomAt(Vector2 p) { int best = 0; float d = 1e9f; for (int i = 0; i < rooms.Length; i++) { float a = rooms[i].Away(p); if (a < d) { d = a; best = i; if (a <= 0f) break; } } return best; }
        public int Index(string room) { for (int i = 0; i < rooms.Length; i++) if (rooms[i].name == room) return i; return -1; }
        void Update() { if (!Player) return; var p = Plan(Player.transform.position); if (!rooms[Room].Has(p, 0.1f)) for (int i = 0; i < rooms.Length; i++) if (rooms[i].Has(p)) { Room = i; break; } }

        /// <summary>The player is busy with something that must not be interrupted: a paper, a message, a menu.</summary>
        public bool Quiet
        {
            get
            {
                if (HealthHud.Reading || Time.timeScale <= 0f) return true; var m = Vanth.Messaging.Messenger.Instance; if (m && (m.Reading || m.Ringing)) return true;
                var f = Vanth.Flow.GameFlow.Instance; return f && f.Current != Vanth.Flow.GameFlow.State.Playing;
            }
        }
    }
}
