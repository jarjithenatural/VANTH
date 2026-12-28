using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vanth.Flow;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>
    /// The task of the laboratory. The door at the far end lets go when two things are true: every fume cupboard is shut, so that the extract can hold the room, and two people
    /// pull the two release handles in the same moment and hold them. The handles are eleven metres apart: one of the two people has to be the arm.
    /// </summary>
    public class LabStage : MonoBehaviour
    {
        public static LabStage Now { get; private set; }
        public SashPull[] sashes = new SashPull[0]; public HoldLever a, b; public PlantGlow glow; public Renderer[] sashLamps = new Renderer[0], pullLamps = new Renderer[0]; public PlantButton door; public DoubleTool tool; public DoubleHud hud;
        public AudioSource extract; public AudioClip relay, bolt, rattle, refuse; [Tooltip("The two pulls may lie this far apart (seconds).")] public float window = 1f; [Tooltip("And both must stay down this long.")] public float hold = 1.5f; [Tooltip("For tests: stays when it is over.")] public bool stay;
        public bool Air { get; private set; } public bool Free { get; private set; } public bool Over { get; private set; }
        float started = -1f, asked = -1f, ta = -99f, tb = -99f, both; bool wa, wb, was; float words;
        public bool Shut { get { foreach (var s in sashes) if (!s.Down) return false; return true; } }
        void Awake() => Now = this; void OnDestroy() { if (Now == this) Now = null; }
        void Start() { door.pressed.AddListener(Door); }
        void Update()
        {
            float t = Time.time, dt = Time.deltaTime; if (dt <= 0f) return;
            if (!Air && Shut) { if (started < 0f) started = t; if (t - started > 1.2f) { Air = true; ThresholdSfx.At(relay, door.FocusPoint, 0.5f, 3f, 40f); extract.volume = 0f; extract.Play(); } } if (Air) extract.volume = Mathf.MoveTowards(extract.volume, 0.42f, dt * 0.16f);
            bool da = a.Down, db = b.Down; if (da && !wa) { ta = t; Ask(a, t); } if (db && !wb) { tb = t; Ask(b, t); } wa = da; wb = db;
            bool pair = da && db && Mathf.Abs(ta - tb) <= window; both = pair && Air ? both + dt : 0f; if (!Free && both >= hold) { Free = true; asked = -1f; ThresholdSfx.At(bolt, door.FocusPoint, 0.9f, 3f, 50f); DoubleHud.Say("lab.free", 3f); }
            if (!Free && was && !pair && Air) { asked = -1f; DoubleHud.Say("lab.longer", 3f); } was = pair;
            if (!Free && asked >= 0f && t - asked > window + 0.15f) { asked = -1f; if (!Air) DoubleHud.Say("lab.sashup", 3f); else if (!pair) DoubleHud.Say("lab.apart", 3f); }
            foreach (var r in sashLamps) glow.Set(r, Air ? PlantGlow.Green : PlantGlow.Red); foreach (var r in pullLamps) glow.Set(r, Free ? PlantGlow.Green : pair && Mathf.Repeat(t * 5f, 1f) < 0.5f ? PlantGlow.White : da || db ? PlantGlow.Amber : PlantGlow.Red);
        }
        /// Only a pull that is meant is answered, not one that is being shown to the arm.
        void Ask(HoldLever l, float t) { if (l.ByPlayer && !tool.Showing) asked = t; }
        void Door() { if (Over) return; if (!Free) { ThresholdSfx.At(rattle, door.FocusPoint, 0.6f, 1.6f, 30f); DoubleHud.Say(Air ? "lab.two" : "lab.sashup", 3f); return; } Over = true; StartCoroutine(Leave()); }
        IEnumerator Leave()
        {
            ThresholdSfx.At(bolt, door.FocusPoint, 0.7f, 2f, 40f, 0.9f); yield return new GameObject("Dark").AddComponent<PlantDark>().Go(1.3f); yield return new WaitForSeconds(0.6f); words = 0.001f; yield return new WaitForSeconds(5f); if (stay) yield break;
            var flow = GameFlow.Instance; if (flow) flow.TravelTo(string.IsNullOrEmpty(flow.titleScene) ? "VANTH_Suspended" : flow.titleScene); else SceneManager.LoadScene("VANTH_Suspended");
        }
        void OnGUI()
        {
            if (words <= 0f || Event.current.type != EventType.Repaint) return; words += Time.unscaledDeltaTime; GUI.depth = -210; var c = GUI.color; float s = Screen.height / 1080f; var g = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt(30 * s), alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(0.86f, 0.88f, 0.9f, Mathf.Clamp01(words) * Mathf.Clamp01(5f - words)); GUI.Label(new Rect(0f, Screen.height * 0.44f, Screen.width, 90f * s), DoubleText.T("lab.end"), g); GUI.color = c;
        }

        static readonly Dictionary<string, (string en, string ka)> said = new Dictionary<string, (string, string)>
        {
            ["lab.sash"] = ("hold to pull the sash down", "დააჭირე და ჩამოწიე მინა"), ["lab.sashup"] = ("a fume cupboard is still open", "ერთი კარადა ჯერ ღიაა"), ["lab.apart"] = ("the two handles were not pulled together", "სახელურები ერთად არ ჩამოწეულა"), ["lab.longer"] = ("both have to be held longer", "ორივე უფრო დიდხანს უნდა დაიჭირო"),
            ["lab.two"] = ("locked: both release handles", "ჩაკეტილია: ორივე სახელური"), ["lab.free"] = ("the door is released", "კარი გაიღო"), ["lab.end"] = ("the way goes on from here. the next part is not built yet", "გზა აქედან გრძელდება. შემდეგი ნაწილი ჯერ აშენებული არ არის"),
        };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Teach() { foreach (var w in said) DoubleText.Add(w.Key, w.Value.en, w.Value.ka); }
    }
}
