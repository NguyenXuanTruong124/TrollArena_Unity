
using TrollArena.Client.Player;
using TrollArena.Shared.Gift;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrollArena.Client.Gift
{
    public class ClientDepositTrigger : MonoBehaviour
    {
        private const string DepositPromptMessage = "<color=#FFD476>[F]</color>   Hold to deliver gifts";

        private bool localPlayerInside;
        private bool depositRequested;
        private bool waitForRelease;

        private int localPlayerColliderCount;

        private void OnEnable()
        {
            GiftNetworkBridge.DepositCompleted +=
                HandleDepositFinished;

            GiftNetworkBridge.DepositCancelled +=
                HandleDepositFinished;
        }

        private void OnDisable()
        {
            GiftNetworkBridge.DepositCompleted -=
                HandleDepositFinished;

            GiftNetworkBridge.DepositCancelled -=
                HandleDepositFinished;

            CancelDepositIfNeeded();
            PickupPromptUI.Instance?.Hide(this);

            localPlayerInside = false;
            localPlayerColliderCount = 0;
        }

        private void Update()
        {
            if (!localPlayerInside)
                return;

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            // Phải thả F trước khi được Deposit tiếp.
            if (waitForRelease)
            {
                if (keyboard.fKey.wasReleasedThisFrame ||
                    !keyboard.fKey.isPressed)
                {
                    waitForRelease = false;
                }

                return;
            }

            // Nhấn F để bắt đầu Deposit.
            if (keyboard.fKey.wasPressedThisFrame)
            {
                TryStartDeposit();
            }

            // Thả F để hủy Deposit.
            if (keyboard.fKey.wasReleasedThisFrame)
            {
                CancelDepositIfNeeded();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsLocalPlayer(other))
                return;

            localPlayerColliderCount++;
            localPlayerInside = true;

            if (!depositRequested)
            {
                PickupPromptUI.Instance?.Show(this, DepositPromptMessage);
            }

            Debug.Log(
                "[DEPOSIT CLIENT] Entered Santa Base");
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsLocalPlayer(other))
                return;

            localPlayerColliderCount =
                Mathf.Max(0, localPlayerColliderCount - 1);

            if (localPlayerColliderCount > 0)
                return;

            localPlayerInside = false;

            CancelDepositIfNeeded();
            PickupPromptUI.Instance?.Hide(this);

            Keyboard keyboard = Keyboard.current;

            waitForRelease =
                keyboard != null && keyboard.fKey.isPressed;

            Debug.Log(
                "[DEPOSIT CLIENT] Left Santa Base");
        }

        private bool IsLocalPlayer(Collider other)
        {
            if (!other.CompareTag("Player"))
                return false;

            ClientPlayerSetup clientPlayerSetup =
                other.GetComponentInParent<ClientPlayerSetup>();

            if (clientPlayerSetup == null)
                return false;

            return clientPlayerSetup.IsOwner;
        }

        private void TryStartDeposit()
        {
            if (!localPlayerInside ||
                depositRequested ||
                waitForRelease)
                return;

            GiftNetworkBridge bridge =
                GiftNetworkBridgeProvider.GiftNetworkBridge;

            if (bridge == null || !bridge.IsSpawned)
            {
                Debug.LogWarning(
                    "[DEPOSIT CLIENT] GiftNetworkBridge unavailable");
                return;
            }

            bridge.DepositGiftRequestRpc();

            depositRequested = true;
            PickupPromptUI.Instance?.Hide(this);

            Debug.Log(
                "[DEPOSIT CLIENT] Holding F - Deposit requested");
        }

        private void CancelDepositIfNeeded()
        {
            if (!depositRequested)
                return;

            GiftNetworkBridge bridge =
                GiftNetworkBridgeProvider.GiftNetworkBridge;

            if (bridge != null && bridge.IsSpawned)
            {
                bridge.CancelDepositRequestRpc();
            }

            depositRequested = false;

            if (localPlayerInside)
            {
                PickupPromptUI.Instance?.Show(this, DepositPromptMessage);
            }

            Debug.Log(
                "[DEPOSIT CLIENT] Deposit cancel requested");
        }

        private void HandleDepositFinished()
        {
            if (!depositRequested)
                return;

            depositRequested = false;

            Keyboard keyboard = Keyboard.current;

            waitForRelease =
                keyboard != null && keyboard.fKey.isPressed;

            if (localPlayerInside)
            {
                PickupPromptUI.Instance?.Show(this, DepositPromptMessage);
            }
        }
    }
}
