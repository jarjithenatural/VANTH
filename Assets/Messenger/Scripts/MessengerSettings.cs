using UnityEngine;
using UnityEngine.Audio;
using Vanth.Carry;

namespace Vanth.Messaging
{
    /// <summary>What the messaging needs in every scene: the talks, the sounds, the item. One asset: Resources/VanthMessenger.</summary>
    [CreateAssetMenu(menuName = "VANTH/Messenger settings", fileName = "VanthMessenger")]
    public class MessengerSettings : ScriptableObject
    {
        [Tooltip("One text file for each talk.")] public TextAsset[] talks = new TextAsset[0];
        public ItemDefinition item;
        [Header("Sound (origin and licence: Assets/Messenger/CREDITS.md)")]
        public AudioClip ring; public AudioClip buzz, message, send, key, take;
        public AudioMixerGroup output;
        [Range(0f, 1f)] public float ringVolume = 0.62f;
        [Tooltip("How fast a message is written onto the screen.")] public float lettersPerSecond = 34f;

        public TextAsset Find(string name) { foreach (var t in talks) if (t && t.name == name) return t; return null; }
    }
}
