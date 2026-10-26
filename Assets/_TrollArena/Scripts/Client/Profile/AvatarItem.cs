using System;
using UnityEngine;

namespace TrollArena.Client.Profile
{
    public enum AvatarType
    {
        Circle, // Dùng cho Menu chính và Lobby game
        Square  // Dùng cho Profile Panel và lưới chọn Avatar
    }

    [Serializable]
    public class AvatarItem
    {
        [Tooltip("ID duy nhất của avatar (vd: avatar_01, avatar_02). Server chỉ lưu 1 chuỗi ID này.")]
        public string avatarId;

        [Tooltip("Tên hiển thị của avatar (vd: Tuần Lộc, Troll Tuyết)")]
        public string avatarName;

        [Tooltip("Ảnh tròn (dùng hiển thị ở Menu chính và Lobby phòng chờ)")]
        public Sprite circleSprite;

        [Tooltip("Ảnh vuông (dùng hiển thị ở bảng Profile và các ô chọn avatar)")]
        public Sprite squareSprite;

        [Tooltip("Ảnh đại diện dự phòng (nếu để trống circleSprite/squareSprite)")]
        public Sprite avatarSprite;

        [Tooltip("Mô tả ngắn (tùy chọn)")]
        public string description;

        /// <summary>
        /// Lấy Sprite tương ứng theo định dạng Tròn hoặc Vuông
        /// </summary>
        public Sprite GetSprite(AvatarType type = AvatarType.Circle)
        {
            if (type == AvatarType.Circle)
            {
                if (circleSprite != null) return circleSprite;
                if (avatarSprite != null) return avatarSprite;
                return squareSprite;
            }
            else
            {
                if (squareSprite != null) return squareSprite;
                if (avatarSprite != null) return avatarSprite;
                return circleSprite;
            }
        }
    }
}
