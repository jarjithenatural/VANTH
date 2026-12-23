using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Flow;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The only connection between the Threshold and what follows it. Added at run time when the maze scene loads;
    /// nothing is saved into that scene and none of its scripts know about this one. It does nothing until the seventh
    /// fragment has opened the way out. Then: a breath behind the player in the hallway; deeper in, the Stalker stands in
    /// the gate they came through, screams, drops to all fours and comes; the existing steel door slams as it always did; in the passage beyond, the next scene is loaded.
    /// </summary>
    public class PostArtifactLink : MonoBehaviour
    {
        /// <summary>Tests set this to play the original Threshold with no link at all.</summary>
        public static bool Disabled;

        const float BreathZ = 184f;      // one breath from behind, nothing to see
        const float RevealZ = 200f;      // the player is this deep in the hallway (it runs z 169..229)
        const float AppearZ = 171f;      // it stands in the open gate
        const float DoorZ = 229.8f;      // the steel door
        const float TravelZ = 235f;      // past the slam, before the maze's own room 380 (z 240)

        public bool Revealed { get; private set; }
        public bool Travelling { get; private set; }
        public Chaser Chaser { get; private set; }
        public int Catches { get; private set; }

        ThresholdStage stage; ChaseLine line; bool busy, breathed; float black;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (Disabled || scene.name != ThresholdSave.SceneName) return;
            var go = new GameObject("PostArtifactLink");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<PostArtifactLink>();
        }

        IEnumerator Start()
        {
            stage = ThresholdStage.Instance;
            if (stage == null || !Application.CanStreamedLevelBeLoaded(PostArtifactSave.SceneName)) { enabled = false; yield break; }
            // A new journey cleared the Threshold: what came after it goes too.
            if (!ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen) && PostArtifactSave.Flags != PostArtifactSave.Flag.None) PostArtifactSave.Clear();
            if (PostArtifactSave.BelongsInChase) { yield return null; Travel(); }
        }

        void Update()
        {
            if (Travelling || busy || stage == null || stage.player == null || stage.InRoom) return;
            if (!ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen) || stage.gate == null || !stage.gate.IsOpen || stage.door == null) return;
            if (!Chaser) Prepare();       // nothing of ours exists in the maze before the gate stands open
            Vector3 feet = stage.player.SimulatedPosition;

            if (stage.door.Shut)
            {
                if (Chaser && Chaser.gameObject.activeSelf) Chaser.gameObject.SetActive(false);   // left behind the door
                if (feet.z > TravelZ) Travel();
                return;
            }
            if (!Revealed)
            {
                if (!breathed && feet.z > BreathZ && feet.z < DoorZ) { breathed = true; if (Chaser) ThresholdSfx.At(Chaser.voice.OneBreath(), feet + new Vector3(0.6f, 1.6f, -7f), 0.8f, 3f, 30f); }
                if (feet.z > RevealZ && feet.z < DoorZ && Chaser) Reveal();
                return;
            }

            float s = line.Nearest(feet);
            Chaser.Tick(s, feet + Vector3.up * 1.5f, line.Length);
            if (feet.z < DoorZ && s - Chaser.S < 1.9f && Vector3.Distance(Chaser.transform.position, feet) < 3f) StartCoroutine(Caught());
        }

        /// <summary>Made when the gate opens, switched off: nothing has to load at the moment it appears.</summary>
        void Prepare()
        {
            line = new ChaseLine(new[] { new Vector3(0f, 0f, AppearZ), new Vector3(0f, 0f, DoorZ - 1.4f) });
            Chaser = Chaser.Create(transform, line, new[] { new ChaseSection { name = "Hallway", fromS = 0f, gap = 13f } });
        }

        void Reveal()
        {
            Revealed = true;
            // One hunter at a time: the maze's stalker leaves here rather than when the steel door slams.
            if (stage.stalker) stage.stalker.gameObject.SetActive(false);
            Chaser.Place(0f, 1.25f);
            Chaser.Stand();
            Chaser.body.Roar(Vector3.forward, 0.95f);      // full height, arms out; then down on all fours
            Chaser.voice.Hunting = true; Chaser.voice.Scream();
            stage.Say(PostArtifactText.T("run"), 2.5f);
        }

        /// <summary>Back to the hallway's own checkpoint; it appears again when the player is deep in.</summary>
        IEnumerator Caught()
        {
            busy = true; Catches++;
            stage.input.enabled = false; Chaser.Halt();
            for (float t = 0f; t < 0.45f; t += Time.deltaTime) { black = t / 0.45f; yield return null; }
            black = 1f;
            stage.checkpoints.Respawn();
            yield return new WaitForSeconds(0.45f);
            Chaser.gameObject.SetActive(false);
            Revealed = false; breathed = false;
            stage.input.enabled = true;
            busy = false;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { black = 1f - t / 0.5f; yield return null; }
            black = 0f;
        }

        void Travel()
        {
            Travelling = true;
            PostArtifactSave.Add(PostArtifactSave.Flag.Entered);
            // Momentum must not carry the player on into the maze's room 380 while the screen goes dark.
            var stop = new GameObject("PassageStop").AddComponent<BoxCollider>();
            stop.transform.SetParent(transform, false);
            stop.transform.position = new Vector3(0f, 1.5f, 239.2f); stop.size = new Vector3(2.6f, 3.4f, 0.4f);
            if (GameFlow.Instance) GameFlow.Instance.TravelTo(PostArtifactSave.SceneName);
            else SceneManager.LoadScene(PostArtifactSave.SceneName);
        }

        void OnGUI()
        {
            if (black <= 0f) return;
            GUI.depth = -60;
            var o = GUI.color; GUI.color = new Color(0f, 0f, 0f, black);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = o;
        }
    }
}
