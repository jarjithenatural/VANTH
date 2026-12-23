using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The Stalker's own recorded voice during the chase: hunting breath that rises as it nears, growls that come more
    /// often the closer it is, the scream. The same clips as in the maze, without the maze's search behaviour.
    /// </summary>
    public class ChaserVoice : MonoBehaviour
    {
        public AudioSource breath, voice;
        public AudioClip breathHunting;
        public AudioClip[] breathClose = new AudioClip[0], pursuit = new AudioClip[0], scream = new AudioClip[0], detect = new AudioClip[0];
        public bool Hunting { get; set; }
        public int Screams { get; private set; }
        float next; int last = -1;
        Transform ear;

        void OnEnable()
        {
            if (breath && breathHunting) { breath.clip = breathHunting; breath.loop = true; breath.volume = 0f; breath.Play(); }
            next = Time.time + 1.5f;
        }

        AudioClip Pick(AudioClip[] set)
        {
            if (set == null || set.Length == 0) return null;
            int i = Random.Range(0, set.Length); if (set.Length > 1 && i == last) i = (i + 1) % set.Length;
            last = i; return set[i];
        }

        void Say(AudioClip c, float volume, bool cut)
        {
            if (!voice || !c || voice.isPlaying && !cut) return;
            voice.clip = c; voice.volume = volume; voice.pitch = Random.Range(0.94f, 1.05f); voice.Play();
            next = Time.time + c.length * 0.8f;
        }

        public void Scream() { Screams++; Say(Pick(scream), 1f, true); }
        /// <summary>One breath in the dark, before it is seen.</summary>
        public AudioClip OneBreath() => Pick(breathClose);

        void Update()
        {
            if (!ear) { if (Camera.main) ear = Camera.main.transform; else return; }
            float d = Vector3.Distance(ear.position, transform.position), near = Mathf.InverseLerp(20f, 3f, d);
            if (breath) breath.volume = Mathf.MoveTowards(breath.volume, Hunting ? Mathf.Lerp(0.4f, 1f, near) : 0f, Time.deltaTime * 1.2f);
            if (!Hunting || Time.time < next) return;
            Say(Pick(pursuit), Mathf.Lerp(0.75f, 1f, near), false);
            next += Mathf.Lerp(Random.Range(2.4f, 3.4f), Random.Range(1f, 1.7f), near);
        }
    }
}
