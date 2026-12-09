using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The stalker's voice (all synthesized, ThresholdSfx): it always breathes, a slow wet rasp you hear only when
    /// it is close, faster and harder while it hunts; it growls now and then as it walks, more often as it searches,
    /// in short bursts as it runs; it clicks in its throat while it listens; and it screams when it sees you.
    /// </summary>
    public class StalkerVoice : MonoBehaviour
    {
        public Stalker stalker;
        public StalkerBody body;
        [Tooltip("The breathing loop, on the head.")]
        public AudioSource breath;
        [Tooltip("Growls, clicks and the scream, on the head.")]
        public AudioSource voice;

        float nextSound;
        Stalker.State last;
        int growlIndex;

        public int Growls { get; private set; }
        public int Screams { get; private set; }

        void OnEnable()
        {
            if (stalker) stalker.Spotted += Scream;
            if (breath)
            {
                breath.clip = ThresholdSfx.Breath(); breath.loop = true;
                breath.time = Random.Range(0f, breath.clip.length * 0.9f);
                breath.Play();
            }
            nextSound = Time.time + Random.Range(2f, 6f);
            if (stalker) last = stalker.Current;
        }

        void OnDisable() { if (stalker) stalker.Spotted -= Scream; }

        void Scream()
        {
            Screams++;
            Say(ThresholdSfx.Roar(), 1f, Random.Range(0.94f, 1.04f), true);
            nextSound = Time.time + ThresholdSfx.Roar().length + Random.Range(0.6f, 1.4f);
        }

        void Growl(float volume)
        {
            Growls++;
            growlIndex = (growlIndex + 1 + Random.Range(0, 3)) & 3;
            Say(ThresholdSfx.Growl(growlIndex), volume, Random.Range(0.86f, 1.06f));
        }

        void Say(AudioClip clip, float volume, float pitch, bool cut = false)
        {
            if (!voice || (voice.isPlaying && !cut)) return;
            voice.clip = clip; voice.volume = volume; voice.pitch = pitch;
            voice.Play();
        }

        void Update()
        {
            if (!stalker) return;
            var s = stalker.Current;
            bool hunting = s == Stalker.State.Pursue;
            if (breath)
            {
                breath.pitch = Mathf.MoveTowards(breath.pitch, hunting ? 1.5f : 1f, Time.deltaTime * 0.6f);
                breath.volume = Mathf.MoveTowards(breath.volume, hunting ? 1f : 0.6f, Time.deltaTime * 0.5f);
            }
            if (body) body.Growling = voice && voice.isPlaying && voice.clip != null && voice.clip.name.StartsWith("ThrGrowl");

            if (s != last)
            {
                // it stops to listen: clicks; it loses you: a long frustrated growl
                if (s == Stalker.State.Listen && Random.value < 0.75f) { Say(ThresholdSfx.Clicks(Random.Range(0, 2)), 0.8f, Random.Range(0.9f, 1.1f)); nextSound = Mathf.Max(nextSound, Time.time + 1.5f); }
                else if (last == Stalker.State.Pursue && s == Stalker.State.Search) { Growl(1f); nextSound = Time.time + Random.Range(3f, 5f); }
                last = s;
            }
            if (Time.time < nextSound || stalker.Roaring) return;
            switch (s)
            {
                case Stalker.State.Pursue:
                    Growl(1f); nextSound = Time.time + Random.Range(1.6f, 3.2f); break;
                case Stalker.State.Search: case Stalker.State.Investigate:
                    if (Random.value < 0.6f) Growl(0.85f); else Say(ThresholdSfx.Clicks(Random.Range(0, 2)), 0.75f, Random.Range(0.9f, 1.1f));
                    nextSound = Time.time + Random.Range(3f, 6f); break;
                case Stalker.State.Listen:
                    nextSound = Time.time + 1f; break;   // holding its breath, almost
                default:
                    if (Random.value < 0.65f) Growl(0.7f); else Say(ThresholdSfx.Clicks(Random.Range(0, 2)), 0.6f, Random.Range(0.9f, 1.1f));
                    nextSound = Time.time + Random.Range(6f, 13f); break;
            }
        }
    }
}
