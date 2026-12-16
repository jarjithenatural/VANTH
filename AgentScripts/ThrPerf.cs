using UnityEngine; using System.Threading.Tasks; using System.Text;
public static class ThrPerf
{
    // average fps and 1% low over `secs` at each spot, camera held still (stalker parked far away)
    public static async Task<string> Run(float secs = 5f)
    {
        var sb = new StringBuilder($"{SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height}\n");
        var cam = Camera.main; var pl = Object.FindAnyObjectByType<Parkour.Player.PlayerMovement>();
        var spots = new (string n, Vector3 p, float yaw)[] { ("entrance", new Vector3(-6f, 1.7f, -106f), 14f), ("hall", new Vector3(-10f, 1.7f, 4f), 28f), ("corridor", new Vector3(0f, 1.7f, 172f), 0f) };
        foreach (var s in spots)
        {
            if (pl) { pl.transform.position = s.p - Vector3.up * 1.6f; }
            await Task.Yield();
            cam.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
            for (float t = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < t;) await Task.Yield();
            var dts = new System.Collections.Generic.List<float>();
            for (float t = Time.realtimeSinceStartup + secs; Time.realtimeSinceStartup < t;) { await Task.Yield(); dts.Add(Time.unscaledDeltaTime); }
            dts.Sort(); float avg = 0f; foreach (var d in dts) avg += d; avg /= dts.Count;
            float low = dts[Mathf.Clamp((int)(dts.Count * 0.99f), 0, dts.Count - 1)];
            sb.AppendLine($"{s.n}: {1f / avg:0} fps avg ({avg * 1000f:0.00} ms), 1% low {1f / low:0} fps");
        }
        return sb.ToString();
    }
}
