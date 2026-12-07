using UnityEditor;
using UnityEngine;

namespace Vanth.EditorTools
{
    /// <summary>
    /// VANTH's player motor needs the PhysX 3D physics integration. If the project's
    /// "GameObject SDK" (Project Settings > Physics) ever becomes "None", every collider is ignored
    /// and the player falls through all geometry. This was the root cause of the fall-through bug:
    /// the setting was re-serialized as None, which only took effect after an Editor restart.
    /// On load this guard restores PhysX and tells you to restart (the switch applies on restart).
    /// </summary>
    [InitializeOnLoad]
    static class VanthPhysicsGuard
    {
        const long PhysXBackendId = 4072204805L; // Physics.GetCurrentIntegrationInfo().id for PhysX

        static VanthPhysicsGuard()
        {
            EditorApplication.delayCall += Check;
        }

        [MenuItem("VANTH/Check Physics Integration")]
        static void Check()
        {
            var info = Physics.GetCurrentIntegrationInfo();
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("m_CurrentBackendId");
            if (prop == null) return;

            bool configuredPhysX = prop.longValue == PhysXBackendId;
            if (!configuredPhysX)
            {
                prop.longValue = PhysXBackendId;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            if (info.name == "None" || !configuredPhysX)
                Debug.LogError("[VANTH] 3D physics integration was not PhysX (player would fall through all geometry). " +
                               "PhysX has been selected again in Project Settings > Physics. RESTART the Unity Editor to apply it.");
        }
    }
}
