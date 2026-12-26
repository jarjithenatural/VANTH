using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Messaging
{
    /// <summary>
    /// The device as a thing: screen, lamp, keys, the light of the screen, and the trembling when it calls. The same model lies in Room 380
    /// and is held in the hand. It only shows what Messenger knows; the one who holds it adds the choice and what is being written.
    /// </summary>
    public class MessengerDevice : MonoBehaviour
    {
        public Renderer screen, lamp;
        [Tooltip("The three keys beside the answers, from the top.")] public Transform[] answerKeys = new Transform[0];
        public Transform sendKey;
        [Tooltip("What the screen throws on the hand and the things around it.")] public Light glow;
        [Tooltip("What trembles when it calls.")] public Transform shakes;
        [Tooltip("Metres the motor moves it: more on a table than in a glove.")] public float tremble = 0.0005f;

        /// <summary>Set by the hand: the talk is open and the player reads.</summary>
        [System.NonSerialized] public bool open, composing;
        [System.NonSerialized] public int choice;
        [System.NonSerialized] public string draft = "";
        public DotScreen Screen { get; private set; }
        /// <summary>0: dark. 1: lit.</summary>
        public float Lit { get; private set; }
        /// <summary>The three answers can be seen and chosen now.</summary>
        public bool Asking => asking && Messenger.Instance && Messenger.Instance.Answers != null;
        bool asking;

        struct Row { public string text; public bool mine; public float from; public int y; public bool lead; }
        readonly List<Row> rows = new List<Row>(); readonly float[] down = new float[4]; readonly Vector3[] rest = new Vector3[4];
        MaterialPropertyBlock block, bulb; float opened, asked, jolt, scroll, glowPower, bar, draw; bool wasOpen; Vector3 home; int counted = -1, firstNew; Quaternion homeTurn;
        static readonly int Dots = Shader.PropertyToID("_Dots"), On = Shader.PropertyToID("_On"), Jolt = Shader.PropertyToID("_Jolt"), Emission = Shader.PropertyToID("_EmissionColor");
        const byte Full = 255, Soft = 150, Dim = 78, Faint = 40;
        const int Top = 21, Gap = 4, Left = 5, Columns = 25;

        void Awake()
        {
            Screen = new DotScreen(); block = new MaterialPropertyBlock(); bulb = new MaterialPropertyBlock(); if (glow) { glowPower = glow.intensity; glow.enabled = false; } if (shakes) { home = shakes.localPosition; homeTurn = shakes.localRotation; }
            for (int i = 0; i < 4; i++) { var k = Key(i); if (k) rest[i] = k.localPosition; }
        }
        void OnDestroy() => Screen?.Dispose();
        void OnEnable() { counted = -1; wasOpen = false; }
        Transform Key(int i) => i == 3 ? sendKey : i < answerKeys.Length ? answerKeys[i] : null;

        /// <summary>A key goes down and comes back. 0 to 2: beside the answers. 3: send.</summary>
        public void Press(int i) { if (i >= 0 && i < 4) down[i] = 1f; }

        void LateUpdate()
        {
            var m = Messenger.Instance; float dt = Time.deltaTime, t = Time.time; if (!m || dt <= 0f) return; bool on = m.Lit;
            Lit = Mathf.MoveTowards(Lit, on ? 1f : 0f, dt / 0.35f); jolt = Mathf.MoveTowards(jolt, 0f, dt / 0.28f);
            for (int i = 0; i < 4; i++) { var k = Key(i); if (!k) continue; down[i] = Mathf.MoveTowards(down[i], 0f, dt / 0.16f); k.localPosition = rest[i] + new Vector3(0f, 0f, 0.0011f * Mathf.Sin(Mathf.Clamp01(down[i]) * Mathf.PI)); }
            if (shakes)
            {
                float a = m.Call * tremble; shakes.localPosition = home + new Vector3(Mathf.Sin(t * 211f), Mathf.Sin(t * 173f + 1f), 0f) * a; shakes.localRotation = homeTurn * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 197f) * a * 900f);
            }
            if (open && !wasOpen) { opened = t; counted = -1; firstNew = m.Log.Count - m.Unread; jolt = 0.6f; } wasOpen = open;
            draw -= dt; if (draw <= 0f) { draw = 1f / 40f; Paint(m, t); }
            if (screen) { screen.GetPropertyBlock(block); block.SetTexture(Dots, Screen.Picture); block.SetFloat(On, Lit); block.SetFloat(Jolt, jolt); screen.SetPropertyBlock(block); }
            float blink = m.Ringing ? (m.Call > 0.5f ? (Mathf.Repeat(t, 0.2f) < 0.1f ? 1f : 0.15f) : 0.25f) : m.Unread > 0 ? 0.25f : 0f;
            if (lamp) { lamp.GetPropertyBlock(bulb); bulb.SetColor(Emission, Color.Lerp(new Color(0.02f, 0.001f, 0f), new Color(5.5f, 0.32f, 0.10f), blink) * (0.2f + 0.8f * Lit)); lamp.SetPropertyBlock(bulb); }
            if (glow) { glow.enabled = Lit > 0.01f; glow.intensity = glowPower * Lit * (open ? 1f : m.Ringing ? 0.55f + 0.45f * m.Call : 0.4f); }
        }

        // ---- the picture
        void Paint(Messenger m, float t)
        {
            var s = Screen; s.Clear(); asking = false; if (!m.Lit) { s.Show(); return; }
            Head(m, t); if (open) Talk(m, t); else if (m.Unread > 0) Alert(m, t); else Idle(t); s.Show();
        }

        void Head(Messenger m, float t)
        {
            for (int i = 0; i < 5; i++) { int h = 2 + i; bool here = i < 3 + (Mathf.PerlinNoise(t * 0.35f, 4.2f) > 0.55f ? 1 : 0); Screen.Fill(5 + i * 3, 15 - h, 2, h, here ? Soft : Faint); }
            string who = m.Log.Count > 0 ? "NICO" : ""; Screen.Text(80 - who.Length * 3, 8, who, Soft); Screen.Frame(140, 9, 14, 6, Soft); Screen.Fill(154, 11, 1, 2, Soft); Screen.Fill(142, 11, 6, 2, Soft); Screen.Fill(0, 18, DotScreen.W, 1, Dim);
        }

        /// <summary>Something has come in and nobody has looked: a letter, large enough to be seen from across the desk.</summary>
        void Alert(Messenger m, float t)
        {
            bool lit = m.Call > 0.5f ? Mathf.Repeat(t, 0.4f) < 0.24f : true; byte v = lit ? Full : Faint; int x = 52, y = 42; if (m.Call > 0.5f) Screen.Frame(3, 21, 154, 120, lit ? Dim : Faint);
            Screen.Frame(x, y, 56, 38, v); Screen.Frame(x + 1, y + 1, 54, 36, v); for (int i = 0; i < 27; i++) { int d = i * 20 / 27; Screen.Dot(x + 1 + i, y + 2 + d, v); Screen.Dot(x + 1 + i, y + 3 + d, v); Screen.Dot(x + 54 - i, y + 2 + d, v); Screen.Dot(x + 54 - i, y + 3 + d, v); }
            string n = m.Unread.ToString(); Screen.Text(80 - n.Length * 6 + 1, 96, n, v, 0, 2);
        }

        /// <summary>Carried and nothing new: the lamp of the cursor and otherwise black.</summary>
        void Idle(float t) { if (Mathf.Repeat(t, 1.1f) < 0.55f) Screen.Fill(Left, Top + 2, 5, 7, Soft); }

        void Talk(Messenger m, float t)
        {
            if (counted != m.Log.Count) Wrap(m, t); bool ask = m.Answers != null && !composing; if (ask && asked <= 0f) asked = t; if (!ask) asked = 0f; asking = ask && t - asked > 0.05f;
            bar = Mathf.MoveTowards(bar, m.Answers != null || composing ? 1f : 0f, Mathf.Max(0.02f, Time.deltaTime) / 0.18f); int floor = Mathf.RoundToInt(Mathf.Lerp(DotScreen.H - 2, 88, bar));      // the answers push the talk up
            int full = 0; float speed = m.Settings.lettersPerSecond; foreach (var r in rows) if (t >= r.from) full = Mathf.Max(full, r.y + DotScreen.LineHeight); if (m.Writing) full += DotScreen.LineHeight + Gap;
            float want = Mathf.Max(0f, full - (floor - Top)); scroll = Mathf.Abs(want - scroll) < 0.5f ? want : Mathf.Lerp(scroll, want, 0.35f); int up = Mathf.RoundToInt(scroll);
            foreach (var r in rows)
            {
                if (t < r.from) continue; int y = Top + r.y - up; if (y < Top - 8 || y > floor - 7) continue; int n = r.mine ? r.text.Length : Mathf.Min(r.text.Length, Mathf.FloorToInt((t - r.from) * speed));
                if (r.mine) { int x = DotScreen.W - 5 - r.text.Length * DotScreen.Advance; Screen.Text(x, y, r.text, Soft, Top); if (r.lead && y >= Top) Screen.Fill(x - 5, y + 3, 3, 1, Dim); }      // own words: to the right, weaker
                else { if (y >= Top) Screen.Fill(2, y, 1, 8, Dim); Screen.Text(Left, y, r.text.Substring(0, n), Full, Top); if (n < r.text.Length && y >= Top) Screen.Fill(Left + n * DotScreen.Advance, y, 5, 7, Full); }
            }
            if (m.Writing) { int y = Top + full - DotScreen.LineHeight - up; for (int i = 0; i < 3; i++) Screen.Fill(Left + 1 + i * 6, y + 4, 2, 2, Mathf.Repeat(t * 1.6f - i * 0.22f, 1f) < 0.45f ? Full : Faint); }
            if (composing) Compose(t); else if (ask) Choose(m, t);
        }

        void Choose(Messenger m, float t)
        {
            Screen.Fill(0, 88, DotScreen.W, 1, Dim); for (int i = 0; i < 3; i++)
            {
                float age = t - asked - i * 0.10f; if (age < 0f) continue; int cy = 98 + i * 19; bool on = i == choice; string s = m.Answers[i]; int n = Mathf.Min(s.Length, Mathf.FloorToInt(age * 90f));      // each stands beside its key
                if (on) { Screen.Fill(0, cy - 7, DotScreen.W, 15, Full); Screen.Text(Left + 8, cy - 3, s.Substring(0, n), 0); Arrow(cy, 0); } else Screen.Text(Left + 8, cy - 3, s.Substring(0, n), Soft);
            }
        }
        void Arrow(int cy, byte v) { for (int i = 0; i < 4; i++) for (int j = -3 + i; j <= 3 - i; j++) Screen.Dot(3 + i, cy + j, v); }

        /// <summary>The line the player writes themself.</summary>
        void Compose(float t)
        {
            Screen.Fill(0, 88, DotScreen.W, 1, Dim); string s = draft; int line = 0; while (true) { int n = Mathf.Min(Columns - 1, s.Length); Screen.Text(Left, 95 + line * 10, s.Substring(0, n), Full); s = s.Substring(n); if (s.Length == 0 && n < Columns - 1) { if (Mathf.Repeat(t, 0.8f) < 0.45f) Screen.Fill(Left + n * DotScreen.Advance, 95 + line * 10, 5, 7, Full); break; } line++; }
        }

        /// <summary>The talk as lines of at most 25 letters, broken between words.</summary>
        void Wrap(Messenger m, float t)
        {
            counted = m.Log.Count; rows.Clear(); int down = 0; float free = 0f;
            for (int i = 0; i < m.Log.Count; i++)
            {
                var l = m.Log[i]; int width = l.mine ? Columns - 3 : Columns; if (i > 0) down += l.mine != m.Log[i - 1].mine ? DotScreen.LineHeight : Gap; bool lead = true;      // a line free when the other one speaks, a little when the same one goes on
                float from = l.mine ? 0f : i >= firstNew ? Mathf.Max(l.at, opened + 0.35f, free) : 0f; string rest = l.text;
                while (rest.Length > 0)
                {
                    int cut = rest.Length; if (cut > width) { cut = rest.LastIndexOf(' ', width); if (cut <= 0) cut = width; } string part = rest.Substring(0, cut); rest = rest.Substring(cut).TrimStart(); rows.Add(new Row { text = part, mine = l.mine, from = from, y = down, lead = lead }); lead = false; down += DotScreen.LineHeight;
                    if (from > 0f) from += part.Length / m.Settings.lettersPerSecond;
                }
                if (!l.mine && i >= firstNew) free = from + 0.25f;
            }
            if (m.Log.Count > 0 && !m.Log[m.Log.Count - 1].mine) jolt = Mathf.Max(jolt, 0.8f);
        }
    }
}
