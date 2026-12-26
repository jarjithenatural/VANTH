using UnityEngine;
using Vanth.Flow;

namespace Vanth.Carry
{
    /// <summary>
    /// One kind of thing the player can carry. A new item needs three things: an asset of this type, a prefab with a HeldItem on it, and a
    /// place in Resources/VanthItems. Nothing in the inventory itself has to be changed.
    /// </summary>
    [CreateAssetMenu(menuName = "VANTH/Item", fileName = "Item_")]
    public class ItemDefinition : ScriptableObject
    {
        [Tooltip("Written into the save. Never change it once players have it.")] public string id;
        public string nameEnglish, nameGeorgian;
        [Tooltip("White on transparent, shown small in the slot.")] public Texture2D icon;
        [Tooltip("What the hands hold when it is chosen.")] public HeldItem held;

        public string Title => Loc.IsGeorgian && !string.IsNullOrEmpty(nameGeorgian) ? nameGeorgian : nameEnglish;
    }
}
