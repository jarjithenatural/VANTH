using System.Collections;
using UnityEngine;

namespace Vanth.Health
{
    /// <summary>The fan on the desk has been running all the time. When the player stands before it, it runs down, and the room is quite silent.</summary>
    public class HauntFan : Haunt
    {
        [Header("What happens")] public DeskFan fan;
        protected override void Restore() => fan.Still();
        protected override IEnumerator Play() { fan.Halt(); Dim(0.55f, 2.5f); yield return new WaitForSeconds(5f); }
    }
}
