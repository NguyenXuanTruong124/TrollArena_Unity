using Unity.Netcode;
using UnityEngine;

namespace TrollArena.Shared.Combat
{
    public enum CombatSoundType
    {
        MagnetActivate,
        ThunderStrike,
        TrapPlace,
        BananaPlace,
        GlovePunch,
        BananaSlip,
        PlayerFall,
        SpeedUpPickup
    }

    public class NetworkCombatAudio : NetworkBehaviour
    {
        public void ServerPlaySound(
            CombatSoundType sound,
            Vector3 position)
        {
            Debug.Log(
        $"[AUDIO DEBUG] Sound={sound} | " +
        $"IsServer={IsServer} | " +
        $"IsSpawned={IsSpawned} | " +
        $"Object={gameObject.name}"
    );
            if (!IsServer || !IsSpawned)
            {
                Debug.LogError(
            "[AUDIO DEBUG] Cannot send RPC: NetworkCombatAudio is not spawned or not server!"
        );

                return;
            }

            PlaySoundRpc(sound, position);
            Debug.Log("[AUDIO DEBUG] RPC invoked");
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void PlaySoundRpc(
            CombatSoundType sound,
            Vector3 position)
        {
            switch (sound)
            {
                case CombatSoundType.MagnetActivate:
                    CombatAudioEvents.RaiseMagnetActivate(position);
                    break;

                case CombatSoundType.ThunderStrike:
                    CombatAudioEvents.RaiseThunderStrike(position);
                    break;

                case CombatSoundType.TrapPlace:
                    CombatAudioEvents.RaiseTrapPlace(position);
                    break;

                case CombatSoundType.BananaPlace:
                    CombatAudioEvents.RaiseBananaPlace(position);
                    break;

                case CombatSoundType.GlovePunch:
                    CombatAudioEvents.RaiseGlovePunch(position);
                    break;

                case CombatSoundType.BananaSlip:
                    CombatAudioEvents.RaiseBananaSlip(position);
                    break;

                case CombatSoundType.PlayerFall:
                    CombatAudioEvents.RaisePlayerFall(position);
                    break;
                case CombatSoundType.SpeedUpPickup:
                    Debug.Log("[SPEED AUDIO] Client received RPC");
                    CombatAudioEvents.RaiseSpeedUpPickup(position);
                    break;
            }
        }
    }
}