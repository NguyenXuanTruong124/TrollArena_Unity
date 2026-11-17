using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

public class LocalPlayerBuffPresenter : MonoBehaviour
{
    [SerializeField] private BuffHUDController hud;

    private NetworkPlayerState localPlayer;
    private NetworkManager networkManager;

    private void Awake()
    {
        if (hud == null)
            hud = GetComponent<BuffHUDController>();
    }

    private void Update()
    {
        if (hud == null)
            return;

        networkManager = NetworkManager.Singleton;

        if (networkManager == null || !networkManager.IsClient)
        {
            ClearPlayer();
            return;
        }

        if (localPlayer == null ||
            !localPlayer.IsSpawned ||
            !localPlayer.IsOwner)
        {
            ClearPlayer();
            TryBindLocalPlayer();
        }

        if (localPlayer == null)
            return;
        Debug.Log(
    $"[BUFF HUD] " +
    $"SpeedActive={localPlayer.IsSpeedUpActive.Value} | " +
    $"SpeedEnd={localPlayer.SpeedUpEndTime.Value:F2} | " +
    $"SpeedDuration={localPlayer.SpeedUpDuration.Value:F2} | " +
    $"ShieldActive={localPlayer.IsShieldActive.Value} | " +
    $"ShieldEnd={localPlayer.ShieldEndTime.Value:F2} | " +
    $"ServerTime={networkManager.ServerTime.Time:F2}"
);
        double serverTime = networkManager.ServerTime.Time;

        UpdateBuff(
            BuffType.SpeedUp,
            localPlayer.IsSpeedUpActive.Value,
            localPlayer.SpeedUpEndTime.Value,
            localPlayer.SpeedUpDuration.Value,
            serverTime
        );

        UpdateBuff(
            BuffType.Shield,
            localPlayer.IsShieldActive.Value,
            localPlayer.ShieldEndTime.Value,
            localPlayer.ShieldDuration.Value,
            serverTime
        );
    }

    private void TryBindLocalPlayer()
    {
        NetworkPlayerState[] players =
            FindObjectsByType<NetworkPlayerState>(
                FindObjectsSortMode.None
            );

        foreach (NetworkPlayerState player in players)
        {
            if (!player.IsSpawned)
                continue;

            if (player.OwnerClientId != networkManager.LocalClientId)
                continue;

            localPlayer = player;

            Debug.Log(
                $"[BUFF HUD] Bound local player | " +
                $"ClientId={player.OwnerClientId}"
            );

            return;
        }
    }

    private void UpdateBuff(
        BuffType type,
        bool isActive,
        double endTime,
        float duration,
        double serverTime)
    {
        float remaining = Mathf.Max(
            0f,
            (float)(endTime - serverTime)
        );

        if (isActive && duration > 0f && remaining > 0f)
        {
            hud.ShowOrUpdateBuff(
                type,
                remaining,
                duration
            );
        }
        else
        {
            hud.HideBuff(type);
        }
    }

    private void ClearPlayer()
    {
        if (localPlayer == null)
            return;

        localPlayer = null;
        hud?.ClearAll();
    }

    private void OnDisable()
    {
        localPlayer = null;
        hud?.ClearAll();
    }
}