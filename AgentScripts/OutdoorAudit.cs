using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

// Outdoor visual upgrade guard: a fingerprint of everything gameplay depends on in the outdoor scene (every
// transform's path, position, rotation, scale and active state; every collider's type, bounds, trigger flag and
// physics material). Run before and after the upgrade: the two must match exactly.
public static class OutdoorAudit
{
    public static string Fingerprint(string outFile)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var lines = new List<string>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponentInParent<Camera>(true) != null && t.GetComponent<Camera>() != null) { }
                string path = t.name; for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
                var sb = new StringBuilder(path);
                sb.Append($" a{(t.gameObject.activeSelf ? 1 : 0)} p{t.localPosition.ToString("F4")} r{t.localRotation.ToString("F5")} s{t.localScale.ToString("F4")}");
                foreach (var c in t.GetComponents<Collider>())
                    sb.Append($" | {c.GetType().Name} e{(c.enabled ? 1 : 0)} t{(c.isTrigger ? 1 : 0)} b{c.bounds.center.ToString("F3")}{c.bounds.size.ToString("F3")} m{(c.sharedMaterial ? c.sharedMaterial.name : "-")}");
                lines.Add(sb.ToString());
            }
        lines.Sort(System.StringComparer.Ordinal);
        File.WriteAllLines(outFile, lines);
        int colliders = 0; foreach (var l in lines) colliders += l.Split('|').Length - 1;
        return $"{scene.path}: {lines.Count} transforms, {colliders} colliders -> {outFile}";
    }
}
