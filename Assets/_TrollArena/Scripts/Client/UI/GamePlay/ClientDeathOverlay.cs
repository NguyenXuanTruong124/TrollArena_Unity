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
        private uint presentationEpoch;

        private void Awake()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        private bool reconciledDead;
        public bool ReconcileCurrentState(bool alive)
        {
            if (canvasGroup == null) return false;
            presentationEpoch++;
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
            reconciledDead = !alive;
            // The normal overlay is transient. Reconciliation shows current death without replaying its fade.
            canvasGroup.alpha = alive ? 0f : maxAlpha;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            return true;
        }
        public void ClearReconciledDeath()
        {
            if (reconciledDead) ReconcileCurrentState(true);
        }
        public void PlayDeathEffect()
        {
            if (fadeCoroutine != null)
                StopCoroutine(fadeCoroutine);

            presentationEpoch++;
            reconciledDead = false;
            fadeCoroutine = StartCoroutine(DeathFadeRoutine(presentationEpoch));
        }

        private IEnumerator DeathFadeRoutine(uint epoch)
        {
            yield return Fade(0f, maxAlpha, fadeInDuration, epoch);

            if (epoch != presentationEpoch) yield break;
            yield return new WaitForSecondsRealtime(holdDuration);
            if (epoch != presentationEpoch) yield break;

            yield return Fade(maxAlpha, 0f, fadeOutDuration, epoch);

            if (epoch == presentationEpoch) fadeCoroutine = null;
        }

        private void OnDisable() { ReconcileCurrentState(true); }

        private IEnumerator Fade(
            float from,
            float to,
            float duration, uint epoch)
        {
            if (epoch != presentationEpoch) yield break;
            float elapsed = 0f;

            if (duration <= 0f)
            {
                canvasGroup.alpha = to;
                yield break;
            }

            while (elapsed < duration && epoch == presentationEpoch)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / duration);
                t = Mathf.SmoothStep(0f, 1f, t);

                canvasGroup.alpha = Mathf.Lerp(from, to, t);

                yield return null;
            }

            if (epoch == presentationEpoch) canvasGroup.alpha = to;
        }
    }
}