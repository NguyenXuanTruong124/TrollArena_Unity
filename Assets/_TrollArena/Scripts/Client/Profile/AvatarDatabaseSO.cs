using System.Collections.Generic;
using UnityEngine;

namespace TrollArena.Client.Profile
{
    [CreateAssetMenu(
        fileName = "AvatarDatabase",
        menuName = "Troll Arena/Avatar Database"
    )]
    public class AvatarDatabaseSO : ScriptableObject
    {
        [Header("Default Avatar")]
        [Tooltip("ID của avatar mặc định khi user chưa chọn hoặc dữ liệu null")]
        [SerializeField] private string defaultAvatarId = "avatar_01";

        [Tooltip("Sprite dự phòng nếu không tìm thấy bất kỳ avatar nào")]
        [SerializeField] private Sprite defaultFallbackSprite;

        [Header("Avatar Collection")]
        [Tooltip("Danh sách các avatar có sẵn trong game")]
        [SerializeField] private List<AvatarItem> avatars = new List<AvatarItem>();

        public IReadOnlyList<AvatarItem> Avatars => avatars;
        public string DefaultAvatarId => defaultAvatarId;

        private static AvatarDatabaseSO cachedInstance;

        /// <summary>
        /// Truy cập nhanh database từ Resources nếu có
        /// </summary>
        public static AvatarDatabaseSO Instance
        {
            get
            {
                if (cachedInstance == null)
                {
                    cachedInstance = Resources.Load<AvatarDatabaseSO>("AvatarDatabase");
                }
                return cachedInstance;
            }
        }

        /// <summary>
        /// Lấy Sprite tương ứng với avatarId. Nếu không thấy, tự trả về avatar mặc định hoặc sprite dự phòng.
        /// </summary>
        public Sprite GetAvatarSprite(string avatarId)
        {
            if (string.IsNullOrWhiteSpace(avatarId))
            {
                avatarId = defaultAvatarId;
            }

            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == avatarId)
                {
                    if (avatars[i].avatarSprite != null)
                        return avatars[i].avatarSprite;
                }
            }

            // Fallback: Tìm avatar default
            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == defaultAvatarId)
                {
                    if (avatars[i].avatarSprite != null)
                        return avatars[i].avatarSprite;
                }
            }

            // Fallback: Lấy avatar đầu tiên có Sprite hợp lệ
            if (avatars.Count > 0 && avatars[0] != null && avatars[0].avatarSprite != null)
            {
                return avatars[0].avatarSprite;
            }

            return defaultFallbackSprite;
        }

        /// <summary>
        /// Lấy toàn bộ thông tin AvatarItem theo avatarId
        /// </summary>
        public AvatarItem GetAvatarItem(string avatarId)
        {
            if (string.IsNullOrWhiteSpace(avatarId))
            {
                avatarId = defaultAvatarId;
            }

            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == avatarId)
                {
                    return avatars[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Kiểm tra xem avatarId có nằm trong danh sách avatar hợp lệ không
        /// </summary>
        public bool Contains(string avatarId)
        {
            if (string.IsNullOrWhiteSpace(avatarId)) return false;
            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == avatarId)
                    return true;
            }
            return false;
        }
    }
}
