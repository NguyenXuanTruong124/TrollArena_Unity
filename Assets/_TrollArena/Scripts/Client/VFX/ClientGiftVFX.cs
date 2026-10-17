using System.Collections;
using TrollArena.Shared;
using UnityEngine;

namespace TrollArena.Client.VFX
{
    public class ClientNetworkObjectVFX : MonoBehaviour
    {
        [Header("Visual")]
        [SerializeField] private GameObject visualRoot;

        [Header("Active VFX")]
        [SerializeField] private GameObject activeVFX;

        [Header("Spawn / Despawn Animation")]
        [SerializeField] private float scaleDuration = 0.25f;

        private INetworkObjectLifecycle lifecycle;
        private Coroutine scaleCoroutine;

        private void Awake()
        {
            MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();

            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour is INetworkObjectLifecycle source)
                {
                    lifecycle = source;
                    break;
                }
            }

            Debug.Log(
                $"[VFX AWAKE] {name} | " +
                $"Lifecycle={(lifecycle != null ? lifecycle.GetType().Name : "NULL")} | " +
                $"ActiveVFX={(activeVFX != null ? activeVFX.name : "NULL")}"
            );

            if (activeVFX != null)
                activeVFX.SetActive(false);
        }

        private void OnEnable()
        {
            if (lifecycle == null)
            {
                Debug.LogError($"[VFX] Lifecycle NULL on {name}");
                return;
            }

            lifecycle.Spawned += HandleSpawned;
            lifecycle.Despawned += HandleDespawned;

            if (lifecycle.IsNetworkSpawned)
                HandleSpawned();
        }

        private void OnDisable()
        {
            if (lifecycle == null)
                return;

            lifecycle.Spawned -= HandleSpawned;
            lifecycle.Despawned -= HandleDespawned;
        }

        private void HandleSpawned()
        {
            if (activeVFX != null)
                activeVFX.SetActive(true);

            if (visualRoot == null)
                return;

            if (scaleCoroutine != null)
                StopCoroutine(scaleCoroutine);

            scaleCoroutine =
                StartCoroutine(ScaleIn());
        }

        private void HandleDespawned()
        {
            if (activeVFX != null)
                activeVFX.SetActive(false);

            if (visualRoot == null)
                return;

            CreateScaleOutClone();
        }

        private IEnumerator ScaleIn()
        {
            Vector3 targetScale =
                visualRoot.transform.localScale;

            visualRoot.transform.localScale =
                Vector3.zero;

            float elapsed = 0f;

            while (elapsed < scaleDuration)
            {
                elapsed += Time.deltaTime;

                float t =
                    Mathf.Clamp01(
                        elapsed / scaleDuration
                    );

                // Smooth thay vì linear.
                t = Mathf.SmoothStep(0f, 1f, t);

                visualRoot.transform.localScale =
                    Vector3.Lerp(
                        Vector3.zero,
                        targetScale,
                        t
                    );

                yield return null;
            }

            visualRoot.transform.localScale =
                targetScale;

            scaleCoroutine = null;
        }

        private void CreateScaleOutClone()
        {
            GameObject clone =
                Instantiate(
                    visualRoot,
                    visualRoot.transform.position,
                    visualRoot.transform.rotation
                );

            clone.transform.localScale =
                visualRoot.transform.lossyScale;

            // Clone chỉ để render.
            // Xóa các component gameplay nếu visualRoot
            // vô tình có chúng.
            foreach (Collider col in
                     clone.GetComponentsInChildren<Collider>())
            {
                Destroy(col);
            }

            foreach (MonoBehaviour behaviour in
                     clone.GetComponentsInChildren<MonoBehaviour>())
            {
                Destroy(behaviour);
            }

            ScaleOutHelper helper =
                clone.AddComponent<ScaleOutHelper>();

            helper.Play(scaleDuration);
        }
    }
}