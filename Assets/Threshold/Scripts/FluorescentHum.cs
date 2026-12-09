using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>A looping hum at a fluorescent fixture.</summary>
    public class FluorescentHum : MonoBehaviour
    {
        [Range(0, 1)] public float volume = 0.08f;
        void Start()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = ThresholdSfx.Hum(); s.loop = true; s.volume = volume; s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 1.5f; s.maxDistance = 20f; s.dopplerLevel = 0f;
            s.Play();
        }
    }
}
