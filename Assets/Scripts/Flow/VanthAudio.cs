using UnityEngine;

namespace Vanth.Flow
{
    /// <summary>
    /// The sound of VANTH. Two layers:
    ///  * Music slots (imported tracks, chosen by the developer): menuMusic and gameplayMusic.
    ///  * A generated bed that is part of the world: high-altitude wind and a low drone. Both are
    ///    synthesized at startup (no samples, no licences). The drone thins and the wind rises as the
    ///    amber light dies.
    /// Plus a few generated tones: menu ticks, the beacon chime, the echo shimmer, the light going out.
    /// </summary>
    public class VanthAudio : MonoBehaviour
    {
        public enum Mood { Silent, Menu, Intro, Play, Pause, Questions }

        [Header("Music slots")]
        [Tooltip("Main menu theme (loops).")]
        public AudioClip menuMusic;
        [Tooltip("Optional in-game music (loops quietly under the ambience). Leave empty for ambience only.")]
        public AudioClip gameplayMusic;

        [Header("Levels")]
        [Range(0, 1)] public float menuMusicVolume = 0.75f;
        [Range(0, 1)] public float gameplayMusicVolume = 0.25f;
        [Range(0, 1)] public float windVolume = 0.32f;
        [Range(0, 1)] public float droneVolume = 0.22f;
        [Tooltip("Scales the wind and the drone in every mood (1 = as designed). The Citadel fades the wind out as you go inside.")]
        public float windScale = 1f, droneScale = 1f;
        [Range(0, 1)] public float uiVolume = 0.35f;

        AudioSource menuSrc, gameSrc, windSrc, droneSrc, sfxSrc;
        AudioClip tick, select, chime, shimmer, gone;
        Mood mood = Mood.Silent;
        float danger; // 0 = light healthy, 1 = about to die
        float menuGain, gameGain, windGain, droneGain;
        AudioLowPassFilter windFilter;
        const int Rate = 44100;

        public static VanthAudio Instance { get; private set; }
        public Mood Current => mood;
        public bool MenuMusicPlaying => menuSrc != null && menuSrc.isPlaying && menuSrc.volume > 0.01f;

        void Awake()
        {
            Instance = this;
            menuSrc = Src("MenuMusic", menuMusic, true);
            gameSrc = Src("GameMusic", gameplayMusic, true);
            windSrc = Src("Wind", MakeWind(24f), true);
            droneSrc = Src("Drone", MakeDrone(24f), true);
            sfxSrc = Src("Tones", null, false);
            windFilter = windSrc.gameObject.AddComponent<AudioLowPassFilter>();
            windFilter.cutoffFrequency = 900f;
            tick = MakeTone(0.05f, 1320f, 0f, 0.02f, 0.35f);
            select = MakeTone(0.5f, 440f, 660f, 0.004f, 0.45f);
            chime = MakeBell(4.5f, 293.66f);
            shimmer = MakeBell(5f, 880f);
            gone = MakeTone(2.2f, 110f, -55f, 0.05f, 0.6f);
            foreach (var s in new[] { menuSrc, gameSrc, windSrc, droneSrc }) { s.volume = 0f; if (s.clip != null) s.Play(); }
        }

        AudioSource Src(string name, AudioClip clip, bool loop)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            var s = g.AddComponent<AudioSource>();
            s.clip = clip; s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
            return s;
        }

        public void SetMood(Mood m) => mood = m;
        public void SetDanger(float d) => danger = Mathf.Clamp01(d);

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float tMenu = 0f, tGame = 0f, tWind = 0f, tDrone = 0f;
            switch (mood)
            {
                case Mood.Menu: tMenu = menuMusicVolume; tWind = windVolume * 0.45f; break;
                case Mood.Intro: tMenu = menuMusicVolume * 0.55f; tWind = windVolume * 0.8f; tDrone = droneVolume * 0.6f; break;
                case Mood.Play: tGame = gameplayMusicVolume; tWind = windVolume * (1f + danger * 0.6f); tDrone = droneVolume * (1f - danger * 0.55f); break;
                case Mood.Pause: tMenu = menuMusicVolume * 0.6f; tWind = windVolume * 0.3f; tDrone = droneVolume * 0.3f; break;
                case Mood.Questions: tMenu = menuMusicVolume * 0.3f; tWind = windVolume * 0.4f; tDrone = droneVolume * 0.45f; break; // the dark before the introduction: distant, close to silence
            }
            tWind *= windScale; tDrone *= droneScale;
            // Slow, filmic fades: the menu theme leaves over ~4 s, the world fades in over ~3 s.
            menuGain = Mathf.MoveTowards(menuGain, tMenu, dt * (tMenu > menuGain ? 0.35f : 0.18f));
            gameGain = Mathf.MoveTowards(gameGain, tGame, dt * 0.1f);
            windGain = Mathf.MoveTowards(windGain, tWind, dt * 0.25f);
            droneGain = Mathf.MoveTowards(droneGain, tDrone, dt * 0.2f);
            menuSrc.volume = menuGain; gameSrc.volume = gameGain;
            // Gusts: slow noise on the wind level and its brightness.
            float gust = Mathf.PerlinNoise(Time.unscaledTime * 0.07f, 3.1f);
            windSrc.volume = windGain * (0.65f + 0.7f * gust);
            windFilter.cutoffFrequency = Mathf.Lerp(500f, 1700f, gust) * (1f + danger * 0.6f);
            droneSrc.volume = droneGain;
            droneSrc.pitch = Mathf.Lerp(1f, 0.94f, danger); // the drone sags as the light fails
        }

        public void Tick() => sfxSrc.PlayOneShot(tick, uiVolume * 0.6f);
        public void Select() => sfxSrc.PlayOneShot(select, uiVolume);
        public void Chime() => sfxSrc.PlayOneShot(chime, 0.55f);
        public void Shimmer() => sfxSrc.PlayOneShot(shimmer, 0.4f);
        public void Gone() => sfxSrc.PlayOneShot(gone, 0.6f);

        // ============================== synthesis ==============================
        static float Hash(int i) { unchecked { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u; return ((x >> 22) ^ x) / (float)uint.MaxValue * 2f - 1f; } }

        /// High-altitude wind: brown noise, two decorrelated channels, seamless loop.
        static AudioClip MakeWind(float seconds)
        {
            int n = (int)(seconds * Rate), fade = Rate * 2;
            var data = new float[n * 2];
            var raw = new float[(n + fade) * 2];
            for (int ch = 0; ch < 2; ch++)
            {
                float b = 0f, slow = 0f;
                for (int i = 0; i < n + fade; i++)
                {
                    b = b * 0.996f + Hash(i * 2 + ch * 7919) * 0.06f;   // brown
                    slow = slow * 0.9995f + Hash(i + ch * 104729) * 0.0005f;
                    raw[i * 2 + ch] = b * (0.8f + slow * 40f);
                }
            }
            for (int i = 0; i < n; i++)
                for (int ch = 0; ch < 2; ch++)
                {
                    float v = raw[i * 2 + ch];
                    if (i < fade) { float k = i / (float)fade; v = v * k + raw[(n + i) * 2 + ch] * (1f - k); } // tail folded into head
                    data[i * 2 + ch] = Mathf.Clamp(v * 0.9f, -1f, 1f);
                }
            var clip = AudioClip.Create("VANTH_Wind", n, 2, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// Low drone: a fifth and an octave with very slow beating. Every partial completes whole cycles in the loop.
        static AudioClip MakeDrone(float seconds)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n * 2];
            float[] f = { 55f, 82.5f, 110f, 164.875f }; // A1, E2, A2, slightly flat E3
            float[] a = { 0.42f, 0.22f, 0.14f, 0.05f };
            for (int k = 0; k < f.Length; k++) f[k] = Mathf.Round(f[k] * seconds) / seconds; // whole cycles => seamless
            float beat = 1f / seconds * 3f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float l = 0f, r = 0f;
                for (int k = 0; k < f.Length; k++)
                {
                    float det = (k % 2 == 0 ? 1f : -1f) * beat * (k + 1) * 0.5f;
                    l += a[k] * Mathf.Sin(2f * Mathf.PI * (f[k]) * t);
                    r += a[k] * Mathf.Sin(2f * Mathf.PI * (f[k] + det) * t + k);
                }
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f);
                data[i * 2] = l * swell * 0.7f;
                data[i * 2 + 1] = r * swell * 0.7f;
            }
            var clip = AudioClip.Create("VANTH_Drone", n, 2, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeTone(float seconds, float freq, float glide, float attack, float level)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, u = t / seconds;
                float fr = freq + glide * u;
                phase += 2f * Mathf.PI * fr / Rate;
                float env = Mathf.Min(1f, t / attack) * Mathf.Pow(1f - u, 2.5f);
                data[i] = (Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2.01f)) * env * level;
            }
            var clip = AudioClip.Create("VANTH_Tone", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// A struck, slightly inharmonic bell: the voice of the amber light.
        static AudioClip MakeBell(float seconds, float f0)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float[] ratio = { 0.5f, 1f, 2.0f, 2.76f, 4.07f, 5.4f };
            float[] amp = { 0.35f, 0.5f, 0.28f, 0.2f, 0.1f, 0.06f };
            float[] decay = { 0.9f, 1.4f, 2.2f, 3.4f, 5f, 7f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int k = 0; k < ratio.Length; k++) v += amp[k] * Mathf.Sin(2f * Mathf.PI * f0 * ratio[k] * t) * Mathf.Exp(-t * decay[k]);
                data[i] = v * Mathf.Min(1f, t / 0.003f) * 0.6f;
            }
            var clip = AudioClip.Create("VANTH_Bell", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
