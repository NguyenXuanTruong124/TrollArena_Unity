using UnityEngine;

namespace TrollArena.Cosmetics.ReinyV1
{
    [CreateAssetMenu(menuName = "Troll Arena/Reiny/Skin")]
    public sealed class ReinySkinDefinition : ScriptableObject
    {
        [SerializeField] private string skinId;
        [SerializeField] private string displayName;
        [SerializeField] private Material material;
        [SerializeField] private Sprite thumbnail;
        [SerializeField] private Sprite shopThumbnail;
        [SerializeField] private GameObject previewPrefab;
        public string SkinId => skinId;
        public string DisplayName => displayName;
        public Material Material => material;
        public Sprite Thumbnail => thumbnail;
        public Sprite ShopThumbnail => shopThumbnail != null ? shopThumbnail : thumbnail;
        public GameObject PreviewPrefab => previewPrefab;

#if UNITY_EDITOR
        public void Configure(string id, string title, Material skinMaterial, Sprite icon, GameObject prefab)
        { skinId = id; displayName = title; material = skinMaterial; thumbnail = icon; previewPrefab = prefab; }
#endif
    }
}
