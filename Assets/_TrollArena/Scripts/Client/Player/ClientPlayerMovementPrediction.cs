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


        private void Awake()
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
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
            simulation.Simulate(inputCommand.Input, inputCommand.DeltaTime);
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

            // Xóa input server đã xử lý
            inputPendings.RemoveAll(
                input => input.Sequence <= ack
            );

            // Tính predicted position tương ứng ACK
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

            // Prediction đang đủ chính xác -> KHÔNG đụng transform
            if (error <= ReconciliationThreshold)
            {
                return;
            }

            Debug.Log(
                $"[RECONCILE] ACK={ack}, Error={error:F4}"
            );

            // Sai đủ lớn mới correction
            simulation.ApplyState(
                serverMovementState.Position,
                serverMovementState.Rotation,
                serverMovementState.VerticalVelocity
            );

            // Replay input server chưa xử lý
            foreach (MovementInputCommand input in inputPendings)
            {
                simulation.Simulate(
                    input.Input,
                    input.DeltaTime
                );
            }
        }
    }
}   
