using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The lift to the laboratories. It moves only with ventilation. Doors open, the player steps in, presses, and the next scene follows in the dark.</summary>
    public class PlantLift : MonoBehaviour
    {
        public PlantButton call, ride; public Transform doorA, doorB, pointer; public BoxCollider shut; public Renderer pilot; public PlantGlow glow; public Light cabin; public Renderer cabinLamp; public AudioSource hum; public AudioClip doors, arrive, thud, refuse; public string next = "Assets/Scenes/Facility/Facility_Laboratories.unity"; public Bounds car; [Tooltip("For tests: stops before the next scene is loaded.")] public bool stay;
        public bool Open { get; private set; } public bool Gone { get; private set; } float o, at = 72f, to = 72f; Vector3 a0, b0; float light;
        void Start() { a0 = doorA.localPosition; b0 = doorB.localPosition; call.Can = () => !Open; call.pressed.AddListener(Call); ride.Can = () => Open && !Gone; ride.pressed.AddListener(() => StartCoroutine(Ride())); light = cabin ? cabin.intensity : 0f; Lamp(false); }
        void Lamp(bool on) { if (cabin) cabin.enabled = on; if (cabinLamp) glow.Set(cabinLamp, on ? new Color(2.6f, 2.45f, 2.1f) * 2.4f : Color.black); }
        /// <summary>The pointer goes to another floor and comes back: nobody called it.</summary>
        public void Wander() => StartCoroutine(Wandering()); IEnumerator Wandering() { if (hum) { hum.volume = 0.32f; hum.Play(); } to = 36f; yield return new WaitForSeconds(4.4f); to = 72f; yield return new WaitForSeconds(2.8f); if (hum) hum.Stop(); if (thud) ThresholdSfx.At(thud, doorA.position + Vector3.down * 0.5f, 0.35f, 3f, 50f, 0.8f); }
        void Call() { if (!PlantStage.Now.Air) { if (refuse) ThresholdSfx.At(refuse, call.FocusPoint, 0.45f, 1.2f, 20f); DoubleHud.Say("pla.noair"); return; } StartCoroutine(Come()); }
        IEnumerator Come() { Open = true; glow.Set(pilot, PlantGlow.Amber); if (hum) { hum.volume = 0.4f; hum.Play(); } to = 108f; yield return new WaitForSeconds(3.0f); if (hum) hum.Stop(); if (arrive) ThresholdSfx.At(arrive, doorA.position + Vector3.up * 2f, 0.5f, 2f, 40f); Lamp(true); yield return new WaitForSeconds(0.5f); if (doors) ThresholdSfx.At(doors, doorA.position + Vector3.up, 0.6f, 2f, 40f); yield return Slide(1f, 2.1f); shut.enabled = false; glow.Set(pilot, PlantGlow.Green); }
        IEnumerator Slide(float goal, float s) { float from = o; for (float t = 0f; t < 1f; t += Time.deltaTime / s) { o = Mathf.Lerp(from, goal, Mathf.SmoothStep(0f, 1f, t)); Doors(); yield return null; } o = goal; Doors(); } void Doors() { doorA.localPosition = a0 + Vector3.back * (0.78f * o); doorB.localPosition = b0 + Vector3.forward * (0.78f * o); }
        IEnumerator Ride()
        {
            var p = FindAnyObjectByType<PlayerMovement>(); if (!car.Contains(p.transform.position + Vector3.up)) yield break; Gone = true; shut.enabled = true; if (doors) ThresholdSfx.At(doors, doorA.position + Vector3.up, 0.6f, 2f, 40f); yield return Slide(0f, 2.0f); if (hum) { hum.transform.position = p.transform.position + Vector3.up * 2.4f; hum.volume = 0.5f; hum.Play(); } to = 144f; yield return new WaitForSeconds(2.2f);
            var f = new GameObject("Dark").AddComponent<PlantDark>(); yield return f.Go(1.6f); if (stay) yield break;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(next, new LoadSceneParameters(LoadSceneMode.Single));      // the facility's scenes are not in the build list yet
#else
            SceneManager.LoadSceneAsync(next, LoadSceneMode.Single);
#endif
        }
        void Update() { at = Mathf.MoveTowards(at, to, Time.deltaTime * 14f); if (pointer) pointer.localRotation = Quaternion.Euler(0f, 0f, 90f - at); }
    }
}
