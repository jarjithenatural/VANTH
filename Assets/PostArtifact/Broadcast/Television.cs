using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Video;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The television in Room 380. It comes on by itself when the room has power and shows the evening bulletin of Civic 9, again and
    /// again. The film is a file; the line of small print under it is drawn here and is another one every time the bulletin comes round.
    /// Stands alone: it only looks at StationPower and changes nothing there. The sound comes out of the set: full near it, weaker and
    /// duller with distance and behind the glass of the office. Far away, or while the game is paused, the film stands still.
    /// </summary>
    public class Television : MonoBehaviour
    {
        public VideoClip film;
        [Tooltip("The small print: first time, second time, every time after that.")] public Texture2D[] small = new Texture2D[0];
        public Renderer screen;
        [Tooltip("What the picture throws into the room.")] public Light glow;
        [Tooltip("The small light on the frame: red while the set is waiting.")] public Renderer standby;
        public AudioMixerGroup output;
        [Header("Time")]
        [Tooltip("From power to picture (seconds).")] public float warmUp = 2.4f;
        [Tooltip("When the band for the small print is there, in seconds of the film.")] public Vector2 band = new Vector2(7.9f, 102.5f);
        [Tooltip("Columns of the picture per second.")] public float speed = 170f;
        [Header("Sound")]
        [Range(0f, 1f)] public float volume = 0.62f;
        [Tooltip("Full loudness up to here, silent from there on (metres).")] public Vector2 reach = new Vector2(1.6f, 17f);
        [Tooltip("The office. Outside of it the sound is muffled.")] public Bounds office;
        [Tooltip("Farther away than this the film waits.")] public float awake = 32f;

        /// <summary>For tests.</summary>
        public VideoPlayer Player => player;
        public AudioSource Voice => voice;
        public int Round { get; private set; }
        public float Lit { get; private set; }
        public bool Showing => player && player.isPlaying;
        public string Trouble { get; private set; }
        public RenderTexture Picture => picture;

        VideoPlayer player; AudioSource voice; AudioLowPassFilter dull; RenderTexture picture; MaterialPropertyBlock block, lamp; Transform ear; float look, open = 1f, since, glowPower, clock; bool ready;
        static readonly int Film = Shader.PropertyToID("_Film"), Small = Shader.PropertyToID("_Small"), On = Shader.PropertyToID("_On"), Line = Shader.PropertyToID("_Line"), Emission = Shader.PropertyToID("_EmissionColor");

        bool Powered => StationPower.Instance && StationPower.Instance.Now >= StationPower.Step.PowerOn && (!StationPower.Instance.room || StationPower.Instance.room.Level > 0.98f);

        void Awake()
        {
            block = new MaterialPropertyBlock(); lamp = new MaterialPropertyBlock(); if (glow) { glowPower = glow.intensity; glow.enabled = false; }
            var g = new GameObject("Loudspeaker"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0f, -0.29f, -0.05f); voice = g.AddComponent<AudioSource>(); dull = g.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 9000f;
            voice.playOnAwake = false; voice.spatialBlend = 1f; voice.dopplerLevel = 0f; voice.rolloffMode = AudioRolloffMode.Logarithmic; voice.minDistance = reach.x; voice.maxDistance = reach.y * 2f; voice.outputAudioMixerGroup = output; voice.volume = 0f;
            player = gameObject.AddComponent<VideoPlayer>(); player.playOnAwake = false; player.source = VideoSource.VideoClip; player.isLooping = true; player.skipOnDrop = true; player.waitForFirstFrame = true; player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource; player.clip = film; player.controlledAudioTrackCount = 1; player.EnableAudioTrack(0, true); player.SetTargetAudioSource(0, voice);
            player.loopPointReached += _ => Round++; player.prepareCompleted += _ => ready = true; player.errorReceived += (_, e) => { Trouble = e; Debug.LogWarning("[television] " + e, this); }; Show();
        }

        void OnDestroy() { if (player) player.targetTexture = null; if (picture) { picture.Release(); Destroy(picture); } }

        void Update()
        {
            if (!ear) { if (Time.unscaledTime >= look) { look = Time.unscaledTime + 0.5f; var l = FindAnyObjectByType<AudioListener>(); if (l) ear = l.transform; } }
            bool power = Powered; since = power ? since + Time.deltaTime : 0f; float d = ear ? Vector3.Distance(ear.position, transform.position) : 1e9f; bool run = power && since > warmUp && d < (Showing ? awake + 3f : awake) && Time.timeScale > 0f && string.IsNullOrEmpty(Trouble);
            if (power && d < awake && !picture && film)      // nothing is decoded and no memory is taken before somebody can see it
            {
                picture = new RenderTexture((int)film.width, (int)film.height, 0, RenderTextureFormat.ARGB32) { name = "Television", useMipMap = true, autoGenerateMips = true, anisoLevel = 8, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
                picture.Create(); player.targetTexture = picture; player.Prepare();
            }
            if (run && ready && !player.isPlaying) player.Play(); else if (!run && player.isPlaying) player.Pause();
            Lit = Mathf.MoveTowards(Lit, power && ready && player.frame > 0 ? 1f : 0f, Time.deltaTime / (power ? 0.7f : 0.08f));
            // the film knows 25 moments a second; the small print has to run smoothly between them
            float now = ready ? (float)player.time : 0f; clock = Mathf.Abs(clock - now) > 0.2f || !player.isPlaying ? now : clock + Time.deltaTime + (now - clock) * Mathf.Min(1f, Time.deltaTime * 2f);
            if (ear)
            {
                open = Mathf.MoveTowards(open, office.size == Vector3.zero || office.Contains(ear.position) ? 1f : 0f, Time.deltaTime / 0.5f);
                voice.volume = volume * Lit * Mathf.Clamp01((reach.y - d) / (reach.y * 0.4f)) * Mathf.Lerp(0.55f, 1f, open); dull.cutoffFrequency = Mathf.Lerp(1100f, Mathf.Lerp(9000f, 3800f, Mathf.InverseLerp(reach.x, reach.y * 0.7f, d)), open * open);
            }
            Show();
        }

        void Show()
        {
            float t = clock, a = Mathf.Clamp01((t - band.x) / 0.4f) * Mathf.Clamp01((band.y - t) / 0.2f);
            if (screen)
            {
                screen.GetPropertyBlock(block); block.SetTexture(Film, picture ? picture : (Texture)Texture2D.blackTexture); if (small.Length > 0) block.SetTexture(Small, small[Mathf.Min(Round, small.Length - 1)]);
                block.SetFloat(On, Lit * Lit); block.SetVector(Line, new Vector4(Mathf.Repeat((t - band.x + 0.4f) * speed - 938f, 8192f), a, 0f, 0f)); screen.SetPropertyBlock(block);
            }
            if (glow) { glow.enabled = Lit > 0.01f; glow.intensity = glowPower * Lit; }
            if (standby) { standby.GetPropertyBlock(lamp); lamp.SetColor(Emission, Powered ? Color.Lerp(new Color(3f, 0.12f, 0.05f), new Color(0.10f, 0.9f, 0.22f), Lit) : Color.black); standby.SetPropertyBlock(lamp); }
        }
    }
}
