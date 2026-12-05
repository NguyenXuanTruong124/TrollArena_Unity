using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Cosmetics.ReinyV1;
using TrollArena.Client.Auth;

namespace TrollArena.Client.UI
{
    public class LobbyPlayerSlotUI : MonoBehaviour
    {
        [Header("UI Text & Badges")]
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image avatar;
        [SerializeField] private TrollArena.Client.Profile.AvatarDatabaseSO avatarDatabase;

        [Header("Host Crown")]
        [Tooltip("Icon vương miện hiển thị cạnh tên khi là Host")]
        [SerializeField] private GameObject crownIcon;

        [Header("Status Badges")]
        [Tooltip("Badge/Nút xanh lá khi người chơi đã READY")]
        [SerializeField] private GameObject readyBadge;
        [Tooltip("Badge/Nút xanh dương khi người chơi WAITING")]
        [SerializeField] private GameObject waitingBadge;

        [Header("3D Character Model")]
        [Tooltip("GameObject chú tuần lộc Reiny 3D")]
        [SerializeField] private GameObject characterModel;
        [Tooltip("Renderer trên nhân vật để đổi Material skin (tự động tìm nếu để trống)")]
        [SerializeField] private SkinnedMeshRenderer characterRenderer;
        [Tooltip("Danh mục Skin Reiny (tự động load từ Resources nếu để trống)")]
        [SerializeField] private ReinySkinCatalog skinCatalog;
        [SerializeField] private Material defaultSkinMaterial;

        [Header("Settings")]
        [Tooltip("Ẩn cả bục/slot khi không có người chơi")]
        [SerializeField] private bool hideOnClear = true;

        private void Awake()
        {
            if (skinCatalog == null)
            {
                skinCatalog = Resources.Load<ReinySkinCatalog>("ReinySkinCatalog");
            }
            CacheDefaultRendererAndMaterial();
            FreezeCharacterModel();
        }

        private void CacheDefaultRendererAndMaterial()
        {
            if (characterRenderer == null && characterModel != null)
            {
                characterRenderer = characterModel.GetComponentInChildren<SkinnedMeshRenderer>();
            }

            if (characterRenderer != null && defaultSkinMaterial == null && characterRenderer.sharedMaterials != null && characterRenderer.sharedMaterials.Length > 0)
            {
                defaultSkinMaterial = characterRenderer.sharedMaterials[0];
            }
        }

        private void FreezeCharacterModel()
        {
            if (characterModel == null) return;

            // 1. Tắt CharacterController để không bị trọng lực kéo rơi
            var cc = characterModel.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            // 2. Tắt ReinyController để không nhận input di chuyển hay phím nhảy
            foreach (var mb in characterModel.GetComponentsInChildren<MonoBehaviour>())
            {
                if (mb != null && (mb.GetType().Name == "ReinyController" || mb.GetType().Name.Contains("Locomotion")))
                {
                    mb.enabled = false;
                }
            }

            // 3. Đưa Animator về trạng thái đứng yên thở nhẹ (Idle)
            var anim = characterModel.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.SetFloat("Speed", 0f);
                anim.SetBool("Grounded", true);
                anim.Play("Locomotion", 0, 0f);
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

            // Bật slot UI
            gameObject.SetActive(true);

            // Cập nhật Model 3D ngoài Scene
            UpdateCharacterModel(avatarId, isLocalPlayer);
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
            FreezeCharacterModel();

            CacheDefaultRendererAndMaterial();

            if (characterRenderer == null) return;

            // 1. Ưu tiên lấy skin đã trang bị từ AuthManager nếu là người chơi hiện tại (Local)
            string skinId = null;
            if (isLocalPlayer && AuthManager.Instance?.CurrentUser != null)
            {
                skinId = AuthManager.Instance.CurrentUser.equippedSkin;
            }

            // 2. Nếu chưa có hoặc là người chơi khác (Remote), đọc từ avatarId Server gửi về
            if (string.IsNullOrEmpty(skinId))
            {
                skinId = avatarId;
            }

            // Nếu không có skin hoặc là mặc định -> gán skin nâu mặc định
            if (string.IsNullOrEmpty(skinId) || skinId == "reiny_default" || skinId == "avatar_01")
            {
                ApplyMaterial(defaultSkinMaterial);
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
                    ApplyMaterial(skinDef.Material);
                    Debug.Log($"[LOBBY SLOT] ✅ Đã hiển thị skin '{skinDef.DisplayName}' cho nhân vật 3D!");
                    return;
                }
            }

            ApplyMaterial(defaultSkinMaterial);
        }

        private void ApplyMaterial(Material mat)
        {
            if (characterRenderer == null || mat == null) return;

            if (characterRenderer.sharedMaterials != null && characterRenderer.sharedMaterials.Length > 0)
            {
                Material[] mats = characterRenderer.materials;
                mats[0] = mat;
                characterRenderer.materials = mats;
            }
            else
            {
                characterRenderer.material = mat;
            }
        }
    }
}
