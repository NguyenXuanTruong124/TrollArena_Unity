using System;
using UnityEngine;

namespace TrollArena.Client.Profile
{
    public enum AvatarType
    {
        Circle, // Dùng cho Menu chính, Lobby phòng chờ, trong trận và kết thúc trận
        Square, // Dùng cho bảng Profile Panel
        Framed  // Dùng cho bảng chọn avatar (ChangeAvatarPanel) có khung sẵn
    }

    [Serializable]
    public class AvatarItem
    {
        [Tooltip("ID duy nhất của avatar (vd: avatar_01, avatar_02). Server chỉ lưu 1 chuỗi ID này.")]
        public string avatarId;

        [Tooltip("Tên hiển thị của avatar (vd: Tuần Lộc, Troll Tuyết)")]
        public string avatarName;

        [Tooltip("Ảnh tròn (dùng hiển thị ở Menu chính, Lobby, trong trận và kết thúc trận)")]
        public Sprite circleSprite;

        [Tooltip("Ảnh vuông (dùng hiển thị ở bảng Profile)")]
        public Sprite squareSprite;

        [Tooltip("Ảnh có khung sẵn (dùng hiển thị ở bảng chọn avatar ChangeAvatarPanel)")]
        public Sprite framedSprite;

        [Tooltip("Ảnh đại diện dự phòng (nếu để trống circleSprite/squareSprite/framedSprite)")]
        public Sprite avatarSprite;

        [Tooltip("Mô tả ngắn (tùy chọn)")]
        public string description;

        /// <summary>
        /// Lấy Sprite tương ứng theo định dạng Tròn, Vuông hoặc Có Khung Sẵn
        /// </summary>
        public Sprite GetSprite(AvatarType type = AvatarType.Circle)
        {
            switch (type)
            {
                case AvatarType.Circle:
                    if (circleSprite != null) return circleSprite;
                    if (avatarSprite != null) return avatarSprite;
                    return squareSprite != null ? squareSprite : framedSprite;

                case AvatarType.Square:
                    if (squareSprite != null) return squareSprite;
                    if (avatarSprite != null) return avatarSprite;
                    return framedSprite != null ? framedSprite : circleSprite;

                case AvatarType.Framed:
                    if (framedSprite != null) return framedSprite;
                    if (squareSprite != null) return squareSprite;
                    if (avatarSprite != null) return avatarSprite;
                    return circleSprite;

                default:
                    return avatarSprite;
            }
        }
    }
}
