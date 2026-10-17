
using System.Collections;
using TMPro;
using TrollArena.Shared.Gift;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class DepositScorePopupUI : MonoBehaviour
    {
        [SerializeField] private RectTransform popupContainer;
        [SerializeField] private GameObject popupPrefab;

        [Header("Animation")]
        [SerializeField] private float moveDistance = 90f;
        [SerializeField] private float duration = 0.85f;
        [SerializeField] private float spawnInterval = 0.2f;

        [Header("Colors")]
        [SerializeField] private Color giftColor = Color.white;
        [SerializeField] private Color comboColor = Color.yellow;

        private void OnEnable()
        {
            GiftNetworkBridge.DepositScorePopupReceived +=
                HandleDepositPopup;
        }

        private void OnDisable()
        {
            GiftNetworkBridge.DepositScorePopupReceived -=
                HandleDepositPopup;
        }

        private void HandleDepositPopup(
            DepositScorePopupData[] gifts,
            DepositComboPopupData combo)
        {
            StartCoroutine(ShowDepositSequence(gifts, combo));
        }

        private IEnumerator ShowDepositSequence(
            DepositScorePopupData[] gifts,
            DepositComboPopupData combo)
        {
            if (gifts != null)
            {
                foreach (DepositScorePopupData gift in gifts)
                {
                    SpawnPopup(
                        $"+{gift.Score} {FormatGiftName(gift.GiftType)}",
                        giftColor
                    );

                    yield return new WaitForSecondsRealtime(spawnInterval);
                }
            }

            if (combo.HasCombo && combo.BonusScore > 0)
            {
                SpawnPopup(
                    $"COMBO {combo.ComboName} +{combo.BonusScore}",
                    comboColor
                );
            }
        }

        private string FormatGiftName(ScoringGiftType type)
        {
            return type.ToString().Replace("_", " ");
        }

        private void SpawnPopup(string message, Color color)
        {
            GameObject popup = Instantiate(
                popupPrefab,
                popupContainer
            );

            popup.SetActive(true);

            RectTransform rect =
                popup.GetComponent<RectTransform>();

            TMP_Text text = popup.GetComponent<TMP_Text>();
            CanvasGroup group = popup.GetComponent<CanvasGroup>();

            if (rect == null || text == null || group == null)
            {
                Debug.LogError(
                    "[DEPOSIT POPUP] Prefab missing required components"
                );
                Destroy(popup);
                return;
            }

            text.text = message;
            text.color = color;

            rect.anchoredPosition = Vector2.zero;
            group.alpha = 1f;

            StartCoroutine(AnimatePopup(popup, rect, group));
        }

        private IEnumerator AnimatePopup(
            GameObject popup,
            RectTransform rect,
            CanvasGroup group)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / duration);

                rect.anchoredPosition =
                    Vector2.up * (moveDistance * t);

                group.alpha = 1f - Mathf.InverseLerp(
                    0.4f,
                    1f,
                    t
                );

                yield return null;
            }

            Destroy(popup);
        }
    }
}
