using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

public class LocalPlayerBuffPresenter : MonoBehaviour
{
    [SerializeField] private BuffHUDController hud;

    private NetworkPlayerState localPlayer;
    private NetworkManager networkManager;
    private bool reconnectPresentationReady;
    public bool ReconcileReconnectOwner(NetworkPlayerState expected)
    {
        if (!isActiveAndEnabled || expected == null || !expected.IsSpawned || !expected.IsOwner || hud == null ||
            !hud.HasReconnectConfiguration) return false;
        if (localPlayer != expected) { hud.ClearAll(); localPlayer = expected; }
        Update();
        return localPlayer == expected && reconnectPresentationReady;
    }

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

        if (localPlayer == null) return;
        reconnectPresentationReady = true;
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
        UpdateBuff(
            BuffType.Trapped,
            localPlayer.IsStunned.Value,
            localPlayer.StunEndTime.Value,
            localPlayer.StunDuration.Value,
            serverTime
        );
        UpdateBuff(
            BuffType.Slowed,
            localPlayer.IsSlowed.Value,
            localPlayer.SlowEndTime.Value,
            localPlayer.SlowDuration.Value,
            serverTime
        );
        UpdateBuff(
            BuffType.Thundered,
            localPlayer.IsThunderShocked.Value,
            localPlayer.ThunderEndTime.Value,
            localPlayer.ThunderDuration.Value,
            serverTime
        );
        UpdateBuff(
            BuffType.Magnet,
            localPlayer.IsAlive.Value &&
            localPlayer.IsUsingMagnet.Value,
            localPlayer.MagnetEndTime.Value,
            localPlayer.MagnetDuration.Value,
            serverTime
        );
        UpdateForcedMovementDebuffs(serverTime);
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
        float remaining = Mathf.Max(0f, (float)(endTime - serverTime));

        if (isActive && duration > 0f && remaining > 0f)
        {
            hud.ShowOrUpdateBuff(type, remaining, duration);
        }
        else
        {
            hud.HideBuff(type);
        }
        reconnectPresentationReady &= hud.IsReconnectBuffReady(type, isActive && duration > 0f && remaining > 0f);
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

    private void UpdateForcedMovementDebuffs(double serverTime)
    {
        if (localPlayer == null)
            return;

        ForcedMovementPhase phase =
            localPlayer.MovementPhase.Value;

        bool isBananaSlip =
            phase == ForcedMovementPhase.Slipping ||
            phase == ForcedMovementPhase.Falling ||
            phase == ForcedMovementPhase.GettingUp;

        bool isBoxingGlove =
            phase == ForcedMovementPhase.Knockback;

        double endTime =
            localPlayer.ForcedMovementEndTime.Value;

        float duration =
            localPlayer.ForcedMovementDuration.Value;

        UpdateBuff(
            BuffType.BananaSlip,
            isBananaSlip,
            endTime,
            duration,
            serverTime
        );

        UpdateBuff(
            BuffType.BoxingGlove,
            isBoxingGlove,
            endTime,
            duration,
            serverTime
        );
    }

}