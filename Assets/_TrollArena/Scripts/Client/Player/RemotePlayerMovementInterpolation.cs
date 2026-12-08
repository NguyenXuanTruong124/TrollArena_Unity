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

        [Header("Teleport Detection")]
        [SerializeField]
        private float teleportDistanceThreshold = 8f;

        private NetworkPlayerMovement networkMovement;
        private double lastSnapshotReceiveTime = -1;

        private readonly List<RemoteMovementSnapshot> snapshotBuffer = new();
        private float maxFrameDelta;
        private void DiagnosticOwnership(string eventName) => TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent(eventName,
            $"Component=RemotePlayerMovementInterpolation | CharacterObjectId={NetworkObjectId} | OwnerClientId={OwnerClientId} | IsOwner={IsOwner} | Enabled={enabled} | SnapshotBuffer={snapshotBuffer.Count} | Root={transform.position:F3}");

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
            lastSnapshotReceiveTime = -1;
            networkMovement.RemoteMovementStateReceived += HandleRemoteMovementState;
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner && networkMovement != null)
            {
                networkMovement.RemoteMovementStateReceived -= HandleRemoteMovementState;
            }

            snapshotBuffer.Clear();
            lastSnapshotReceiveTime = -1;
            base.OnNetworkDespawn();
        }

        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            DiagnosticOwnership("OWNERSHIP_GAINED");
            if (networkMovement != null)
            {
                networkMovement.RemoteMovementStateReceived -= HandleRemoteMovementState;
            }
            snapshotBuffer.Clear();
            lastSnapshotReceiveTime = -1;
        }

        public override void OnLostOwnership()
        {
            base.OnLostOwnership();
            DiagnosticOwnership("OWNERSHIP_LOST");
            snapshotBuffer.Clear();
            lastSnapshotReceiveTime = -1;
            if (networkMovement != null)
            {
                networkMovement.RemoteMovementStateReceived -= HandleRemoteMovementState;
                networkMovement.RemoteMovementStateReceived += HandleRemoteMovementState;
            }
        }

        private void HandleRemoteMovementState(RemoteMovementSnapshot snapshot)
        {
            double now = Time.realtimeSinceStartupAsDouble;

            lastSnapshotReceiveTime = now;

            if (snapshotBuffer.Count > 0)
            {
                RemoteMovementSnapshot latest = snapshotBuffer[snapshotBuffer.Count - 1];

                if (snapshot.ServerTime <= latest.ServerTime) return;

                float distance = Vector3.Distance(latest.Position, snapshot.Position);

                if (distance >= teleportDistanceThreshold)
                {
                    ResetInterpolation(snapshot);

                    Debug.Log(
                        $"[REMOTE TELEPORT] Player={OwnerClientId}, " +
                        $"Distance={distance:F2}m"
                    );

                    return;
                }
            }

            snapshotBuffer.Add(snapshot);

            if (snapshotBuffer.Count > maxBufferSize)
                snapshotBuffer.RemoveAt(0);
        }

        private void Update()
        {
            if (IsOwner || !IsSpawned) return;

            if (snapshotBuffer.Count == 0) return;

            if (snapshotBuffer.Count == 1)
            {
                RemoteMovementSnapshot snapshot = snapshotBuffer[0];

                transform.SetPositionAndRotation(snapshot.Position, snapshot.Rotation);

                return;
            }

            double renderTime = NetworkManager.ServerTime.Time - interpolationDelay;

            while ( snapshotBuffer.Count > 2 && snapshotBuffer[1].ServerTime <= renderTime)
            {
                snapshotBuffer.RemoveAt(0);
            }

            RemoteMovementSnapshot from = snapshotBuffer[0];

            RemoteMovementSnapshot to = snapshotBuffer[1];

            if (renderTime <= to.ServerTime)
            {
                Interpolate(from, to, renderTime);
                return;
            }
            transform.SetPositionAndRotation(
    to.Position,
    to.Rotation
);
            //Extrapolate(from, to, renderTime);
        }

        private void Interpolate(
            RemoteMovementSnapshot from,
            RemoteMovementSnapshot to,
            double renderTime)
        {
            double snapshotDuration = to.ServerTime - from.ServerTime;

            if (snapshotDuration <= 0.000001) return;

            float t = (float)((renderTime - from.ServerTime) / snapshotDuration
            );

            t = Mathf.Clamp01(t);

            transform.position = Vector3.Lerp(from.Position, to.Position, t);

            transform.rotation = Quaternion.Slerp(from.Rotation, to.Rotation, t);
        }

        private void Extrapolate(
            RemoteMovementSnapshot from,
            RemoteMovementSnapshot to,
            double renderTime)
        {
            double snapshotDuration = to.ServerTime - from.ServerTime;

            if (snapshotDuration <= 0.000001) return;

            double extrapolationTime = renderTime - to.ServerTime;
            double clampedExtrapolationTime = System.Math.Min(extrapolationTime, maxExtrapolationTime);

            Vector3 velocity = (to.Position - from.Position) / (float)snapshotDuration;

            transform.position = to.Position + velocity * (float)clampedExtrapolationTime;

            transform.rotation = to.Rotation;
        }

        private double GetServerDelta(RemoteMovementSnapshot snapshot)
        {
            if (snapshotBuffer.Count == 0) return 0;

            return snapshot.ServerTime - snapshotBuffer[snapshotBuffer.Count - 1].ServerTime;
        }

        private void LateUpdate()
        {
            if (IsOwner)
                return;

            float frameDelta = Time.unscaledDeltaTime;

            if (frameDelta > maxFrameDelta)
                maxFrameDelta = frameDelta;

        }

        private void ResetInterpolation(RemoteMovementSnapshot snapshot)
        {
            snapshotBuffer.Clear();
            snapshotBuffer.Add(snapshot);

            transform.SetPositionAndRotation(snapshot.Position, snapshot.Rotation);

            lastSnapshotReceiveTime = Time.realtimeSinceStartupAsDouble;
        }
    }
}