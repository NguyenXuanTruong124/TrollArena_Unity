using System;
using UnityEngine;

namespace TrollArena.Cosmetics.ReinyV1
{
    [CreateAssetMenu(menuName = "Troll Arena/Reiny/Skin Catalog")]
    public sealed class ReinySkinCatalog : ScriptableObject
    {
        [SerializeField] private ReinySkinDefinition[] skins = Array.Empty<ReinySkinDefinition>();
        public System.Collections.Generic.IReadOnlyList<ReinySkinDefinition> Skins => skins;
        public ReinySkinDefinition Find(string id)
        {
            foreach (var skin in skins)
                if (skin != null && string.Equals(skin.SkinId, id, StringComparison.Ordinal)) return skin;
            return null;
        }
#if UNITY_EDITOR
        public void Configure(ReinySkinDefinition[] entries) { skins = entries; }
#endif
    }
}
