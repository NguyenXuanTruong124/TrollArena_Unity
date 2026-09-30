using System.Collections.Generic;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    [RequireComponent(typeof(NetworkPlayerMovement))]
    public class RemotePlayerMovementInterpolation : NetworkBehaviour
    {
        [Header("Interpolation")]
        [SerializeField]
        private double interpolationDelay = 0.15;

        [SerializeField]
        private int maxBufferSize = 64;

        [Header("Extrapolation")]
        [SerializeField]
        private double maxExtrapolationTime = 0.1;

        private NetworkPlayerMovement networkMovement;
        private double lastSnapshotReceiveTime = -1;

        private readonly List<RemoteMovementSnapshot> snapshotBuffer = new();
        private float maxFrameDelta;

        private void Awake()
        {
            networkMovement =
                GetComponent<NetworkPlayerMovement>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (IsOwner)
                return;

            snapshotBuffer.Clear();

            networkMovement.RemoteMovementStateReceived +=
                HandleRemoteMovementState;
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner && networkMovement != null)
            {
                networkMovement.RemoteMovementStateReceived -=
                    HandleRemoteMovementState;
            }

            snapshotBuffer.Clear();

            base.OnNetworkDespawn();
        }

        private void HandleRemoteMovementState(
    RemoteMovementSnapshot snapshot)
        {
            double now = Time.realtimeSinceStartupAsDouble;

            if (lastSnapshotReceiveTime >= 0)
            {
                double arrivalInterval =
                    now - lastSnapshotReceiveTime;

                if (arrivalInterval > 0.1)
                {
                    Debug.LogWarning(
       $"[SNAPSHOT SPIKE] " +
       $"Arrival={arrivalInterval * 1000:F1}ms, " +
       $"ServerDelta={GetServerDelta(snapshot) * 1000:F1}ms"
   );
                }
            }

            lastSnapshotReceiveTime = now;

            if (snapshotBuffer.Count > 0)
            {
                RemoteMovementSnapshot latest =
                    snapshotBuffer[snapshotBuffer.Count - 1];

                if (snapshot.ServerTime <= latest.ServerTime)
                    return;
            }

            snapshotBuffer.Add(snapshot);

            if (snapshotBuffer.Count > maxBufferSize)
                snapshotBuffer.RemoveAt(0);
        }

        private void Update()
        {
            if (IsOwner || !IsSpawned)
                return;

            if (snapshotBuffer.Count < 2)
                return;

            double renderTime =
                NetworkManager.ServerTime.Time -
                interpolationDelay;

            while (
                snapshotBuffer.Count > 2 &&
                snapshotBuffer[1].ServerTime <= renderTime)
            {
                snapshotBuffer.RemoveAt(0);
            }

            RemoteMovementSnapshot from =
                snapshotBuffer[0];

            RemoteMovementSnapshot to =
                snapshotBuffer[1];

            if (renderTime <= to.ServerTime)
            {
                Interpolate(
                    from,
                    to,
                    renderTime
                );

                return;
            }

            Extrapolate(
                from,
                to,
                renderTime
            );
        }

        private void Interpolate(
            RemoteMovementSnapshot from,
            RemoteMovementSnapshot to,
            double renderTime)
        {
            double snapshotDuration =
                to.ServerTime - from.ServerTime;

            if (snapshotDuration <= 0.000001)
                return;

            float t = (float)(
                (renderTime - from.ServerTime) /
                snapshotDuration
            );

            t = Mathf.Clamp01(t);

            transform.position =
                Vector3.Lerp(
                    from.Position,
                    to.Position,
                    t
                );

            transform.rotation =
                Quaternion.Slerp(
                    from.Rotation,
                    to.Rotation,
                    t
                );
        }

        private void Extrapolate(
            RemoteMovementSnapshot from,
            RemoteMovementSnapshot to,
            double renderTime)
        {
            double snapshotDuration =
                to.ServerTime - from.ServerTime;

            if (snapshotDuration <= 0.000001)
                return;

            double extrapolationTime =
                renderTime - to.ServerTime;

            // Không đoán quá xa.
            double clampedExtrapolationTime =
                System.Math.Min(
                    extrapolationTime,
                    maxExtrapolationTime
                );

            Vector3 velocity =
                (to.Position - from.Position) /
                (float)snapshotDuration;

            transform.position =
                to.Position +
                velocity *
                (float)clampedExtrapolationTime;

            transform.rotation =
                to.Rotation;
        }

        private double GetServerDelta(
    RemoteMovementSnapshot snapshot)
        {
            if (snapshotBuffer.Count == 0)
                return 0;

            return snapshot.ServerTime -
                   snapshotBuffer[snapshotBuffer.Count - 1].ServerTime;
        }

        private void LateUpdate()
        {
            if (IsOwner)
                return;

            float frameDelta = Time.unscaledDeltaTime;

            if (frameDelta > maxFrameDelta)
                maxFrameDelta = frameDelta;

            if (frameDelta > 0.05f)
            {
                Debug.LogWarning(
                    $"[CLIENT FRAME STALL] " +
                    $"Delta={frameDelta * 1000f:F1}ms"
                );
            }
        }
    }
}