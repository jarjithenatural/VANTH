using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>What a clue was.</summary>
    public enum LeadKind { Sound, Ring, Sight, Trail, Object, HideEntry, Settling }

    /// <summary>One thing the stalker noticed: where, how sure, when, and whether it has already looked there.</summary>
    public class Lead
    {
        public Vector3 at;
        public int cell;
        public LeadKind kind;
        public float confidence;   // 0..1 when noticed; fades with age
        public float time;
        public bool checkedOut;
        public Vector3 heading;    // for a trail: the way the player was going
        public Component source;   // a thrown object or a hiding place, when the clue is one

        public float Age => Time.time - time;
    }

    /// <summary>
    /// The stalker's memory: a short list of clues it noticed (sounds, glimpses, the way you were running, an object
    /// that fell, a hiding place it saw you enter), each fading with time. It never holds where the player IS, only
    /// where it noticed something, and how long ago. The brain asks it for the next place worth a look (most sure
    /// and most recent first, the nearer the better, never one already checked), and for an older, colder clue to
    /// come back to later. A plain class owned by Stalker (not a component: nothing to wire).
    /// </summary>
    [System.Serializable]
    public class StalkerMemory
    {
        [Tooltip("How many clues it keeps (the oldest are forgotten first).")]
        public int capacity = 12;
        [Tooltip("Seconds for a clue's confidence to halve.")]
        public float halfLife = 25f;
        [Tooltip("Clues fainter than this are forgotten.")]
        public float forgetBelow = 0.05f;

        public readonly List<Lead> leads = new List<Lead>();

        public float Confidence(Lead l) => l.confidence * Mathf.Pow(0.5f, l.Age / Mathf.Max(1f, halfLife));

        public Lead Note(LeadKind kind, Vector3 at, int cell, float confidence, Component source = null, Vector3 heading = default)
        {
            // the same place again: the old clue is strengthened and renewed instead of a second one
            foreach (var l in leads)
                if (l.cell == cell && (l.kind == kind || kind == LeadKind.Sight) && (l.at - at).sqrMagnitude < 36f)
                {
                    l.confidence = Mathf.Min(1f, Mathf.Max(Confidence(l), confidence) + confidence * 0.3f);
                    l.at = at; l.time = Time.time; l.checkedOut = false; l.kind = kind;
                    if (source) l.source = source;
                    if (heading != default) l.heading = heading;
                    return l;
                }
            var n = new Lead { at = at, cell = cell, kind = kind, confidence = Mathf.Clamp01(confidence), time = Time.time, source = source, heading = heading };
            leads.Add(n);
            Prune();
            return n;
        }

        public void Prune()
        {
            leads.RemoveAll(l => Confidence(l) < forgetBelow);
            while (leads.Count > capacity)
            {
                int worst = 0;
                for (int i = 1; i < leads.Count; i++) if (Confidence(leads[i]) < Confidence(leads[worst])) worst = i;
                leads.RemoveAt(worst);
            }
        }

        /// <summary>Marks every clue within `radius` of a place as looked at.</summary>
        public void CheckedNear(Vector3 at, float radius)
        {
            foreach (var l in leads) if ((l.at - at).sqrMagnitude < radius * radius) l.checkedOut = true;
        }

        /// <summary>
        /// The best unchecked clue: confident and recent, weighed against how far it is (walking distance). A little
        /// randomness, so two hunts from the same clues are not the same. Null if nothing is worth it.
        /// </summary>
        public Lead Best(MazeGraph graph, Vector3 from, System.Func<float> rand, float minConfidence = 0.12f, float maxAge = 90f)
        {
            Lead best = null; float bestScore = 0f;
            foreach (var l in leads)
            {
                if (l.checkedOut || l.Age > maxAge) continue;
                float c = Confidence(l);
                if (c < minConfidence) continue;
                float d = graph != null ? graph.WalkDistance(from, l.at) : Vector3.Distance(from, l.at);
                if (float.IsInfinity(d)) continue;
                float score = c / (1f + d / 40f) * (0.8f + 0.4f * rand());
                if (score > bestScore) { bestScore = score; best = l; }
            }
            return best;
        }

        /// <summary>A cold clue: one it has not looked into, now old (for stalking back to it later).</summary>
        public Lead Cold(float minAge, float minConfidence)
        {
            Lead best = null;
            foreach (var l in leads)
                if (!l.checkedOut && l.kind != LeadKind.Settling && l.Age >= minAge && Confidence(l) >= minConfidence && (best == null || Confidence(l) > Confidence(best))) best = l;
            return best;
        }

        public void Clear() => leads.Clear();
    }
}
