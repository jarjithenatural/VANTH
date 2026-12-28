using UnityEngine;

namespace Vanth.TheDouble
{
    public enum Hand { Player, Double }

    /// <summary>Anything that is worked with a hand, by the player and by the Double alike: a lever, a crank, a button.</summary>
    public interface IWorkable
    {
        /// <summary>"lever", "crank": what was shown on one lever is repeated on any other lever.</summary>
        string Kind { get; }
        /// <summary>Where the hand holds. Moves with the handle.</summary>
        Transform Grip { get; }
        /// <summary>Where the handle is while nobody touches it (world).</summary>
        Vector3 Rest { get; }
        /// <summary>From the wall into the room.</summary>
        Vector3 Out { get; }
        void Take(Hand who);
        void Leave(Hand who);
    }
}
