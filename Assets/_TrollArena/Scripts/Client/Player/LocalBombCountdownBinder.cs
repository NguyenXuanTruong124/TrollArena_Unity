using TrollArena.Client.UI.GamePlay;
using TrollArena.Shared.Combat;
using TrollArena.Shared.Item;
using Unity.Netcode;
using UnityEngine;

public class LocalBombCountdownBinder : NetworkBehaviour
{
    private NetworkPlayerItemUse itemUse;
    private BombCountdownUI countdownUI;


    private void Awake()
    {
        itemUse =
            GetComponent<NetworkPlayerItemUse>();
    }


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsOwner)
            return;

        countdownUI =
            FindFirstObjectByType<BombCountdownUI>();

        if (countdownUI == null)
        {
            Debug.LogWarning(
                "[BOMB UI] BombCountdownUI not found."
            );

            return;
        }

        itemUse.LocalBombCookStarted +=
            HandleBombCookStarted;

        itemUse.LocalBombCookEnded +=
            HandleBombCookEnded;
    }


    public override void OnNetworkDespawn()
    {
        if (IsOwner && itemUse != null)
        {
            itemUse.LocalBombCookStarted -=
                HandleBombCookStarted;

            itemUse.LocalBombCookEnded -=
                HandleBombCookEnded;
        }

        if (countdownUI != null)
        {
            countdownUI.Hide();
        }

        base.OnNetworkDespawn();
    }


    private void HandleBombCookStarted(
        NetworkBomb bomb)
    {
        countdownUI?.Show(bomb);
    }


    private void HandleBombCookEnded()
    {
        countdownUI?.Hide();
    }
}