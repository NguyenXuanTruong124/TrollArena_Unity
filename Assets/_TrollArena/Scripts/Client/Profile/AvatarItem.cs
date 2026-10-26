using System;
using UnityEngine;

namespace TrollArena.Client.Profile
{
    [Serializable]
    public class AvatarItem
    {
        [Tooltip("ID duy nhất của avatar (vd: avatar_01, avatar_02). Server sẽ lưu chuỗi ID này.")]
        public string avatarId;

        [Tooltip("Tên đại diện của avatar (vd: Troll Băng, Chiến Binh)")]
        public string avatarName;

        [Tooltip("Sprite ảnh đại diện để hiển thị lên UI")]
        public Sprite avatarSprite;

        [Tooltip("Mô tả ngắn (tùy chọn)")]
        public string description;
    }
}
