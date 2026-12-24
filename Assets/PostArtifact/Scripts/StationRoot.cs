using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Flow;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The one object of the Memory Station that others talk to. The station lies in its own scene. Loaded beside the chase it
    /// hands over its doors and rooms and waits for the player; played alone it switches on its own preview player.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class StationRoot : MonoBehaviour
    {
        public const string SceneName = "Memory_Station";

        [Tooltip("Player and systems for playing this scene alone. Off in the saved scene.")]
        public GameObject preview;
        public MechanicalDoor steelDoor;
        public NumberedDoor[] doors = new NumberedDoor[0];
        [Tooltip("World boxes. Inside the lock (clear of the falling door) the chase is over.")]
        public Bounds lockRoom, room380;
        public Volume volume;
        [Tooltip("The air of the station.")]
        public Color fogColor = Color.black;
        public float fogDensity = 0.009f;
        public int cameraRenderer = 4;
        [Tooltip("How the carried amber is drawn in here.")] public Material heldAmber;

        public static StationRoot Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            bool alone = PostArtifactStage.Instance == null;
            volume.weight = alone ? 1f : 0f;
            if (alone && preview) preview.SetActive(true);
        }

        void Start()
        {
            // the chase's scene has no baked light of its own: these two follow the scene that has
            LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional;
            LightProbes.Tetrahedralize();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>0 = the air and grade of the chase, 1 = the station's. The camera's renderer changes at the end.</summary>
        public void Blend(float k, Volume other, Mood from, Camera cam)
        {
            volume.weight = k; if (other) other.weight = 1f - k;
            RenderSettings.fogDensity = Mathf.Lerp(from.fogDensity, fogDensity, k); RenderSettings.fogColor = Color.Lerp(from.fog, fogColor, k);
            RenderSettings.ambientSkyColor = from.sky * (1f - k); RenderSettings.ambientEquatorColor = from.equator * (1f - k); RenderSettings.ambientGroundColor = from.ground * (1f - k);
            if (k >= 1f && cam) cam.GetUniversalAdditionalCameraData().SetRenderer(cameraRenderer);
        }

        public struct Mood
        {
            public Color fog, sky, equator, ground; public float fogDensity;
            public static Mood Now() => new Mood { fog = RenderSettings.fogColor, fogDensity = RenderSettings.fogDensity, sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor };
        }

        /// <summary>
        /// The held amber was tuned for the dark maze. In a lit room the same values burn it out to a flat shape and paint the
        /// walls brown: from here on this one copy is weaker.
        /// </summary>
        public static void Dim(AmberHeld amber, Transform pivot)
        {
            if (amber) { amber.amber = new Color(1f, 0.52f, 0.16f) * 0.24f; amber.pointLight = null; }
            var core = amber ? amber.transform.Find("AmberCore") : null; if (core && Instance && Instance.heldAmber) core.GetComponent<Renderer>().sharedMaterial = Instance.heldAmber;      // flat and unlit it looked like a sticker
            var l = pivot ? pivot.Find("EmberLight")?.GetComponent<Light>() : null;
            if (l) { l.intensity = 0.45f; l.range = 5f; }
        }
    }
}
