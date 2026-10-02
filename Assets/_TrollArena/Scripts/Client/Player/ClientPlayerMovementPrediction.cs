using System.Collections.Generic;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Player
{
    public class ClientPlayerMovementPrediction : NetworkBehaviour
    {
        [SerializeField] private PlayerMovementSimulation simulation;
        private NetworkPlayerMovement networkPlayerMovement;
        private List<MovementInputCommand> inputPendings;
        private List<PredictedMovementState> predictedStates;
        private const float ReconciliationThreshold = 0.05f;
        private NetworkPlayerState playerState;


        private void Awake()
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            playerState = GetComponent<NetworkPlayerState>();
            inputPendings = new();
            predictedStates = new();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if(!IsOwner) return; 
            networkPlayerMovement.ServerMovementStateReceived += HandlePendingInputs;
        }

        public override void OnNetworkDespawn()
        {
            if(!IsOwner ) return;
            networkPlayerMovement.ServerMovementStateReceived -= HandlePendingInputs;
            inputPendings.Clear();
            base.OnNetworkDespawn();
        }

        public void ReceiveInputCommand(MovementInputCommand inputCommand)
        {
            inputPendings.Add(inputCommand);
            float speedMultiplier = 1f;

            if (playerState != null)
            {
                speedMultiplier =
                    playerState.IsStunned.Value
                        ? 0f
                        : playerState.MovementSpeedMultiplier.Value;
            }
            simulation.Simulate(inputCommand.Input, inputCommand.DeltaTime, speedMultiplier);
            predictedStates.Add(
        new PredictedMovementState(
            inputCommand.Sequence,
            transform.position
        )
    );
        }

        private void HandlePendingInputs(ServerMovementState serverMovementState)
        {
            uint ack = serverMovementState.LastProcessedInputSequence;

            inputPendings.RemoveAll(
                input => input.Sequence <= ack
            );

            int predictedIndex = predictedStates.FindIndex(
                state => state.sequence == ack
            );

            float error = 0f;

            if (predictedIndex >= 0)
            {
                error = Vector3.Distance(
                    predictedStates[predictedIndex].position,
                    serverMovementState.Position
                );
            }

            predictedStates.RemoveAll(
                state => state.sequence <= ack
            );

            if (error <= ReconciliationThreshold)
            {
                return;
            }

            Debug.Log(
                $"[RECONCILE] ACK={ack}, Error={error:F4}"
            );

            simulation.ApplyState(
                serverMovementState.Position,
                serverMovementState.Rotation,
                serverMovementState.VerticalVelocity
            );
            float speedMultiplier = 1f;

            if (playerState != null)
            {
                speedMultiplier =
                    playerState.IsStunned.Value
                        ? 0f
                        : playerState.MovementSpeedMultiplier.Value;
            }
            foreach (MovementInputCommand input in inputPendings)
            {
                simulation.Simulate(
                    input.Input,
                    input.DeltaTime,
                    speedMultiplier
                );
            }
        }
    }
}   
