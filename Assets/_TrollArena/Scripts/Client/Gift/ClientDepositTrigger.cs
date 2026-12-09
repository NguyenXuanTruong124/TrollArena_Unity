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
        private Collider triggerCollider;
        private Transform localPlayerTransform;
        private ClientCarryState clientCarryState;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider>();
        }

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
            localPlayerTransform = null;
        }

        private void Update()
        {
            if (!localPlayerInside)
                return;

            if (!IsPlayerStillInsideZone())
            {
                ForceExitLocalPlayer();
                return;
            }

            UpdateDepositPromptVisibility();

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (waitForRelease)
            {
                if (keyboard.fKey.wasReleasedThisFrame ||
                    !keyboard.fKey.isPressed)
                {
                    waitForRelease = false;
                }

                return;
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                TryStartDeposit();
            }

            if (keyboard.fKey.wasReleasedThisFrame)
            {
                CancelDepositIfNeeded();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsLocalPlayer(other))
                return;

            ClientPlayerSetup setup = other.GetComponentInParent<ClientPlayerSetup>();
            if (setup != null)
            {
                localPlayerTransform = setup.transform;
            }

            localPlayerColliderCount++;
            localPlayerInside = true;

            UpdateDepositPromptVisibility();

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

            ForceExitLocalPlayer();

            Debug.Log(
                "[DEPOSIT CLIENT] Left Santa Base");
        }

        private void ForceExitLocalPlayer()
        {
            localPlayerInside = false;
            localPlayerColliderCount = 0;
            localPlayerTransform = null;

            CancelDepositIfNeeded();
            PickupPromptUI.Instance?.Hide(this);

            Keyboard keyboard = Keyboard.current;
            waitForRelease =
                keyboard != null && keyboard.fKey.isPressed;
        }

        private bool IsPlayerStillInsideZone()
        {
            if (localPlayerTransform == null || !localPlayerTransform.gameObject.activeInHierarchy)
                return false;

            if (triggerCollider == null || !triggerCollider.enabled)
                return false;

            Vector3 playerPos = localPlayerTransform.position;
            Vector3 closest = triggerCollider.ClosestPoint(playerPos);
            float sqrDist = (closest - playerPos).sqrMagnitude;
            return sqrDist <= 2.25f;
        }

        private bool HasCarriedGifts()
        {
            if (clientCarryState == null)
            {
                clientCarryState = FindFirstObjectByType<ClientCarryState>();
            }

            return clientCarryState == null || clientCarryState.Count > 0;
        }

        private void UpdateDepositPromptVisibility()
        {
            if (localPlayerInside && !depositRequested && HasCarriedGifts())
            {
                PickupPromptUI.Instance?.Show(this, DepositPromptMessage);
            }
            else
            {
                PickupPromptUI.Instance?.Hide(this);
            }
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

            UpdateDepositPromptVisibility();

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

            UpdateDepositPromptVisibility();
        }
    }
}
