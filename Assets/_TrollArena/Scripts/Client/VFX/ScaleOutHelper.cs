using System.Collections;
using UnityEngine;

namespace TrollArena.Client.VFX
{
    public class ScaleOutHelper : MonoBehaviour
    {
        public void Play(float duration)
        {
            StartCoroutine(
                ScaleOut(duration)
            );
        }

        private IEnumerator ScaleOut(float duration)
        {
            Vector3 startScale =
                transform.localScale;

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t =
                    Mathf.Clamp01(
                        elapsed / duration
                    );

                t = Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );

                transform.localScale =
                    Vector3.Lerp(
                        startScale,
                        Vector3.zero,
                        t
                    );

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}