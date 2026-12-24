using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class FrostEffect : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private Image frostImage;

    [Header("Frost Settings")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float maxFrostAlpha = 0.85f;

    private Coroutine frostCoroutine;

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current == null) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            TriggerFrost(true);
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            TriggerFrost(false);
        }
#endif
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