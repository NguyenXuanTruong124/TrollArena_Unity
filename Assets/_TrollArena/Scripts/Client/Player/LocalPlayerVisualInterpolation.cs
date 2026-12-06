using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class LocalPlayerVisualInterpolation : NetworkBehaviour
    {
        [SerializeField] private Transform visualRoot;

        private Transform physicsRoot;

        private Vector3 targetPosition;
        private Quaternion targetRotation;

        [SerializeField] private float positionSharpness = 25f;
        [SerializeField] private float rotationSharpness = 25f;
        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            DiagnosticOwnership("OWNERSHIP_GAINED");
        }
        public override void OnLostOwnership()
        {
            DiagnosticOwnership("OWNERSHIP_LOST");
            base.OnLostOwnership();
        }
        private void DiagnosticOwnership(string eventName) => TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent(eventName,
            $"Component=LocalPlayerVisualInterpolation | CharacterObjectId={NetworkObjectId} | OwnerClientId={OwnerClientId} | IsOwner={IsOwner} | Enabled={enabled} | PhysicsRootReady={physicsRoot != null} | VisualRoot={visualRoot?.name}:{visualRoot?.GetInstanceID()} | VisualIsRoot={visualRoot == transform} | Root={transform.position:F3} | Visual={visualRoot?.position.ToString("F3")}");

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (!IsOwner)
                return;

            physicsRoot = transform;

            if (visualRoot == null)
                return;

            targetPosition = physicsRoot.position;
            targetRotation = physicsRoot.rotation;

            visualRoot.SetParent(null, true);

            visualRoot.position = targetPosition;
            visualRoot.rotation = targetRotation;
        }

        private void LateUpdate()
        {
            if (!IsOwner)
                return;

            if (physicsRoot == null || visualRoot == null)
                return;

            targetPosition = physicsRoot.position;
            targetRotation = physicsRoot.rotation;

            float positionT =
                1f - Mathf.Exp(
                    -positionSharpness * Time.deltaTime
                );

            float rotationT =
                1f - Mathf.Exp(
                    -rotationSharpness * Time.deltaTime
                );

            visualRoot.position = Vector3.Lerp(
                visualRoot.position,
                targetPosition,
                positionT
            );

            visualRoot.rotation = Quaternion.Slerp(
                visualRoot.rotation,
                targetRotation,
                rotationT
            );
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && visualRoot != null)
            {
                Destroy(visualRoot.gameObject);
            }

            base.OnNetworkDespawn();
        }
    }
}