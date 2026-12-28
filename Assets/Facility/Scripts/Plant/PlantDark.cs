using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanth.Facility
{
    /// <summary>The picture goes dark, and stays so until the next scene is there.</summary>
    public class PlantDark : MonoBehaviour
    {
        float a, loud = 1f; bool waits; void Awake() => DontDestroyOnLoad(gameObject); void OnDestroy() { SceneManager.sceneLoaded -= There; if (waits) AudioListener.volume = loud; } public IEnumerator Go(float s) { loud = AudioListener.volume; waits = true; for (; a < 1f; a += Time.deltaTime / s) { AudioListener.volume = loud * (1f - a); yield return null; } a = 1f; SceneManager.sceneLoaded += There; } void There(Scene s, LoadSceneMode m) { SceneManager.sceneLoaded -= There; AudioListener.volume = loud; waits = false; StartCoroutine(Out()); } IEnumerator Out() { yield return null; for (; a > 0f; a -= Time.unscaledDeltaTime / 1.2f) yield return null; Destroy(gameObject); }
        void OnGUI() { if (Event.current.type != EventType.Repaint) return; GUI.depth = -200; var c = GUI.color; GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(a)); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = c; }
    }
}
