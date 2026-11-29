using TrollArena.Client.Combat;
using TrollArena.Shared.Item;
using TrollArena.Shared.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrollArena.Client.Item
{
    // Local-only ground shadow; never adds a collider or changes network state.
    public sealed class ClientItemPlacementPreview : MonoBehaviour
    {
        private const float SurfaceOffset = 0.025f;
        private NetworkPlayerItemUse itemUse;
        private NetworkPlayerInventory inventory;
        private ClientAimController aim;
        private ClientItemUse input;
        private NetworkPlayerState state;
        private NetworkPlayerHealth health;
        private GameObject marker;
        private Material material;
        private Mesh mesh;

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
            if ((type != ItemType.Trap && type != ItemType.Banana) || !EnsureMarker())
            {
                Hide();
                return;
            }
            Vector3 normal = hit.normal.sqrMagnitude > 0.001f ? hit.normal : Vector3.up;
            marker.transform.SetPositionAndRotation(hit.point + normal * SurfaceOffset,
                Quaternion.FromToRotation(Vector3.up, normal));
            float diameter = type == ItemType.Trap ? 1.6f : 1.1f;
            marker.transform.localScale = new Vector3(diameter, 1f, diameter);
            material.SetFloat("_Banana", type == ItemType.Banana ? 1f : 0f);
            material.SetColor("_BaseColor", type == ItemType.Trap
                ? new Color(0.035f, 0.18f, 0.28f, 0.85f)
                : new Color(0.24f, 0.12f, 0.015f, 0.85f));
            marker.SetActive(true);
        }

        public void Hide()
        {
            if (marker != null) marker.SetActive(false);
        }

        private bool EnsureMarker()
        {
            if (marker != null) return true;
            Material template = Resources.Load<Material>("ItemPlacementShadow");
            if (template == null)
            {
                Debug.LogError("[ITEM PREVIEW] Missing Resources/ItemPlacementShadow material.", this);
                enabled = false;
                return false;
            }
            material = new Material(template) { hideFlags = HideFlags.DontSave };
            mesh = new Mesh { name = "LocalItemPlacementShadow", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            marker = new GameObject("Local Item Placement Shadow") { layer = 2, hideFlags = HideFlags.DontSave };
            marker.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = marker.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            marker.SetActive(false);
            return true;
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (marker != null) Destroy(marker);
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }
    }
}
