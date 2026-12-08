using System.Collections;
using TrollArena.Shared.Item;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Client.Item
{
    [RequireComponent(typeof(NetworkPlayerInventory))]
    public class ClientEquippedItemVisual : NetworkBehaviour
    {
        [Header("Item Visuals")]
        [SerializeField] private GameObject bombVisual;
        [SerializeField] private GameObject iceGunVisual;
        [SerializeField] private GameObject trapVisual;
        [SerializeField] private GameObject bananaVisual;
        [SerializeField] private GameObject gloveVisual;
        [SerializeField] private GameObject thunderVisual;
        [SerializeField] private GameObject magnetVisual;

        [Header("Glove Animation")]
        [SerializeField] private Animator gloveAnimator;
        [SerializeField] private float punchDuration = 0.5f;

        private NetworkPlayerCombatAnimation combatAnimation;
        private Coroutine punchCoroutine;

        private static readonly int PunchHash = Animator.StringToHash("Punch");

        private NetworkPlayerInventory inventory;
        private NetworkPlayerState playerState;

        private void Awake()
        {
            inventory = GetComponent<NetworkPlayerInventory>();
            combatAnimation = GetComponent<NetworkPlayerCombatAnimation>();
            playerState = GetComponent<NetworkPlayerState>();
            if (inventory == null)
            {
                Debug.LogError(
                    "[ITEM VISUAL] NetworkPlayerInventory missing!",
                    this
                );
            }
            if (combatAnimation == null)
            {
                Debug.LogWarning(
                    "[ITEM VISUAL] NetworkPlayerCombatAnimation missing!",
                    this
                );
            }
            HideAllVisuals();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (inventory == null)
            {
                Debug.LogError(
                    "[ITEM VISUAL] NetworkPlayerInventory missing!",
                    this
                );
                return;
            }

            if (combatAnimation != null)
            {
                combatAnimation.PunchReceived += HandlePunch;
            }

            inventory.EquippedSlot.OnValueChanged += HandleEquippedSlotChanged;
            inventory.SlotQItem.OnValueChanged += HandleItemChanged;
            inventory.SlotEItem.OnValueChanged += HandleItemChanged;
            if (playerState != null)
            {
                playerState.IsUsingMagnet.OnValueChanged += HandleMagnetChanged;
                playerState.IsAlive.OnValueChanged += HandleAliveChanged;
            }
            HideAllVisuals();
            RefreshVisual();

            Debug.Log(
                $"[ITEM VISUAL] Initialized | " +
                $"Equipped={inventory.GetEquippedItem()}",
                this
            );
        }

        private void HandleEquippedSlotChanged(
            int previous,
            int current)
        {
            Debug.Log(
                $"[ITEM VISUAL] EquippedSlot " +
                $"{previous} -> {current}"
            );

            RefreshVisual();
        }

        private void HandleItemChanged(
            ItemType previous,
            ItemType current)
        {
            Debug.Log(
                $"[ITEM VISUAL] Item changed " +
                $"{previous} -> {current}"
            );

            RefreshVisual();
        }

        public bool ReconcileReconnectVisual()
        {
            if (!IsSpawned || inventory == null || !inventory.IsSpawned) return false;
            RefreshVisual();
            ItemType equipped = inventory.GetEquippedItem();
            bool Matches(GameObject visual, bool expected) => visual == null ? !expected : visual.activeSelf == expected;
            return Matches(bombVisual, equipped == ItemType.Bomb) && Matches(iceGunVisual, equipped == ItemType.IceGun) &&
                Matches(trapVisual, equipped == ItemType.Trap) && Matches(bananaVisual, equipped == ItemType.Banana) &&
                (punchCoroutine != null || Matches(gloveVisual, equipped == ItemType.BoxingGlove)) &&
                Matches(thunderVisual, equipped == ItemType.Thunder) &&
                Matches(magnetVisual, (playerState == null || playerState.IsAlive.Value) &&
                    (equipped == ItemType.Magnet || (playerState != null && playerState.IsUsingMagnet.Value)));
        }
        private void RefreshVisual()
        {
            if (inventory == null) return;

            ItemType equipped = inventory.GetEquippedItem();
            Debug.Log(
        $"[ITEM VISUAL] Refresh | " +
        $"Player={gameObject.name} | " +
        $"Equipped={equipped} | " +
        $"BombRef={bombVisual != null}",
        this
    );
            SetVisualActive(
                bombVisual,
                equipped == ItemType.Bomb
            );

            SetVisualActive(
                iceGunVisual,
                equipped == ItemType.IceGun
            );

            SetVisualActive(
                trapVisual,
                equipped == ItemType.Trap
            );
            SetVisualActive(
                bananaVisual,
                equipped == ItemType.Banana
            );
            if (punchCoroutine == null)
            {
                SetVisualActive(
                    gloveVisual,
                    equipped == ItemType.BoxingGlove
                );
            }
            SetVisualActive(
                thunderVisual,
                equipped == ItemType.Thunder
            );
            //SetVisualActive(
            //    magnetVisual,
            //    equipped == ItemType.Magnet
            //);
            bool isAlive = playerState == null || playerState.IsAlive.Value;
            bool isUsingMagnet = playerState != null && playerState.IsUsingMagnet.Value;

            SetVisualActive(
                magnetVisual,
                isAlive &&
                (equipped == ItemType.Magnet || isUsingMagnet)
            );
        }

        private void SetVisualActive(
            GameObject visual,
            bool active)
        {
            if (visual == null) return;
            visual.SetActive(active);
            Debug.Log(
       $"[ITEM VISUAL] {visual.name} | " +
       $"Active={active} | " +
       $"ActiveInHierarchy={visual.activeInHierarchy}",
       this
   );
        }

        private void HandlePunch()
        {
            if (gloveVisual == null || gloveAnimator == null)
            {
                Debug.LogWarning(
                    "[GLOVE ANIM] HandlePunch | " +
                    $"Visual={gloveVisual != null} | " +
                    $"Animator={gloveAnimator != null}"
                );
                return;
            }

            if (punchCoroutine != null)
            {
                StopCoroutine(punchCoroutine);
                punchCoroutine = null;
            }

            // Giữ Glove hiển thị dù item đã bị tiêu thụ.
            gloveVisual.SetActive(true);

            gloveAnimator.ResetTrigger(PunchHash);
            gloveAnimator.SetTrigger(PunchHash);

            punchCoroutine = StartCoroutine(WaitForPunch());
        }

        private IEnumerator WaitForPunch()
        {
            yield return new WaitForSeconds(punchDuration);

            punchCoroutine = null;

            RefreshVisual();
        }

        public override void OnNetworkDespawn()
        {
            if (playerState != null)
            {
                playerState.IsUsingMagnet.OnValueChanged -= HandleMagnetChanged;
                playerState.IsAlive.OnValueChanged -= HandleAliveChanged;
            }

            SetVisualActive(magnetVisual, false);
            if (inventory != null)
            {
                inventory.EquippedSlot.OnValueChanged -= HandleEquippedSlotChanged;

                inventory.SlotQItem.OnValueChanged -= HandleItemChanged;

                inventory.SlotEItem.OnValueChanged -= HandleItemChanged;
            }
            if (combatAnimation != null)
            {
                combatAnimation.PunchReceived -= HandlePunch;
            }

            if (punchCoroutine != null)
            {
                StopCoroutine(punchCoroutine);
                punchCoroutine = null;
            }

            base.OnNetworkDespawn();
        }
        private void HideAllVisuals()
        {
            SetVisualActive(bombVisual, false);
            SetVisualActive(iceGunVisual, false);
            SetVisualActive(trapVisual, false);
            SetVisualActive(bananaVisual, false);
            SetVisualActive(gloveVisual, false);
            SetVisualActive(thunderVisual, false);
            SetVisualActive(magnetVisual, false);
        }
        private void HandleMagnetChanged(bool previous, bool current)
        {
            RefreshVisual();
        }

        private void HandleAliveChanged(bool previous, bool current)
        {
            RefreshVisual();
        }
    }
}