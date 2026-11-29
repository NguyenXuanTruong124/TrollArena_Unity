using System.Collections.Generic;
using TrollArena.Client.Combat;
using TrollArena.Shared.Item;
using TrollArena.Shared.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrollArena.Client.Item
{
    // Render-only copy of the actual placed item. Gameplay scripts are never cloned.
    public sealed class ClientItemPlacementPreview : MonoBehaviour
    {
        private const float SurfaceOffset = 0.012f;
        private NetworkPlayerItemUse itemUse;
        private NetworkPlayerInventory inventory;
        private ClientAimController aim;
        private ClientItemUse input;
        private NetworkPlayerState state;
        private NetworkPlayerHealth health;
        private GameObject marker;
        private readonly Dictionary<ItemType, GameObject> ghosts = new Dictionary<ItemType, GameObject>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Mesh> bakedMeshes = new List<Mesh>();

        public bool IsVisible => marker != null && marker.activeSelf;

        private void Awake()
        {
            itemUse = GetComponent<NetworkPlayerItemUse>();
            inventory = GetComponent<NetworkPlayerInventory>();
            aim = GetComponent<ClientAimController>();
            input = GetComponent<ClientItemUse>();
            state = GetComponent<NetworkPlayerState>();
            health = GetComponent<NetworkPlayerHealth>();
        }

        private void LateUpdate()
        {
            if (itemUse == null || !itemUse.IsSpawned || !itemUse.IsOwner ||
                inventory == null || aim == null ||
                (state != null && state.IsActionDisabled) ||
                (health != null && health.Health.Value <= 0))
            {
                Hide();
                return;
            }

            ItemType type = inventory.GetEquippedItem();
            Vector3 point = input != null && input.IsPlacingItem
                ? input.PlacementAimPoint : aim.GetAimPoint();
            if (!itemUse.TryGetPlacementGroundHit(type, point, out RaycastHit hit))
            {
                Hide();
                return;
            }
            ShowAt(type, hit);
        }

        public void ShowAt(ItemType type, RaycastHit hit)
        {
            if ((type != ItemType.Trap && type != ItemType.Banana) || !TryGetGhost(type, out GameObject ghost))
            {
                Hide();
                return;
            }
            if (marker != null && marker != ghost) marker.SetActive(false);
            marker = ghost;
            // The server places these prefabs upright, with their authored root scale.
            marker.transform.SetPositionAndRotation(hit.point + Vector3.up * SurfaceOffset, Quaternion.identity);
            marker.SetActive(true);
        }

        public void Hide()
        {
            if (marker != null) marker.SetActive(false);
        }

        private bool TryGetGhost(ItemType type, out GameObject ghost)
        {
            if (ghosts.TryGetValue(type, out ghost) && ghost != null) return true;
            GameObject prefab = itemUse != null ? itemUse.GetPlacedItemPrefab(type) : null;
            Material template = Resources.Load<Material>("ItemPlacementGhost");
            if (prefab == null || template == null)
            {
                Debug.LogError("[ITEM PREVIEW] Placed item prefab or ghost material is missing.", this);
                enabled = false;
                return false;
            }

            ghost = new GameObject("Local Item Placement Ghost " + type) { layer = 2, hideFlags = HideFlags.DontSave };
            ghost.SetActive(false);
            ghost.transform.localScale = prefab.transform.localScale;
            var materialCache = new Dictionary<Material, Material>();
            CopyVisualNode(prefab.transform, ghost.transform, template, type, materialCache);
            if (ghost.GetComponentsInChildren<MeshRenderer>(true).Length == 0)
            {
                Debug.LogError("[ITEM PREVIEW] Placed item has no renderable mesh.", this);
                Release(ghost);
                ghost = null;
                enabled = false;
                return false;
            }
            ghosts[type] = ghost;
            return true;
        }

        private void CopyVisualNode(Transform source, Transform destination, Material template,
            ItemType type, Dictionary<Material, Material> cache)
        {
            Mesh mesh = null;
            Renderer sourceRenderer = source.GetComponent<MeshRenderer>();
            var filter = source.GetComponent<MeshFilter>();
            if (filter != null && sourceRenderer != null && sourceRenderer.enabled)
                mesh = filter.sharedMesh;
            var skinned = source.GetComponent<SkinnedMeshRenderer>();
            if (skinned != null && skinned.enabled && skinned.sharedMesh != null)
            {
                mesh = new Mesh { name = skinned.sharedMesh.name + " PlacementGhost", hideFlags = HideFlags.DontSave };
                skinned.BakeMesh(mesh);
                bakedMeshes.Add(mesh);
                sourceRenderer = skinned;
            }
            if (mesh != null && sourceRenderer != null)
            {
                destination.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = destination.gameObject.AddComponent<MeshRenderer>();
                var originals = sourceRenderer.sharedMaterials;
                var replacements = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int i = 0; i < replacements.Length; i++)
                {
                    Material original = originals.Length == 0 ? null : originals[Mathf.Min(i, originals.Length - 1)];
                    if (original == null || !cache.TryGetValue(original, out Material replacement))
                    {
                        replacement = new Material(template) { hideFlags = HideFlags.DontSave };
                        replacement.SetColor("_GhostTint", type == ItemType.Trap
                            ? new Color(0.12f, 0.65f, 1f, 0.42f) : new Color(0.85f, 0.7f, 0.12f, 0.42f));
                        if (original != null)
                        {
                            string textureProperty = original.HasProperty("_BaseMap") ? "_BaseMap" :
                                original.HasProperty("_MainTex") ? "_MainTex" : null;
                            if (textureProperty != null)
                            {
                                replacement.SetTexture("_BaseMap", original.GetTexture(textureProperty));
                                replacement.SetTextureScale("_BaseMap", original.GetTextureScale(textureProperty));
                                replacement.SetTextureOffset("_BaseMap", original.GetTextureOffset(textureProperty));
                            }
                            if (original.HasProperty("_BaseColor")) replacement.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                            else if (original.HasProperty("_Color")) replacement.SetColor("_BaseColor", original.GetColor("_Color"));
                            cache[original] = replacement;
                        }
                        materials.Add(replacement);
                    }
                    replacements[i] = replacement;
                }
                renderer.sharedMaterials = replacements;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            foreach (Transform child in source)
            {
                if (!child.gameObject.activeSelf) continue;
                var copy = new GameObject(child.name) { layer = 2, hideFlags = HideFlags.DontSave };
                copy.transform.SetParent(destination, false);
                copy.transform.localPosition = child.localPosition;
                copy.transform.localRotation = child.localRotation;
                copy.transform.localScale = child.localScale;
                CopyVisualNode(child, copy.transform, template, type, cache);
            }
        }

        private void OnDisable() => Hide();

        private static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }

        private void OnDestroy()
        {
            foreach (GameObject ghost in ghosts.Values) Release(ghost);
            foreach (Material material in materials) Release(material);
            foreach (Mesh mesh in bakedMeshes) Release(mesh);
        }
    }
}
