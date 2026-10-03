using UnityEngine;

namespace TrollArena.Client.Combat
{
    public class ClientAimController : MonoBehaviour
    {
        [SerializeField] private float maxAimDistance = 100f;

        [SerializeField] private LayerMask aimLayerMask = ~0;

        private UnityEngine.Camera mainCamera;

        private void Awake()
        {
            mainCamera = UnityEngine.Camera.main;
        }

        public Vector3 GetAimPoint()
        {
            if (mainCamera == null)
            {
                mainCamera = UnityEngine.Camera.main;
            }

            if (mainCamera == null)
            {
                return transform.position +
                       transform.forward * maxAimDistance;
            }

            Vector3 screenCenter = new Vector3(
                Screen.width * 0.5f,
                Screen.height * 0.5f,
                0f
            );

            Ray ray =
                mainCamera.ScreenPointToRay(screenCenter);

            if (Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    maxAimDistance,
                    aimLayerMask,
                    QueryTriggerInteraction.Ignore))
            {
                return hit.point;
            }

            return ray.origin +
                   ray.direction * maxAimDistance;
        }
    }
}