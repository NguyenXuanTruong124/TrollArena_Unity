using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.Network;

namespace TrollArena.Client.UI.MatchHistory
{
    /// <summary>
    /// Điều khiển 1 hàng người chơi trong danh sách FINAL RESULT của MATCH DETAILS (Không dùng Avatar, Rank dùng ảnh)
    /// </summary>
    public class MatchPlayerDetailRowUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Ảnh thứ hạng #1, #2, #3, #4 (Text_Rank)")]
        [SerializeField] private Image rankImage;

        [Tooltip("Text tên người chơi (Text_Name)")]
        [SerializeField] private TextMeshProUGUI playerNameText;

        [Tooltip("Text điểm số đạt được (Text_Score)")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI rankText;

        [Tooltip("Vùng nền highlight màu vàng sáng (Highlight_BG - chỉ bật khi là bản thân YOU)")]
        [SerializeField] private GameObject highlightBackground;

        [Header("Rank Sprites (#1 -> #4)")]
        [Tooltip("Ảnh #1: 23_Details_1st")]
        [SerializeField] private Sprite rank1Sprite;

        [Tooltip("Ảnh #2: 24_Details_2nd")]
        [SerializeField] private Sprite rank2Sprite;

        [Tooltip("Ảnh #3: 25_Details_3rd")]
        [SerializeField] private Sprite rank3Sprite;

        [Tooltip("Ảnh #4: 26_Details_4th")]
        [SerializeField] private Sprite rank4Sprite;

        [Header("Name Colors")]
        [SerializeField] private Color selfNameColor = new Color(0.2f, 0.15f, 0.05f); // Chữ đậm khi nằm trên nền vàng YOU
        [SerializeField] private Color otherNameColor = new Color(0.3f, 0.2f, 0.1f);  // Màu chữ người chơi khác

        public void Setup(MatchPlayerRecordData player, bool isSelf)
        {
            if (player == null) return;

            // 1. Thứ hạng (Đổi ảnh 23_Details_1st -> 26_Details_4th)
            if (rankImage != null)
            {
                Sprite targetRankSprite = player.rank switch
                {
                    1 => rank1Sprite != null ? rank1Sprite : MatchDetailsUIController.Instance?.Rank1Sprite,
                    2 => rank2Sprite != null ? rank2Sprite : MatchDetailsUIController.Instance?.Rank2Sprite,
                    3 => rank3Sprite != null ? rank3Sprite : MatchDetailsUIController.Instance?.Rank3Sprite,
                    _ => rank4Sprite != null ? rank4Sprite : MatchDetailsUIController.Instance?.Rank4Sprite
                };

                if (targetRankSprite != null)
                {
                    rankImage.sprite = targetRankSprite;
                    rankImage.color = Color.white;
                    rankImage.enabled = true;
                }
                else
                {
                    rankImage.enabled = false;
                }
            }

            // 2. Tên hiển thị
            if (playerNameText != null)
            {
                playerNameText.text = isSelf ? "YOU" : (!string.IsNullOrEmpty(player.displayName) ? player.displayName : player.username);
                playerNameText.color = isSelf ? selfNameColor : otherNameColor;
            }

            // 3. Điểm số
            if (scoreText != null)
            {
                scoreText.text = player.score.ToString();
            }
            if (rankText != null)
            {
                rankText.text = "#" + player.rank;
                if (rankImage != null) rankImage.enabled = false;
            }

            // 4. Highlight nền vàng cho người chơi hiện tại (19_Details_Highlight)
            if (highlightBackground != null)
            {
                highlightBackground.SetActive(isSelf);
            }
        }
    }
}
