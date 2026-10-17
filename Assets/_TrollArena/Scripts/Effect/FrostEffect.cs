
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem; // Bắt buộc phải thêm namespace này

public class FrostEffect : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private Image frostImage; // Gán FrostOverlay vào đây

    [Header("Frost Settings")]
    [SerializeField] private float fadeDuration = 0.5f;   // Thời gian băng hiện/tan (giây)
    [SerializeField] private float maxFrostAlpha = 0.85f; // Độ đậm tối đa của băng ở 4 góc

    private Coroutine frostCoroutine;

    private void Update()
    {
        // Kiểm tra thiết bị Bàn phím có sẵn hay không
        if (Keyboard.current == null) return;

        // Phím T: Bật hiệu ứng đóng băng dần
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            TriggerFrost(true);
        }

        // Phím R: Bật hiệu ứng tan băng dần
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            TriggerFrost(false);
        }
    }

    public void TriggerFrost(bool isFreezing)
    {
        if (frostCoroutine != null)
        {
            StopCoroutine(frostCoroutine);
        }
        frostCoroutine = StartCoroutine(FadeFrost(isFreezing ? maxFrostAlpha : 0f));
    }

    private IEnumerator FadeFrost(float targetAlpha)
    {
        if (frostImage == null) yield break;

        float startAlpha = frostImage.color.a;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            
            Color color = frostImage.color;
            color.a = currentAlpha;
            frostImage.color = color;

            yield return null;
        }

        Color finalColor = frostImage.color;
        finalColor.a = targetAlpha;
        frostImage.color = finalColor;
    }
}