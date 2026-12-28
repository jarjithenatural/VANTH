using System.Collections.Generic;
using System.Collections;
using Parkour.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Checkpoints;

namespace Vanth.District
{
    /// <summary>
    /// The one object of the residential district that others talk to. The district lies in its own scene. Arriving by lift it stays hidden
    /// until the ride hands the player over; played alone it switches on its own preview player, who stands in the lift car.
    /// </summary>
    [DefaultExecutionOrder(-250)]
    public class DistrictStage : MonoBehaviour
    {
        public const string SceneName = "Residential_District";
        public const string ScenePath = "Assets/Scenes/Citadel/" + SceneName + ".unity";

        [Tooltip("Everything that is seen or stood on.")] public GameObject world;
        [Tooltip("Player and systems for playing this scene alone. Off in the saved scene.")] public GameObject preview;
        public ArrivalLift lift;
        public DistrictAir air; public DistrictFootsteps feet;
        [Tooltip("The station's grade, still valid inside the car. It fades when the doors open.")] public Volume liftAir;
        public Checkpoint[] checkpoints = new Checkpoint[0];
        [Tooltip("World height below which the player has fallen off the hill.")] public float fallHeight = -20f;
        public float farClip = 6500f;
        [Tooltip("The station's renderer (4): changing it during the ride would be seen, and it has the stains that are projected later.")] public int cameraRenderer = 4;
        [Tooltip("How the carried amber is drawn: the station's.")] public Material heldAmber;

        public static DistrictStage Instance { get; private set; }
        /// <summary>True while the district is only being tried out (this scene, or the station's scene, played alone). Nothing is saved then.</summary>
        public static bool Preview => Instance && Instance.previewed;
        public DistrictPlayer Feel { get; private set; }
        bool previewed; float fade = -1f;

        void Awake()
        {
            Instance = this; Feel = GetComponent<DistrictPlayer>();
            if (DistrictRide.Riding) { previewed = DistrictRide.FromPreview; world.SetActive(false); }
            else { previewed = true; if (preview) preview.SetActive(true); }
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (DistrictRide.Riding) return;
            Receive(FindAnyObjectByType<PlayerMovement>(), FindAnyObjectByType<CheckpointManager>()); lift.StartCoroutine(lift.Arrive(2.5f));
            var core = preview.transform.GetComponentInChildren<Vanth.Flow.AmberHeld>(true)?.transform.Find("AmberCore"); if (core && heldAmber) core.GetComponent<Renderer>().sharedMaterial = heldAmber;
        }

        /// <summary>From this frame on the player is in the district.</summary>
        public void Receive(PlayerMovement player, CheckpointManager manager)
        {
            if (DistrictRide.Riding) StartCoroutine(Fill()); else world.SetActive(true);
            lift.Light(); liftAir.weight = 1f; if (air) air.Sharpen(true);
            if (manager) { manager.checkpoints = checkpoints; manager.fallHeight = fallHeight; manager.fallDepthBelowCheckpoint = 0f; }
            if (!player) return; Feel.Take(player); if (feet) feet.Listen(player);
            var cam = player.GetComponentInChildren<Camera>(true); if (!cam) return;
            cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = farClip; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(cameraRenderer); look.renderPostProcessing = true;
        }

        /// <summary>
        /// The world comes in piece by piece behind the closed doors. The graphics card has to prepare every piece the first time it is drawn;
        /// all of them in one picture would be a jolt that is felt inside the car.
        /// </summary>
        IEnumerator Fill()
        {
            var parts = new List<GameObject>();
            foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true)) if (r.gameObject.activeSelf && !r.GetComponentInParent<ArrivalLift>(true)) { r.gameObject.SetActive(false); parts.Add(r.gameObject); }
            world.SetActive(true); yield return null; yield return null;
            for (int i = 0; i < parts.Count; i++) { if (parts[i]) parts[i].SetActive(true); if (i % 3 == 2) yield return null; }
        }

        /// <summary>The doors open: the eyes get used to the light outside.</summary>
        public void OpenAir(float seconds) => fade = 1f / seconds;
        void Update() { if (fade > 0f && liftAir.weight > 0f) liftAir.weight = Mathf.MoveTowards(liftAir.weight, 0f, Time.deltaTime * fade); }
    }
}
