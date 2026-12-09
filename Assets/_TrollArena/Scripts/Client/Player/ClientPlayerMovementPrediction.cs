using System.Collections.Generic;
using TrollArena.Client.Audio;
using TrollArena.Client.Network;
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
        private NetworkPlayerStamina playerStamina;
        private bool forcedMovementActive;
        private ClientPlayerAnimator playerAnimator;
        public bool DiagnosticReady => simulation != null && networkPlayerMovement != null && inputPendings != null && predictedStates != null && IsSpawned && IsOwner;
        private void DiagnosticOwnership(string eventName) => TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent(eventName,
            $"Component=ClientPlayerMovementPrediction | CharacterObjectId={NetworkObjectId} | OwnerClientId={OwnerClientId} | IsOwner={IsOwner} | Enabled={enabled} | PredictionReady={DiagnosticReady} | PendingInputs={inputPendings?.Count} | PredictedStates={predictedStates?.Count} | Forced={forcedMovementActive}");

        private void Awake()
        {
            networkPlayerMovement = GetComponent<NetworkPlayerMovement>();
            playerState = GetComponent<NetworkPlayerState>();
            playerStamina = GetComponent<NetworkPlayerStamina>();
            playerAnimator = GetComponent<ClientPlayerAnimator>();
            inputPendings = new();
            predictedStates = new();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if(!IsOwner) return; 
            SubscribeMovementEvents();
        }

        public override void OnGainedOwnership()
        {
            base.OnGainedOwnership();
            DiagnosticOwnership("OWNERSHIP_GAINED");
            SubscribeMovementEvents();
        }

        public override void OnLostOwnership()
        {
            DiagnosticOwnership("OWNERSHIP_LOST");
            UnsubscribeMovementEvents();
            base.OnLostOwnership();
        }

        public override void OnNetworkDespawn()
        {
            if(!IsOwner ) return;
            UnsubscribeMovementEvents();
            inputPendings.Clear();
            predictedStates.Clear();
            base.OnNetworkDespawn();
        }

        private void SubscribeMovementEvents()
        {
            if (networkPlayerMovement != null)
            {
                networkPlayerMovement.ServerMovementStateReceived -= HandlePendingInputs;
                networkPlayerMovement.ServerMovementStateReceived += HandlePendingInputs;
                networkPlayerMovement.ForcedMovementStarted -= HandleForcedMovementStarted;
                networkPlayerMovement.ForcedMovementStarted += HandleForcedMovementStarted;
                networkPlayerMovement.ForcedMovementEnded -= HandleForcedMovementEnded;
                networkPlayerMovement.ForcedMovementEnded += HandleForcedMovementEnded;
                networkPlayerMovement.ForcedMovementReleased -= HandleForcedMovementReleased;
                networkPlayerMovement.ForcedMovementReleased += HandleForcedMovementReleased;
            }
            if (playerState != null)
            {
                playerState.IsThunderShocked.OnValueChanged -= HandleThunderShockChanged;
                playerState.IsThunderShocked.OnValueChanged += HandleThunderShockChanged;
            }
        }

        private void UnsubscribeMovementEvents()
        {
            if (networkPlayerMovement != null)
            {
                networkPlayerMovement.ServerMovementStateReceived -= HandlePendingInputs;
                networkPlayerMovement.ForcedMovementStarted -= HandleForcedMovementStarted;
                networkPlayerMovement.ForcedMovementEnded -= HandleForcedMovementEnded;
                networkPlayerMovement.ForcedMovementReleased -= HandleForcedMovementReleased;
            }
            if (playerState != null)
            {
                playerState.IsThunderShocked.OnValueChanged -= HandleThunderShockChanged;
            }
        }

        public void ReceiveInputCommand(MovementInputCommand inputCommand)
        {
            if (forcedMovementActive || networkPlayerMovement.IsForcedMovementLocked) return;
            inputPendings.Add(inputCommand);
            float stateSpeedMultiplier = 1f;
            bool isStunned = false;
            bool hasStamina = false;
            if(playerState != null)
            {
                isStunned = playerState.IsActionDisabled;
                stateSpeedMultiplier = isStunned ? 0f : playerState.MovementSpeedMultiplier.Value;
            }
            if(playerStamina != null)
            {
                hasStamina = playerStamina.CanSprint;
            }
            bool jumpPressed = inputCommand.JumpPressed && !isStunned;
            MovementSpeedRule.ApplyMovementSpeedRule(inputCommand.Input, inputCommand.SprintRequested, isStunned, stateSpeedMultiplier, hasStamina, out float finalSpeedMultiplier, out bool isSprinting);
            simulation.Simulate(inputCommand.Input, inputCommand.DeltaTime, finalSpeedMultiplier, jumpPressed);
            if (simulation.JumpExecutedThisStep && IsOwner && IsSpawned && NetworkManager != null && NetworkManager.IsConnectedClient && !(ClientReconnectManager.Instance?.InputSuspended ?? false))
            {
                AudioManager.Instance?.PlayJump();
            }
            predictedStates.Add(new PredictedMovementState( inputCommand.Sequence, transform.position));
        }

        private void HandlePendingInputs(ServerMovementState serverMovementState)
        {
            if (forcedMovementActive)
            {
                simulation.ApplyState(serverMovementState.Position, serverMovementState.Rotation, serverMovementState.VerticalVelocity);
                return;
            }
            if (networkPlayerMovement.IsForcedMovementLocked) return;
            if (playerState != null && !playerState.IsAlive.Value) return;
            uint ack = serverMovementState.LastProcessedInputSequence;

            inputPendings.RemoveAll(input => input.Sequence <= ack);

            int predictedIndex = predictedStates.FindIndex(state => state.sequence == ack);

            if (predictedIndex < 0)
            {
                predictedStates.RemoveAll(state => state.sequence <= ack);
                return;
            }

            float error = Vector3.Distance(predictedStates[predictedIndex].position, serverMovementState.Position);

            predictedStates.RemoveAll(state => state.sequence <= ack);

            if (error <= ReconciliationThreshold) return;
            if (error >= 1f)
            {
                playerAnimator?.SuppressFootsteps();
            }
            Debug.Log(
                $"[RECONCILE] ACK={ack}, Error={error:F4}"
            );

            simulation.ApplyState(serverMovementState.Position, serverMovementState.Rotation, serverMovementState.VerticalVelocity);
            float stateSpeedMultiplier = 1f;
            bool isStunned = false;
            bool hasStamina = false;
            if (playerState != null)
            {
                isStunned = playerState.IsActionDisabled;
                stateSpeedMultiplier = isStunned ? 0f : playerState.MovementSpeedMultiplier.Value;
            }
            if(playerStamina != null)
            {
                hasStamina = playerStamina.CanSprint;
            }
            predictedStates.Clear();
            foreach (MovementInputCommand input in inputPendings)
            {
                bool jumPressed = !isStunned && input.JumpPressed;
                MovementSpeedRule.ApplyMovementSpeedRule(input.Input, input.SprintRequested, isStunned, stateSpeedMultiplier, hasStamina, out float finalSpeedMultiplier, out bool isSprinting);
                simulation.Simulate(input.Input, input.DeltaTime, finalSpeedMultiplier, jumPressed);
                predictedStates.Add(new PredictedMovementState(input.Sequence, transform.position));
            }
        }

        private void HandleForcedMovementStarted(uint epoch)
        {
            playerAnimator?.SuppressFootsteps();
            forcedMovementActive = true;

            inputPendings.Clear();
            predictedStates.Clear();

            simulation.StopSlip();

            Debug.Log(
                $"[FORCED MOVEMENT] Started | Epoch={epoch}"
            );
        }

        private void HandleForcedMovementEnded(
            uint epoch,
            Vector3 position,
            Quaternion rotation,
            float verticalVelocity)
        {
            if (!forcedMovementActive) return;
            playerAnimator?.SuppressFootsteps();
            inputPendings.Clear();
            predictedStates.Clear();

            simulation.StopSlip();

            simulation.ApplyState(position, rotation, verticalVelocity);

            networkPlayerMovement.ClientConfirmForcedMovement(epoch);

            Debug.Log(
                $"[FORCED MOVEMENT] End received | Epoch={epoch}"
            );
        }

        private void HandleForcedMovementReleased()
        {
            playerAnimator?.SuppressFootsteps();
            forcedMovementActive = false;

            inputPendings.Clear();
            predictedStates.Clear();

            Debug.Log("[FORCED MOVEMENT] Prediction resumed");
        }

        public void ResetForRespawn(Vector3 position, Quaternion rotation)
        {
            playerAnimator?.SuppressFootsteps();
            inputPendings.Clear();
            predictedStates.Clear();
            simulation.ApplyState(position, rotation, 0f);
        }

        private void HandleThunderShockChanged(bool previous, bool current)
        {
            if (!IsOwner) return;
        }
    }
}   
