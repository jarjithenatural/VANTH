using UnityEngine;

namespace Vanth.Environment
{
    /// <summary>
    /// Keeps an object (the drifting air motes) centred on whichever camera is rendering: the menu camera on the
    /// title, the player's eyes in play. Particles simulate in world space, so they stay put as you move through them.
    /// </summary>
    public class FollowActiveCamera : MonoBehaviour
    {
        Camera cached;
        float nextLook;

        void LateUpdate()
        {
            if (cached == null || !cached.isActiveAndEnabled || Time.unscaledTime > nextLook)
            {
                nextLook = Time.unscaledTime + 0.5f;
                Camera best = null;
                foreach (var c in Camera.allCameras)
                    if (c.isActiveAndEnabled && c.targetTexture == null && (best == null || c.depth > best.depth)) best = c;
                if (best != null) cached = best;
            }
            if (cached != null) transform.position = cached.transform.position;
        }
    }
}
