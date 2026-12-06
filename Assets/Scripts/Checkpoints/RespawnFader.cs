using System;
using UnityEngine;

namespace Vanth.Checkpoints
{
    /// <summary>
    /// Very short screen fade used to hide the respawn teleport. No UI setup required.
    /// Uses unscaled time.
    /// </summary>
    public class RespawnFader : MonoBehaviour
    {
        public Color color = new Color(0.08f, 0.09f, 0.1f, 1f);

        float alpha, outTime, inTime, timer;
        int phase; // 0 idle, 1 fading out, 2 fading in
        Action atMidpoint, onDone;

        public void FadeOutIn(float fadeOut, float fadeIn, Action midpoint, Action done)
        {
            outTime = Mathf.Max(0.0001f, fadeOut);
            inTime = Mathf.Max(0.0001f, fadeIn);
            atMidpoint = midpoint;
            onDone = done;
            timer = alpha * outTime; // continue from current alpha
            phase = 1;
        }

        void Update()
        {
            if (phase == 0) return;
            timer += Time.unscaledDeltaTime;
            if (phase == 1)
            {
                alpha = Mathf.Clamp01(timer / outTime);
                if (alpha >= 1f)
                {
                    atMidpoint?.Invoke();
                    phase = 2;
                    timer = 0f;
                }
            }
            else
            {
                alpha = 1f - Mathf.Clamp01(timer / inTime);
                if (alpha <= 0f)
                {
                    phase = 0;
                    var d = onDone; onDone = null;
                    d?.Invoke();
                }
            }
        }

        void OnGUI()
        {
            if (alpha <= 0f) return;
            var old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.depth = -1000;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
