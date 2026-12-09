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

        public Sprite GetAvatarSprite(string avatarId, AvatarType type = AvatarType.Circle)
        {
            if (string.IsNullOrWhiteSpace(avatarId))
            {
                avatarId = defaultAvatarId;
            }

            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == avatarId)
                {
                    Sprite s = avatars[i].GetSprite(type);
                    if (s != null) return s;
                }
            }

            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i] != null && avatars[i].avatarId == defaultAvatarId)
                {
                    Sprite s = avatars[i].GetSprite(type);
                    if (s != null) return s;
                }
            }

            if (avatars.Count > 0 && avatars[0] != null)
            {
                Sprite s = avatars[0].GetSprite(type);
                if (s != null) return s;
            }

            return defaultFallbackSprite;
        }

        public Sprite GetCircleAvatar(string avatarId) => GetAvatarSprite(avatarId, AvatarType.Circle);
        public Sprite GetSquareAvatar(string avatarId) => GetAvatarSprite(avatarId, AvatarType.Square);
        public Sprite GetFramedAvatar(string avatarId) => GetAvatarSprite(avatarId, AvatarType.Framed);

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
