using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Flow;

namespace Vanth.Carry
{
    /// <summary>
    /// Eight slots. Key 1: empty hands. Keys 2 to 9: slots 1 to 8. A new item takes the first free slot; the same item is never taken twice.
    /// It makes itself when the game starts and stays through all scenes; no scene and no player prefab had to be changed for it. Until the
    /// first item is found nothing is shown and the keys do nothing. What is carried is kept in PlayerPrefs (VANTH.Inventory.*) and goes
    /// when a new journey begins (CitadelSave.Clear). A scene played on its own, without the game around it, keeps nothing.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class Inventory : MonoBehaviour
    {
        public const int Slots = 8;
        const string P = "VANTH.Inventory.";

        public static Inventory Instance { get; private set; }
        /// <summary>For tests: a number key pressed on the next frame (1 to 9).</summary>
        public static int SimulateKey;

        public ItemCatalog Catalog { get; private set; }
        /// <summary>0: empty hands. 1 to 8: that slot, whether something is in it or not.</summary>
        public int Selected { get; private set; }
        public ItemDefinition Equipped => Selected == 0 ? null : slots[Selected - 1];
        /// <summary>What is really in the hands just now (it may still be on its way up or down).</summary>
        public HeldItem InHand { get; private set; }
        public Camera Eye { get; private set; }
        public PlayerMovement Player { get; private set; }
        public PlayerInputReader Reader { get; private set; }
        public PlayerCameraController Look { get; private set; }
        public bool Empty { get { foreach (var s in slots) if (s) return false; return true; } }
        /// <summary>The slot that was chosen or filled last changed: the strip shows itself.</summary>
        public event Action Changed;
        public event Action<ItemDefinition, int> Added;

        readonly ItemDefinition[] slots = new ItemDefinition[Slots]; readonly HeldItem[] made = new HeldItem[Slots];
        AmberHeld amber; bool amberOff; float look; Vector3 lightAt;

        /// <summary>Only the real game is kept. The station or the district played on its own (their preview players) begins anew every time.</summary>
        public static bool Keep => GameFlow.Instance != null && SceneManager.GetSceneAt(0).name != Vanth.PostArtifact.StationRoot.SceneName && !Vanth.District.DistrictStage.Preview && !Vanth.Health.HealthStage.Preview;
        /// <summary>The player can act: not in a menu, not in a cut, not led by something else.</summary>
        public static bool Playing => GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Make()
        {
            var c = Resources.Load<ItemCatalog>("VanthItems"); if (!c || Instance) return;
            var g = new GameObject("Inventory"); DontDestroyOnLoad(g); Instance = g.AddComponent<Inventory>(); Instance.Catalog = c; g.AddComponent<InventoryStrip>();
            SceneManager.sceneLoaded += Instance.Loaded;
        }

        void OnDestroy() { SceneManager.sceneLoaded -= Loaded; if (Instance == this) Instance = null; }

        void Loaded(Scene s, LoadSceneMode mode) { if (mode == LoadSceneMode.Single) { Drop(); if (Keep) Load(); } }

        // ---- what is carried
        public ItemDefinition this[int slot] => slot >= 1 && slot <= Slots ? slots[slot - 1] : null;
        /// <summary>1 to 8, or 0 when it is not carried.</summary>
        public int SlotOf(string id) { for (int i = 0; i < Slots; i++) if (slots[i] && slots[i].id == id) return i + 1; return 0; }
        public bool Has(string id) => SlotOf(id) > 0;

        /// <summary>Puts it into the first free slot and says which. Already carried: its slot, nothing else happens. 0: all eight are full.</summary>
        public int Add(ItemDefinition item)
        {
            if (!item) return 0; int at = SlotOf(item.id); if (at > 0) return at;
            for (int i = 0; i < Slots; i++) if (!slots[i]) { slots[i] = item; Save(); Added?.Invoke(item, i + 1); Changed?.Invoke(); return i + 1; }
            return 0;
        }

        /// <summary>0: empty hands. 1 to 8: that slot. An empty slot leaves the hands empty.</summary>
        public void Select(int slot)
        {
            slot = Mathf.Clamp(slot, 0, Slots); bool other = slot != Selected; Selected = slot; if (other) Save(); Changed?.Invoke();
        }

        /// <summary>A new journey: nothing is carried.</summary>
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(P + "Items"); PlayerPrefs.DeleteKey(P + "Selected");
            if (Instance) { Instance.Drop(); Array.Clear(Instance.slots, 0, Slots); Instance.Selected = 0; Instance.Changed?.Invoke(); }
        }

        void Save()
        {
            if (!Keep) return; var b = new StringBuilder(); for (int i = 0; i < Slots; i++) { if (i > 0) b.Append(','); if (slots[i]) b.Append(slots[i].id); }
            PlayerPrefs.SetString(P + "Items", b.ToString()); PlayerPrefs.SetInt(P + "Selected", Selected); PlayerPrefs.Save();
        }

        void Load()
        {
            var ids = PlayerPrefs.GetString(P + "Items", "").Split(','); for (int i = 0; i < Slots; i++) slots[i] = i < ids.Length && ids[i] != "" ? Catalog.Find(ids[i]) : null;
            Selected = Mathf.Clamp(PlayerPrefs.GetInt(P + "Selected", 0), 0, Slots); Changed?.Invoke();
        }

        // ---- the hands
        /// <summary>Lets go of everything that belongs to the scene that is leaving.</summary>
        void Drop()
        {
            for (int i = 0; i < Slots; i++) { if (made[i]) Destroy(made[i].gameObject); made[i] = null; }
            InHand = null; Eye = null; Player = null; Reader = null; Look = null; Amber(true); amber = null; look = 0f;
        }

        void Find()
        {
            if (Eye && Player) return; if (Time.unscaledTime < look) return; look = Time.unscaledTime + 0.25f;
            Look = FindAnyObjectByType<PlayerCameraController>(); if (!Look) return; Eye = Look.playerCamera; Reader = Look.input; Player = Look.movement; amber = FindAnyObjectByType<AmberHeld>();
        }

        void Update()
        {
            Find(); if (Empty) { SimulateKey = 0; return; }
            if (Playing)
            {
                var kb = Keyboard.current;
                for (int i = 0; i <= Slots; i++) if (SimulateKey == i + 1 || (kb != null && kb[Key.Digit1 + i].wasPressedThisFrame)) { Select(i); break; }
            }
            SimulateKey = 0; if (!Eye || !Player) return;

            // one goes down before the other comes up
            var want = Free ? Equipped : null;
            if (InHand && (want == null || InHand.Item != want)) { InHand.Up = false; if (InHand.Height <= 0f) { InHand.gameObject.SetActive(false); InHand = null; } }
            if (!InHand && want != null && want.held)
            {
                int s = SlotOf(want.id) - 1; if (made[s] && made[s].Item != want) { Destroy(made[s].gameObject); made[s] = null; }
                if (!made[s]) { made[s] = Instantiate(want.held, Eye.transform, false); made[s].name = want.held.name; made[s].Give(want, this); }
                InHand = made[s]; InHand.gameObject.SetActive(true);
            }
            if (InHand && want == InHand.Item) InHand.Up = true;
            Amber(!InHand);
        }

        /// <summary>Both hands are the player's own: false in the menu and the introduction, on a ladder, and while something else leads.</summary>
        bool Free => (GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing || GameFlow.Instance.Current == GameFlow.State.Paused)
            && (InHand && InHand.Busy || GameFlow.Instance && GameFlow.Instance.Current == GameFlow.State.Paused || Player.enabled && (!Reader || Reader.enabled));

        /// <summary>The amber shard is carried in the same place: it waits while something else is held. Its light on the walls stays,
        /// but from behind the shoulder: from its own place it would burn on the glove.</summary>
        void Amber(bool on)
        {
            if (!amber || amberOff == !on) return; amberOff = !on; amber.gameObject.SetActive(on); var l = amber.pointLight ? amber.pointLight.transform : Look && Look.cameraPivot ? Look.cameraPivot.Find("EmberLight") : null; if (!l) return;      // the station takes the light from the shard, but it is still there
            if (on) l.localPosition = lightAt; else { lightAt = l.localPosition; if (Eye) l.position = Eye.transform.TransformPoint(0.2f, 0.5f, -1.7f); }
        }
    }
}
