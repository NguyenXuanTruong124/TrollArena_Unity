using UnityEngine;

namespace TrollArena.Client.Player
{
    public class PlayerVisualSmoothing : MonoBehaviour
    {
        [SerializeField]
        private float smoothSpeed = 20f;

        private Vector3 visualOffset;
        private Quaternion rotationOffset;

        private Vector3 previousRootPosition;
        private Quaternion previousRootRotation;

        private Transform playerRoot;

        private void Awake()
        {
            playerRoot = transform.parent;

            previousRootPosition = playerRoot.position;
            previousRootRotation = playerRoot.rotation;

            visualOffset = Vector3.zero;
            rotationOffset = Quaternion.identity;
        }

        private void LateUpdate()
        {
            Vector3 rootDelta =
                playerRoot.position -
                previousRootPosition;

            visualOffset -= rootDelta;

            Quaternion rootRotationDelta =
                playerRoot.rotation *
                Quaternion.Inverse(previousRootRotation);

            rotationOffset =
                Quaternion.Inverse(rootRotationDelta) *
                rotationOffset;

            float t =
                1f - Mathf.Exp(
                    -smoothSpeed * Time.deltaTime
                );

            visualOffset = Vector3.Lerp(
                visualOffset,
                Vector3.zero,
                t
            );

            rotationOffset = Quaternion.Slerp(
                rotationOffset,
                Quaternion.identity,
                t
            );

            transform.localPosition = visualOffset;
            transform.localRotation = rotationOffset;

            previousRootPosition = playerRoot.position;
            previousRootRotation = playerRoot.rotation;
        }
    }
}