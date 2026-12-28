using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// What the Double was shown: when a hand took which kind of handle, where that was as seen from the Double, and when it let go. The pauses are in it too.
    /// Places are kept relative to where it stands, so the same recording works at another handle of the same kind.
    /// </summary>
    [Serializable]
    public class DoubleRecording
    {
        public const float Longest = 8f;
        [Serializable] public class Grasp { public float from, to; public string kind; public Vector3 place, side; }
        public List<Grasp> grasps = new List<Grasp>(); public float length; Grasp open;
        public bool Empty => grasps.Count == 0;
        /// <summary>The first thing is still held when the recording ends and is held again from its first moment: then the hand never lets go.</summary>
        public bool Endless => grasps.Count > 0 && grasps[0].from <= 0.02f && grasps[grasps.Count - 1].to >= length - 0.02f && (grasps.Count == 1 || grasps[0].kind == grasps[grasps.Count - 1].kind && (grasps[0].place - grasps[grasps.Count - 1].place).sqrMagnitude < 0.01f);

        public void Take(float at, IWorkable what, Transform foot) { Leave(at); open = new Grasp { from = Mathf.Clamp(at, 0f, Longest), to = Longest, kind = what.Kind, place = foot.InverseTransformPoint(what.Rest), side = foot.InverseTransformDirection(what.Out) }; grasps.Add(open); }
        public void Leave(float at) { if (open == null) return; open.to = Mathf.Clamp(at, open.from, Longest); open = null; }
        /// <summary>F has been let go. Something that is still held stays held up to the end of the round.</summary>
        public void End(float at) { length = Mathf.Clamp(at, 0.2f, Longest); if (open != null) { open.to = length; open = null; } grasps.RemoveAll(g => g.from >= length || g.to - g.from < 0.03f); foreach (var g in grasps) g.to = Mathf.Min(g.to, length); }
        /// <summary>Which grasp is on at this moment of the round, or -1.</summary>
        public int At(float t) { for (int i = 0; i < grasps.Count; i++) if (t >= grasps[i].from && t < grasps[i].to) return i; return -1; }
        /// <summary>The next grasp that begins after this moment, and in how many seconds. Goes round.</summary>
        public int Next(float t, out float wait) { for (int i = 0; i < grasps.Count; i++) if (grasps[i].from > t) { wait = grasps[i].from - t; return i; } wait = grasps.Count > 0 ? length - t + grasps[0].from : 0f; return grasps.Count > 0 ? 0 : -1; }
    }
}
