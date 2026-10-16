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

        private void Awake()
        {
            inventory = GetComponent<NetworkPlayerInventory>();
            combatAnimation = GetComponent<NetworkPlayerCombatAnimation>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (inventory == null)
            {
                return;
            }
            if (combatAnimation != null)
            {
                combatAnimation.PunchReceived += HandlePunch;
            }
            inventory.EquippedSlot.OnValueChanged += HandleEquippedSlotChanged;
            inventory.SlotQItem.OnValueChanged += HandleItemChanged;
            inventory.SlotEItem.OnValueChanged += HandleItemChanged;

            RefreshVisual();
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

        private void RefreshVisual()
        {
            if (inventory == null) return;

            ItemType equipped = inventory.GetEquippedItem();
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
            SetVisualActive(
                magnetVisual,
                equipped == ItemType.Magnet
            );
        }

        private void SetVisualActive(
            GameObject visual,
            bool active)
        {
            if (visual != null)
            {
                visual.SetActive(active);
            }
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
    }
}