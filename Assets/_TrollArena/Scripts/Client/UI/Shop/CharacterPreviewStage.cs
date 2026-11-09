using System;
using UnityEngine;
using TrollArena.Cosmetics.ReinyV1;

namespace TrollArena.Client.UI.Shop
{
    /// <summary>
    /// Điều khiển mô hình nhân vật 3D trên bục xem trước (Character Preview Stage).
    /// Hỗ trợ xoay nhân vật 360 độ, đổi skin (material) và chạy animation.
    /// </summary>
    public class CharacterPreviewStage : MonoBehaviour
    {
        public static CharacterPreviewStage Instance { get; private set; }

        [Header("References")]
        [Tooltip("Transform của nhân vật hoặc bục xoay")]
        [SerializeField] private Transform characterPivot;

        [Tooltip("Component quản lý đổi skin cho Reiny (tùy chọn)")]
        [SerializeField] private ReinySkinApplier skinApplier;

        [Tooltip("Renderer chính của nhân vật (nếu không dùng ReinySkinApplier)")]
        [SerializeField] private Renderer targetRenderer;

        [Tooltip("Animator của nhân vật preview")]
        [SerializeField] private Animator animator;

        [Header("Rotation Settings")]
        [Tooltip("Tốc độ xoay khi người dùng kéo chuột / ngón tay")]
        [SerializeField] private float dragRotateSpeed = 0.4f;

        [Tooltip("Tự động xoay chậm khi người dùng không chạm")]
        [SerializeField] private bool autoRotate = false;

        [Tooltip("Tốc độ tự động xoay (độ/giây)")]
        [SerializeField] private float autoRotateSpeed = 15f;

        [Tooltip("Độ mượt khi giảm tốc độ xoay")]
        [SerializeField] private float smoothDampTime = 0.1f;

        private Quaternion initialRotation;
        private float currentVelocity;
        private float targetAngleY;
        private bool isDragging;
        private Material defaultMaterial;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            if (characterPivot != null)
            {
                initialRotation = characterPivot.localRotation;
                targetAngleY = characterPivot.localEulerAngles.y;
            }
            else
            {
                initialRotation = transform.localRotation;
                targetAngleY = transform.localEulerAngles.y;
            }

            if (skinApplier == null)
            {
                skinApplier = GetComponentInChildren<ReinySkinApplier>();
            }

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
                if (targetRenderer == null)
                {
                    targetRenderer = GetComponentInChildren<Renderer>();
                }
            }

            if (targetRenderer != null && targetRenderer.sharedMaterial != null)
            {
                defaultMaterial = targetRenderer.sharedMaterial;
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            ApplyIdleAnimation();
        }

        private void Start()
        {
            ApplyIdleAnimation();
        }

        private void OnEnable()
        {
            ApplyIdleAnimation();
        }

        /// <summary>
        /// Ép nhân vật preview luôn ở trạng thái đứng yên (Idle / Locomotion với Grounded = true)
        /// </summary>
        public void ApplyIdleAnimation()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.SetBool("Grounded", true);
                animator.SetFloat("Speed", 0f);
                animator.SetInteger("MovementPhase", 0);
                animator.Play("Locomotion", 0, 0f);
            }
        }

        private void Update()
        {
            Transform targetTransform = characterPivot != null ? characterPivot : transform;

            if (autoRotate && !isDragging)
            {
                targetAngleY += autoRotateSpeed * Time.deltaTime;
            }

            // Smooth rotation towards targetAngleY
            float currentY = targetTransform.localEulerAngles.y;
            float smoothY = Mathf.SmoothDampAngle(currentY, targetAngleY, ref currentVelocity, smoothDampTime);
            targetTransform.localRotation = Quaternion.Euler(0f, smoothY, 0f);
        }

        /// <summary>
        /// Xoay nhân vật dựa trên khoảng cách kéo ngang (delta X) từ UI.
        /// </summary>
        public void OnDragRotate(float deltaX)
        {
            isDragging = true;
            targetAngleY -= deltaX * dragRotateSpeed;
        }

        /// <summary>
        /// Gọi khi người dùng thả tay / thả chuột.
        /// </summary>
        public void OnEndDrag()
        {
            isDragging = false;
        }

        /// <summary>
        /// Đặt lại hướng quay nhân vật về ban đầu (nhìn thẳng phía trước).
        /// </summary>
        public void ResetRotation()
        {
            targetAngleY = initialRotation.eulerAngles.y;
            currentVelocity = 0f;
            isDragging = false;
        }

        /// <summary>
        /// Khôi phục lại skin gốc (mặc định ban đầu).
        /// </summary>
        public void ResetToDefaultSkin()
        {
            if (targetRenderer != null && defaultMaterial != null)
            {
                targetRenderer.material = defaultMaterial;
            }
        }

        /// <summary>
        /// Đổi skin thông qua Skin ID và ReinySkinCatalog.
        /// </summary>
        public bool SetSkinById(string skinId, ReinySkinCatalog catalog)
        {
            if (string.IsNullOrEmpty(skinId) || skinId == "reiny_default" || skinId == "avatar_01")
            {
                ResetToDefaultSkin();
                return true;
            }

            if (catalog != null)
            {
                var skinDef = catalog.Find(skinId);
                if (skinDef != null)
                {
                    return SetSkin(skinDef);
                }
            }

            return false;
        }

        /// <summary>
        /// Áp dụng bộ skin (ReinySkinDefinition) lên nhân vật xem trước.
        /// </summary>
        public bool SetSkin(ReinySkinDefinition skin)
        {
            if (skin == null) return false;

            if (skinApplier != null)
            {
                return skinApplier.Apply(skin);
            }

            if (targetRenderer != null && skin.Material != null)
            {
                targetRenderer.material = skin.Material;
                return true;
            }

            Debug.LogWarning("[PREVIEW] Chưa gán Renderer hoặc SkinApplier trên CharacterPreviewStage.");
            return false;
        }

        /// <summary>
        /// Áp dụng trực tiếp một Material lên nhân vật.
        /// </summary>
        public bool SetMaterial(Material mat)
        {
            if (mat == null) return false;

            if (targetRenderer != null)
            {
                targetRenderer.material = mat;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Kích hoạt một animation trigger cụ thể (ví dụ: vẫy tay, nhảy múa, emote).
        /// </summary>
        public void PlayAnimationTrigger(string triggerName)
        {
            if (animator != null && !string.IsNullOrEmpty(triggerName))
            {
                animator.SetTrigger(triggerName);
            }
        }

        /// <summary>
        /// Đổi trạng thái tự động xoay.
        /// </summary>
        public void SetAutoRotate(bool enabled)
        {
            autoRotate = enabled;
        }
    }
}
