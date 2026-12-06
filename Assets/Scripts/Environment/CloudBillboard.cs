using UnityEngine;

namespace Vanth.Environment
{
    /// <summary>
    /// Turns a cloud quad to face the camera around the world Y axis and drifts it slowly.
    /// Cheap: one transform write per cloud per frame.
    /// </summary>
    public class CloudBillboard : MonoBehaviour
    {
        public Vector3 drift = new Vector3(0.6f, 0f, 0.25f);
        Transform cam;

        void LateUpdate()
        {
            if (cam == null)
            {
                var c = Camera.main;
                if (c == null) return;
                cam = c.transform;
            }
            transform.position += drift * Time.deltaTime;
            Vector3 toCam = cam.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }
    }
}
