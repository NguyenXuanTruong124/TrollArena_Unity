using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Cosmetics.ReinyV1;

namespace TrollArena.Client.UI
{
    public class LobbyPlayerSlotUI : MonoBehaviour
    {
        [Header("UI Text & Avatar (Legacy)")]
        [SerializeField] private Image avatar;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TrollArena.Client.Profile.AvatarDatabaseSO avatarDatabase;

        [Header("Host Crown")]
        [Tooltip("Icon vương miện hiển thị cạnh tên khi là Host")]
        [SerializeField] private GameObject crownIcon;

        [Header("Status Badges")]
        [Tooltip("Badge xanh lá khi người chơi đã READY")]
        [SerializeField] private GameObject readyBadge;
        [Tooltip("Badge xanh dương khi người chơi WAITING")]
        [SerializeField] private GameObject waitingBadge;

        [Header("3D Character Model")]
        [Tooltip("GameObject nhân vật 3D tương ứng ngoài Scene")]
        [SerializeField] private GameObject characterModel;
        [Tooltip("Renderer trên nhân vật để đổi Material skin (tự động tìm nếu để trống)")]
        [SerializeField] private Renderer characterRenderer;
        [Tooltip("Danh mục Skin Reiny (tự động load từ Resources nếu để trống)")]
        [SerializeField] private ReinySkinCatalog skinCatalog;
        [SerializeField] private Material defaultSkinMaterial;

        [Header("Settings")]
        [Tooltip("Ẩn cả bục khi slot trống")]
        [SerializeField] private bool hideOnClear = true;

        private void Awake()
        {
            if (skinCatalog == null)
            {
                skinCatalog = Resources.Load<ReinySkinCatalog>("ReinySkinCatalog");
            }
            CacheDefaultMaterial();
        }

        private void CacheDefaultMaterial()
        {
            if (characterRenderer == null && characterModel != null)
            {
                characterRenderer = characterModel.GetComponentInChildren<SkinnedMeshRenderer>();
                if (characterRenderer == null)
                {
                    characterRenderer = characterModel.GetComponentInChildren<Renderer>();
                }
            }

            if (characterRenderer != null && defaultSkinMaterial == null)
            {
                defaultSkinMaterial = characterRenderer.sharedMaterial;
            }
        }

        public void SetPlayer(
            string playerName,
            bool isReady,
            bool isHost,
            bool isLocalPlayer,
            string avatarId = null)
        {
            if (playerNameText != null)
            {
                playerNameText.text = playerName;
                if (crownIcon == null && isHost)
                {
                    playerNameText.text += " [HOST]";
                }
                if (isLocalPlayer)
                {
                    playerNameText.text += " [YOU]";
                }
            }

            // Vương miện Host
            if (crownIcon != null)
            {
                crownIcon.SetActive(isHost);
            }

            // Trạng thái Ready / Waiting
            UpdateStatusVisuals(isReady ? "READY" : "WAITING");

            if (avatar != null)
            {
                var db = avatarDatabase != null ? avatarDatabase : TrollArena.Client.Profile.AvatarDatabaseSO.Instance;
                if (db != null)
                {
                    Sprite sprite = db.GetAvatarSprite(avatarId, TrollArena.Client.Profile.AvatarType.Circle);
                    if (sprite != null)
                    {
                        avatar.sprite = sprite;
                        avatar.preserveAspect = true;
                    }
                }
            }

            // Cập nhật Model 3D ngoài Scene
            UpdateCharacterModel(avatarId, isLocalPlayer);

            gameObject.SetActive(true);
        }

        public void UpdateStatusVisuals(string status)
        {
            bool isReady = string.Equals(status, "READY", StringComparison.OrdinalIgnoreCase);

            if (readyBadge != null) readyBadge.SetActive(isReady);
            if (waitingBadge != null) waitingBadge.SetActive(!isReady);

            if (statusText != null)
            {
                statusText.text = status;
            }
        }

        public void Clear()
        {
            if (playerNameText != null) playerNameText.text = "";
            if (statusText != null) statusText.text = "";
            if (crownIcon != null) crownIcon.SetActive(false);
            if (readyBadge != null) readyBadge.SetActive(false);
            if (waitingBadge != null) waitingBadge.SetActive(false);

            if (characterModel != null)
            {
                characterModel.SetActive(false);
            }

            if (hideOnClear)
            {
                gameObject.SetActive(false);
            }
        }

        public void SetStatus(string status)
        {
            UpdateStatusVisuals(status);
        }

        private void UpdateCharacterModel(string avatarId, bool isLocalPlayer)
        {
            if (characterModel == null) return;

            characterModel.SetActive(true);

            CacheDefaultMaterial();

            if (characterRenderer == null) return;

            string skinId = !string.IsNullOrEmpty(avatarId)
                ? avatarId
                : (isLocalPlayer ? TrollArena.Client.Auth.AuthManager.Instance?.CurrentUser?.equippedSkin : null);

            if (string.IsNullOrEmpty(skinId) || skinId == "reiny_default" || skinId == "avatar_01")
            {
                if (defaultSkinMaterial != null)
                {
                    characterRenderer.material = defaultSkinMaterial;
                }
                return;
            }

            if (skinCatalog == null)
            {
                skinCatalog = Resources.Load<ReinySkinCatalog>("ReinySkinCatalog");
            }

            if (skinCatalog != null)
            {
                var skinDef = skinCatalog.Find(skinId);
                if (skinDef != null && skinDef.Material != null)
                {
                    characterRenderer.material = skinDef.Material;
                    return;
                }
            }

            if (defaultSkinMaterial != null)
            {
                characterRenderer.material = defaultSkinMaterial;
            }
        }
    }
}
