using UnityEngine;
using Parkour.Player;

namespace Parkour.DebugTools
{
    /// <summary>
    /// Temporary tuning overlay (F1 toggles). The real UI comes later.
    /// Shows speed in m/s and Source units (u/s) so you can compare with BHOP/CS numbers.
    /// </summary>
    public class MovementDebugHUD : MonoBehaviour
    {
        public PlayerMovement movement;
        public PlayerInputReader input;
        public bool visible = true;
        public bool showCrosshair = true;

        const float UnitsPerMetre = 39.37f;
        float topSpeed, fps;
        GUIStyle panel, speedStyle;

        void OnEnable() { if (movement != null) movement.Teleported += ResetTopSpeed; }
        void OnDisable() { if (movement != null) movement.Teleported -= ResetTopSpeed; }
        void ResetTopSpeed() => topSpeed = 0f;

        void Update()
        {
            if (input != null && input.ToggleDebugPressed) visible = !visible;
            topSpeed = Mathf.Max(topSpeed, movement.HorizontalSpeed);
            float inst = 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-5f);
            fps = fps <= 0f ? inst : Mathf.Lerp(fps, inst, 0.05f);
        }

        void OnGUI()
        {
            if (movement == null) return;
            if (panel == null)
            {
                panel = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, richText = true };
                panel.padding = new RectOffset(10, 10, 8, 8);
                speedStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 30, fontStyle = FontStyle.Bold };
                speedStyle.normal.textColor = Color.white;
            }

            if (showCrosshair)
                GUI.DrawTexture(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), Texture2D.whiteTexture);

            if (!visible) return;

            float hs = movement.HorizontalSpeed;
            GUI.Label(new Rect(0f, Screen.height * 0.62f, Screen.width, 40f), $"{hs * UnitsPerMetre:0}", speedStyle);

            string angle = "-";
            if (movement.IsGrounded) angle = $"{Vector3.Angle(movement.GroundNormal, Vector3.up):0.0}°";
            else if (movement.CurrentState == PlayerMovement.State.Surfing) angle = $"{Vector3.Angle(movement.SurfNormal, Vector3.up):0.0}° (surf)";

            string text =
                $"<b>{movement.CurrentState}</b>{(movement.IsCrouching ? "  [crouch]" : "")}\n" +
                $"Speed      {hs:0.00} m/s   {hs * UnitsPerMetre:0} u/s\n" +
                $"Vertical   {movement.Velocity.y:0.00} m/s\n" +
                $"Top speed  {topSpeed:0.00} m/s   {topSpeed * UnitsPerMetre:0} u/s\n" +
                $"Surface    {angle}\n" +
                $"Tick {movement.settings.tickRate} Hz    FPS {fps:0}\n\n" +
                "<size=12>[1-7] test areas  [R] restart  [F1] HUD  [Esc] cursor</size>";
            GUI.Box(new Rect(12f, 12f, 330f, 170f), text, panel);
        }
    }
}
