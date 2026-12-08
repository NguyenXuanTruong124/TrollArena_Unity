
using TMPro;
using TrollArena.Shared.Gift;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class DepositProgressUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject progressPanel;
    [SerializeField] private Slider progressSlider;

    private bool isDepositing;
    private double startServerTime;
    private float depositDuration;

    private void OnEnable()
    {
        GiftNetworkBridge.DepositStarted +=
            HandleDepositStarted;

        GiftNetworkBridge.DepositCompleted +=
            HandleDepositCompleted;

        GiftNetworkBridge.DepositCancelled +=
            HandleDepositCancelled;

        ResetProgress();
    }

    private void OnDisable()
    {
        GiftNetworkBridge.DepositStarted -=
            HandleDepositStarted;

        GiftNetworkBridge.DepositCompleted -=
            HandleDepositCompleted;

        GiftNetworkBridge.DepositCancelled -=
            HandleDepositCancelled;
    }

    private void Update()
    {
        if (!isDepositing)
            return;

        if (NetworkManager.Singleton == null)
            return;

        double now =
            NetworkManager.Singleton.ServerTime.Time;

        double elapsed = now - startServerTime;

        float progress = Mathf.Clamp01(
            (float)(elapsed / depositDuration)
        );

        if (progressSlider != null)
        {
            // Chờ xác nhận từ Server trước khi báo 100%.
            progressSlider.value =
                Mathf.Min(progress, 0.99f);
        }
    }

    private void HandleDepositStarted(
        double startTime,
        float duration)
    {
        startServerTime = startTime;
        depositDuration = Mathf.Max(0.01f, duration);
        isDepositing = true;

        if (progressPanel != null)
        {
            progressPanel.SetActive(true);
            TMP_Text label = progressPanel.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "Delivering gifts...";
        }

        if (progressSlider != null)
            progressSlider.value = 0f;
    }

    private void HandleDepositCompleted()
    {
        if (progressSlider != null)
            progressSlider.value = 1f;

        ResetProgress();
    }

    private void HandleDepositCancelled()
    {
        ResetProgress();
    }

    private void ResetProgress()
    {
        isDepositing = false;
        startServerTime = 0;
        depositDuration = 0f;

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = 0f;
        }

        if (progressPanel != null)
            progressPanel.SetActive(false);
    }
}
