using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrollArena.Client.Network;

namespace TrollArena.Client.UI.MatchHistory
{
    /// <summary>
    /// Điều khiển 1 hàng hiển thị tóm tắt trận đấu trong danh sách MATCH HISTORY (Dùng ảnh thuần, không cần Text cho Mode/WinLose/Rank)
    /// </summary>
    public class MatchHistoryRowUI : MonoBehaviour
    {
        [Header("UI Image References")]
        [Tooltip("Ảnh hiển thị chế độ chơi (kéo Image chứa 05_History_FFA vào đây)")]
        [SerializeField] private Image modeImage;

        [Tooltip("Ảnh hiển thị kết quả WIN / LOSE (kéo Image chứa 07_History_Win vào đây)")]
        [SerializeField] private Image resultImage;

        [Tooltip("Ảnh hiển thị thứ hạng #1, #2, #3, #4 (kéo Image chứa 23_Details_1st vào đây)")]
        [SerializeField] private Image rankImage;

        [Header("UI Text References")]
        [Tooltip("Text điểm số đạt được")]
        [SerializeField] private TextMeshProUGUI scoreText;

        [Tooltip("Text ngày thi đấu (YYYY-MM-DD)")]
        [SerializeField] private TextMeshProUGUI dateText;

        [Tooltip("Text thời lượng trận đấu (MM:SS)")]
        [SerializeField] private TextMeshProUGUI durationText;

        [Tooltip("Tên map từ dữ liệu trận đấu; trận cũ thiếu dữ liệu hiển thị dấu gạch ngang")]
        [SerializeField] private TextMeshProUGUI mapText;
        [SerializeField] private TextMeshProUGUI rankText;

        [Tooltip("Nút click vào dòng để xem chi tiết trận")]
        [SerializeField] private Button rowButton;

        [Header("Mode Sprites")]
        [Tooltip("Ảnh FFA: 05_History_FFA")]
        [SerializeField] private Sprite ffaSprite;

        [Tooltip("Ảnh 2v2: 06_History_2v2")]
        [SerializeField] private Sprite twoVsTwoSprite;

        [Header("Result Sprites")]
        [Tooltip("Ảnh WIN: 07_History_Win")]
        [SerializeField] private Sprite winSprite;

        [Tooltip("Ảnh LOSE: 08_History_Lose")]
        [SerializeField] private Sprite loseSprite;

        [Header("Rank Sprites (#1 -> #4)")]
        [Tooltip("Ảnh #1: 23_Details_1st")]
        [SerializeField] private Sprite rank1Sprite;

        [Tooltip("Ảnh #2: 24_Details_2nd")]
        [SerializeField] private Sprite rank2Sprite;

        [Tooltip("Ảnh #3: 25_Details_3rd")]
        [SerializeField] private Sprite rank3Sprite;

        [Tooltip("Ảnh #4: 26_Details_4th")]
        [SerializeField] private Sprite rank4Sprite;

        private MatchRecordData matchData;
        private Action<MatchRecordData> onClickCallback;

        private void Awake()
        {
            if (rowButton == null) rowButton = GetComponent<Button>();
            if (rowButton != null)
            {
                rowButton.onClick.RemoveListener(HandleClick);
                rowButton.onClick.AddListener(HandleClick);
            }

            // 1. Tắt raycastTarget trên ảnh phân cách Img_Line (cao 207px) để không tràn sang đè lên các dòng lân cận
            Transform lineTransform = transform.Find("Img_Line");
            if (lineTransform != null && lineTransform.TryGetComponent<Image>(out var lineImg))
            {
                lineImg.raycastTarget = false;
            }

            // 2. Bật Image nền trong suốt của chính MatchHistoryRow (đúng chuẩn 80px) để nhận click chính xác cho riêng dòng này
            if (TryGetComponent<Image>(out var rootImg))
            {
                rootImg.color = new Color(0f, 0f, 0f, 0f);
                rootImg.raycastTarget = true;
                rootImg.enabled = true;

                if (rowButton != null && rowButton.targetGraphic == null)
                {
                    rowButton.targetGraphic = rootImg;
                }
            }
        }

        private void OnDestroy()
        {
            if (rowButton != null)
            {
                rowButton.onClick.RemoveListener(HandleClick);
            }
        }

        public void Setup(MatchRecordData data, Action<MatchRecordData> onClick)
        {
            matchData = data;
            onClickCallback = onClick;

            if (matchData == null) return;

            // 1. Chế độ chơi (Đổi ảnh 05_History_FFA hoặc 06_History_2v2)
            if (modeImage != null)
            {
                bool is2v2 = string.Equals(matchData.gameMode, "2V2", StringComparison.OrdinalIgnoreCase);
                Sprite targetModeSprite = is2v2 ? twoVsTwoSprite : ffaSprite;
                if (targetModeSprite == null && MatchDetailsUIController.Instance != null)
                {
                    targetModeSprite = is2v2 ? MatchDetailsUIController.Instance.TwoVsTwoSprite : MatchDetailsUIController.Instance.FFASprite;
                }

                if (targetModeSprite != null)
                {
                    modeImage.sprite = targetModeSprite;
                    modeImage.color = Color.white;
                    modeImage.enabled = true;
                }
                else
                {
                    modeImage.enabled = false;
                }
            }

            // 2. Kết quả (Đổi ảnh 07_History_Win hoặc 08_History_Lose)
            if (resultImage != null)
            {
                Sprite targetResultSprite = matchData.IsWin ? winSprite : loseSprite;
                if (targetResultSprite == null && MatchDetailsUIController.Instance != null)
                {
                    targetResultSprite = matchData.IsWin ? MatchDetailsUIController.Instance.WinSprite : MatchDetailsUIController.Instance.LoseSprite;
                }

                if (targetResultSprite != null)
                {
                    resultImage.sprite = targetResultSprite;
                    resultImage.color = Color.white;
                    resultImage.enabled = true;
                }
                else
                {
                    resultImage.enabled = false;
                }
            }

            // 3. Thứ hạng (Đổi ảnh 23_Details_1st -> 26_Details_4th)
            if (rankImage != null)
            {
                Sprite targetRankSprite = matchData.MyRank switch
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

            // 4. Điểm số
            if (scoreText != null) scoreText.text = matchData.MyScore.ToString();

            // 5. Ngày thi đấu
            if (dateText != null) dateText.text = matchData.FormattedDate;

            // 6. Thời lượng trận
            if (durationText != null) durationText.text = matchData.FormattedDuration;
            if (mapText != null) mapText.text = matchData.MapDisplayName;
            if (rankText != null)
            {
                rankText.text = "#" + matchData.MyRank;
                if (rankImage != null) rankImage.enabled = false;
            }
        }

        private void HandleClick()
        {
            if (matchData != null)
            {
                onClickCallback?.Invoke(matchData);
            }
        }
    }
}
