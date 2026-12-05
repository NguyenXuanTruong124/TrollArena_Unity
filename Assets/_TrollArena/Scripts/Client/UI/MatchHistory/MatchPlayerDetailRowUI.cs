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

        [Tooltip("Text hiển thị số coin thưởng nhận được (+100, +50, +0...)")]
        [SerializeField] private TextMeshProUGUI rewardCoinText;

        [Tooltip("Vùng nền highlight (Highlight_BG - vàng cho YOU ở FFA, đỏ/xanh theo đội ở 2V2)")]
        [SerializeField] private GameObject highlightBackground;

        [Header("2V2 Team Highlight Sprites")]
        [Tooltip("Ảnh detail_highlight màu Đỏ cho Team Red (TEAM_A)")]
        [SerializeField] private Sprite redTeamHighlightSprite;

        [Tooltip("Ảnh detail_highlight màu Xanh cho Team Blue (TEAM_B)")]
        [SerializeField] private Sprite blueTeamHighlightSprite;

        [Tooltip("Màu phủ tạm nếu chưa gán sprite Đỏ trong Inspector")]
        [SerializeField] private Color redFallbackTint = new Color(1f, 0.45f, 0.45f, 1f);

        [Tooltip("Màu phủ tạm nếu chưa gán sprite Xanh trong Inspector")]
        [SerializeField] private Color blueFallbackTint = new Color(0.45f, 0.72f, 1f, 1f);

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

        private Image highlightImage;
        private Sprite defaultHighlightSprite;
        private Color defaultHighlightColor = Color.white;
        private bool highlightCached = false;

        private void CacheHighlightDefaults()
        {
            if (highlightCached || highlightBackground == null) return;
            highlightImage = highlightBackground.GetComponent<Image>();
            if (highlightImage != null)
            {
                defaultHighlightSprite = highlightImage.sprite;
                defaultHighlightColor = highlightImage.color;
            }
            highlightCached = true;
        }

        public void Setup(MatchPlayerRecordData player, bool isSelf, bool is2v2 = false)
        {
            if (player == null) return;

            CacheHighlightDefaults();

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

            // 3. Điểm số & Thứ hạng chữ
            if (scoreText != null)
            {
                scoreText.text = player.score.ToString();
            }
            if (rankText != null)
            {
                rankText.text = "#" + player.rank;
                if (rankImage != null) rankImage.enabled = false;
            }

            // 4. Số Coin thưởng nhận được trên từng dòng người chơi
            if (rewardCoinText != null)
            {
                rewardCoinText.text = $"+{Mathf.Max(0, player.rewardCoins)}";
            }

            // 5. Highlight nền: 2V2 tô Đỏ / Xanh theo team cho cả 4 dòng; FFA chỉ tô Vàng cho YOU
            if (highlightBackground != null)
            {
                bool appliedTeamHighlight = false;
                if (is2v2 && !string.IsNullOrEmpty(player.team))
                {
                    string normalizedTeam = player.team.Trim().ToLowerInvariant();
                    bool isRedTeam = normalizedTeam == "red" || normalizedTeam == "team_a";
                    bool isBlueTeam = normalizedTeam == "blue" || normalizedTeam == "team_b";

                    if (isRedTeam || isBlueTeam)
                    {
                        appliedTeamHighlight = true;
                        highlightBackground.SetActive(true);

                        if (highlightImage != null)
                        {
                            Sprite teamSprite = isRedTeam ? redTeamHighlightSprite : blueTeamHighlightSprite;
                            if (teamSprite != null)
                            {
                                highlightImage.sprite = teamSprite;
                                highlightImage.color = Color.white;
                            }
                            else
                            {
                                highlightImage.sprite = defaultHighlightSprite;
                                highlightImage.color = isRedTeam ? redFallbackTint : blueFallbackTint;
                            }
                        }
                    }
                }

                if (!appliedTeamHighlight)
                {
                    if (highlightImage != null)
                    {
                        highlightImage.sprite = defaultHighlightSprite;
                        highlightImage.color = defaultHighlightColor;
                    }
                    highlightBackground.SetActive(isSelf);
                }
            }
        }
    }
}
