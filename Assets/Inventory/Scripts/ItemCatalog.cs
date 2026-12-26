using UnityEngine;

namespace Vanth.Carry
{
    /// <summary>All items there are, so that a save (which only knows their ids) can be read again. One asset: Resources/VanthItems.</summary>
    [CreateAssetMenu(menuName = "VANTH/Item catalog", fileName = "VanthItems")]
    public class ItemCatalog : ScriptableObject
    {
        public ItemDefinition[] items = new ItemDefinition[0];
        public ItemDefinition Find(string id) { foreach (var i in items) if (i && i.id == id) return i; return null; }
    }
}
