using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vanth.Carry;
using Vanth.Flow;

namespace Vanth.Messaging
{
    /// <summary>
    /// The talk itself: what has come in, what was answered, what comes next, and the ringing. It knows nothing about the look of the device
    /// (MessengerDevice draws it, MessengerHeld is what the player does with it). It lives beside the inventory through all scenes and
    /// goes on where it stopped after loading (PlayerPrefs, VANTH.Messages.*; a scene played on its own keeps nothing).
    ///
    /// For later scenes, for example the hospital: Messenger.Signalled is raised when the talk reaches a "signal" line, and
    /// Messenger.HasSignal(name) still knows it after loading. MessageSignal does both for things in a scene, without code.
    /// </summary>
    [DefaultExecutionOrder(-140)]
    public class Messenger : MonoBehaviour
    {
        const string P = "VANTH.Messages.";
        /// <summary>Raised once when Nick says that he is at the hospital: what the last chase waits for.</summary>
        public const string AtHospital = "nico.at.hospital";

        public struct Line { public bool mine; public string text; public float at; }

        public static Messenger Instance { get; private set; }
        public static event Action<string> Signalled;
        public static bool HasSignal(string name) => Instance && Instance.signals.Contains(name);

        public MessengerSettings Settings { get; private set; }
        /// <summary>The network is up and a talk has begun: the device is lit.</summary>
        public bool Lit => script != null;
        public IReadOnlyList<Line> Log => log;
        /// <summary>Three answers when one is wanted, otherwise null.</summary>
        public string[] Answers { get; private set; }
        public bool Finished => script != null && step >= script.steps.Count;
        /// <summary>Nick is writing (the dots on the screen).</summary>
        public bool Writing { get; private set; }
        public int Unread { get; private set; }
        public bool Ringing { get; private set; }
        /// <summary>0 to 1 while a call sounds: lamp, screen and motor follow it.</summary>
        public float Call { get; private set; }
        /// <summary>Set by whoever shows the screen to the player: nothing rings while they are reading.</summary>
        public bool Reading { get; private set; }
        public event Action<Line> Came, Sent;
        /// <summary>For tests.</summary>
        public AudioSource RingSource => bell;
        public int Calls { get; private set; }

        readonly List<Line> log = new List<Line>(); readonly HashSet<string> signals = new HashSet<string>(); MessageScript script; string scriptName = ""; int step; float wait, waited, ringClock, askIn;
        AudioSource bell, small; AudioLowPassFilter muffle; Transform where; bool pocket;

        static bool Keep => Inventory.Keep;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Make()
        {
            var s = Resources.Load<MessengerSettings>("VanthMessenger"); if (!s || Instance) return;
            var g = new GameObject("Messenger"); DontDestroyOnLoad(g); Instance = g.AddComponent<Messenger>(); Instance.Settings = s; Instance.MakeSound(); SceneManager.sceneLoaded += Instance.Loaded;
        }

        void OnDestroy() { SceneManager.sceneLoaded -= Loaded; if (Instance == this) Instance = null; }
        void Loaded(Scene s, LoadSceneMode m) { if (m != LoadSceneMode.Single) return; where = null; Reading = false; Ringing = false; Call = 0f; if (Keep) Load(); }

        void MakeSound()
        {
            AudioSource New(string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; a.dopplerLevel = 0f; a.minDistance = 0.9f; a.maxDistance = 30f; a.rolloffMode = AudioRolloffMode.Logarithmic; a.outputAudioMixerGroup = Settings.output; a.spread = 20f; return a; }
            bell = New("Bell"); muffle = bell.gameObject.AddComponent<AudioLowPassFilter>(); muffle.cutoffFrequency = 22000f; small = New("Keys");
        }

        // ---- the talk
        /// <summary>Begins a talk, once. The first message comes in at once.</summary>
        public void Begin(string name)
        {
            if (scriptName == name) return; var t = Settings.Find(name); if (!t) { Debug.LogWarning("[messages] no talk called " + name); return; }
            script = MessageScript.Read(t.text); scriptName = name; step = 0; wait = waited = 0f; Answers = null; Save();
        }
        public bool Began(string name) => scriptName == name;

        /// <summary>Sends one of the three answers.</summary>
        public void Answer(int i)
        {
            if (Answers == null || i < 0 || i >= Answers.Length) return; var a = Answers[i]; Answers = null; step++; Say(a); Save();
        }

        /// <summary>
        /// Sends what the player wrote themself. If it is one of the three answers it counts as that one. Anything else is sent and stays in
        /// the list, but the talk does not move and nobody answers it: the story cannot be broken by typing.
        /// </summary>
        public bool Write(string text)
        {
            text = text.Trim(); if (text.Length == 0) return false;
            if (Answers != null) for (int i = 0; i < Answers.Length; i++) if (Plain(Answers[i]) == Plain(text)) { Answer(i); return true; }
            Say(text); Save(); return false;
        }
        static string Plain(string s) { var b = new StringBuilder(); foreach (char c in s) if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c)); return b.ToString(); }

        void Say(string text) { var l = new Line { mine = true, text = text, at = Time.time }; log.Add(l); Tap(Settings.send, 0.8f); Sent?.Invoke(l); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; if (!Inventory.Playing) { Ring(dt, false); return; }
            if (script != null && Answers == null && step < script.steps.Count) Next(dt);
            Ring(dt, true);
        }

        void Next(float dt)
        {
            var s = script.steps[step];
            switch (s.kind)
            {
                case MessageScript.Kind.Wait:
                    waited += dt; float k = waited / s.seconds; Writing = s.seconds > 6f ? k > 0.22f && k < 0.45f || k > 0.70f : k > 0.45f;      // on the long wait he starts, stops, and starts again
                    if (waited < s.seconds) return; waited = 0f; Writing = false; step++; return;
                case MessageScript.Kind.In:
                    Writing = false; step++; var l = new Line { text = s.text, at = Time.time }; log.Add(l); askIn = 0.5f + s.text.Length / Settings.lettersPerSecond;
                    if (Reading) Tap(Settings.message, 0.9f); else { Unread++; if (!Ringing) { Ringing = true; ringClock = 0f; Calls = 0; } }
                    Save(); Came?.Invoke(l); return;
                case MessageScript.Kind.Signal:
                    step++; if (signals.Add(s.text)) { Save(); Signalled?.Invoke(s.text); } return;
                case MessageScript.Kind.Ask:
                    if (!Reading) { askIn = Mathf.Max(askIn, 0.5f); return; }      // the answers appear when the message has been written out in front of the player
                    askIn -= dt; if (askIn <= 0f) Answers = s.answers; return;
            }
        }

        // ---- ringing
        /// <summary>Where it sounds from: the device lying somewhere, the hand, or (pocket) the clothes of the player.</summary>
        public void SoundsFrom(Transform t, bool inPocket) { where = t; pocket = inPocket; }

        /// <summary>The player looks at the screen: the ringing stops and what came in counts as read.</summary>
        public void Read(bool on) { Reading = on; if (on) { Hush(); if (Unread > 0) { Unread = 0; Save(); } } }
        /// <summary>The player has taken notice (picked it up): no more ringing for this message.</summary>
        public void Hush() { if (Ringing) { Ringing = false; if (bell.isPlaying) quiet = true; } }
        bool quiet;

        void Ring(float dt, bool play)
        {
            if (where) { bell.transform.position = small.transform.position = where.position; }
            if (quiet) { bell.volume = Mathf.MoveTowards(bell.volume, 0f, dt / 0.06f * Settings.ringVolume); if (bell.volume <= 0f) { bell.Stop(); quiet = false; } }
            if (Ringing && play)
            {
                ringClock -= dt; if (ringClock <= 0f)
                {
                    // it calls again and again at first; whoever does not come hears it less often
                    Calls++; ringClock = Settings.ring.length + (Calls < 7 ? 1.9f : Calls < 12 ? 5f : 11f); quiet = false; bell.volume = Settings.ringVolume * (pocket ? 0.75f : 1f); muffle.cutoffFrequency = pocket ? 1500f : 22000f; bell.clip = Settings.ring; bell.pitch = 1f; bell.Play(); small.PlayOneShot(Settings.buzz, pocket ? 0.5f : 0.7f);
                }
            }
            Call = Ringing && bell.isPlaying ? Mathf.MoveTowards(Call, 1f, dt / 0.05f) : Mathf.MoveTowards(Call, 0f, dt / 0.15f);
        }

        /// <summary>A small sound of the device: a key, a message.</summary>
        public void Tap(AudioClip c, float volume, float pitch = 1f) { if (!c) return; if (where) small.transform.position = where.position; small.pitch = pitch; small.PlayOneShot(c, volume); }

        // ---- save
        /// <summary>A new journey: no talk has taken place.</summary>
        public static void Forget()
        {
            foreach (var k in new[] { "Talk", "Step", "Log", "Signals", "Unread" }) PlayerPrefs.DeleteKey(P + k);
            if (Instance) Instance.Blank();
        }
        void Blank() { log.Clear(); signals.Clear(); script = null; scriptName = ""; step = 0; Answers = null; Unread = 0; Ringing = Writing = false; Call = wait = waited = 0f; if (bell) bell.Stop(); }

        void Save()
        {
            if (!Keep) return; var b = new StringBuilder(); foreach (var l in log) b.Append(l.mine ? '>' : '<').Append(l.text).Append('\n');
            PlayerPrefs.SetString(P + "Talk", scriptName); PlayerPrefs.SetInt(P + "Step", step); PlayerPrefs.SetString(P + "Log", b.ToString()); PlayerPrefs.SetString(P + "Signals", string.Join(",", signals)); PlayerPrefs.SetInt(P + "Unread", Unread); PlayerPrefs.Save();
        }

        /// <summary>Saves from before 27 December 2026 still hold the friend's old name.</summary>
        static string Renamed(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\bNico\b", "Nick");

        void Load()
        {
            Blank(); string n = PlayerPrefs.GetString(P + "Talk", ""); foreach (var s in PlayerPrefs.GetString(P + "Signals", "").Split(',')) if (s != "") signals.Add(s);
            foreach (var l in PlayerPrefs.GetString(P + "Log", "").Split('\n')) if (l.Length > 1) log.Add(new Line { mine = l[0] == '>', text = Renamed(l.Substring(1)), at = -99f });
            var t = n == "" ? null : Settings.Find(n); if (!t) return; script = MessageScript.Read(t.text); scriptName = n; step = Mathf.Clamp(PlayerPrefs.GetInt(P + "Step", 0), 0, script.steps.Count);
            Unread = PlayerPrefs.GetInt(P + "Unread", 0); if (Unread > 0) { Ringing = true; ringClock = 3f; Calls = 3; }
        }
    }
}
