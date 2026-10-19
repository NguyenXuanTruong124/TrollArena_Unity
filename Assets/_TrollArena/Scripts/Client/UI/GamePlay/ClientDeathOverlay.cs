using System.Collections;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class ClientDeathOverlay : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Fade Settings")]
        [SerializeField] private float fadeInDuration = 0.4f;
        [SerializeField] private float holdDuration = 0.8f;
        [SerializeField] private float fadeOutDuration = 0.8f;
        [SerializeField, Range(0f, 1f)]
        private float maxAlpha = 0.85f;

        private Coroutine fadeCoroutine;

        private void Awake()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        public void PlayDeathEffect()
        {
            if (fadeCoroutine != null)
                StopCoroutine(fadeCoroutine);

            fadeCoroutine = StartCoroutine(DeathFadeRoutine());
        }

        private IEnumerator DeathFadeRoutine()
        {
            yield return Fade(0f, maxAlpha, fadeInDuration);

            yield return new WaitForSecondsRealtime(holdDuration);

            yield return Fade(maxAlpha, 0f, fadeOutDuration);

            fadeCoroutine = null;
        }

        private IEnumerator Fade(
            float from,
            float to,
            float duration)
        {
            float elapsed = 0f;

            if (duration <= 0f)
            {
                canvasGroup.alpha = to;
                yield break;
            }

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / duration);
                t = Mathf.SmoothStep(0f, 1f, t);

                canvasGroup.alpha = Mathf.Lerp(from, to, t);

                yield return null;
            }

            canvasGroup.alpha = to;
        }
    }
}