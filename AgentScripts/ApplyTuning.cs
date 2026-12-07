using UnityEditor;
using UnityEngine;
using Parkour.Player;

public static class ApplyTuning
{
    public static string Run()
    {
        var s = AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/Parkour/Settings/MovementSettings_Default.asset");
        Undo.RecordObject(s, "VANTH tuning");
        s.crouchHeight = 0.9f; s.crouchEyeHeight = 0.6f;
        s.runSpeed = 13f; s.groundAcceleration = 14f; s.friction = 4f; s.stopSpeed = 2.5f; s.crouchSpeed = 5f;
        s.airAcceleration = 30f; s.airSpeedCap = 1.5f; s.gravity = 20f; s.maxVelocity = 120f;
        s.jumpHeight = 1.4f;
        s.slideStartSpeed = 7f; s.slideStopSpeed = 4.5f; s.slideFriction = 0.12f; s.slideBoost = 6f;
        s.slideBoostMaxSpeed = 24f; s.slideBoostCooldown = 0.9f; s.slideTurnRate = 140f; s.slideBrakeFriction = 3f;
        s.slideGravityScale = 1.6f; s.slideBoostRampTime = 0.18f;
        s.wallJumpEnabled = true; s.wallJumpReach = 0.55f; s.wallJumpUpSpeed = 8f; s.wallJumpPush = 6.5f; s.wallJumpForwardBoost = 2f;
        s.wallJumpKeepAlongWall = 1f; s.wallJumpAirBoostTime = 0.35f; s.wallJumpAirBoostCap = 5f; s.wallJumpCooldown = 0.2f;
        s.wallJumpSameWallAngle = 35f; s.wallJumpBufferTime = 0.15f; s.wallMaxNormalY = 0.25f;
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssets();
        return $"run {s.runSpeed} jumpV {s.JumpVelocity:0.00} slideFric {s.slideFriction}";
    }
}
