using TrollArena.Shared.Combat;
using TrollArena.Shared.Item;
using UnityEngine;

namespace TrollArena.Client.Audio
{
    public class CombatAudioHandler : MonoBehaviour
    {
        private void OnEnable()
        {
            CombatVfxEvents.PlayerHit += HandlePlayerHit;
            CombatAudioEvents.GunFire += HandleGunFire;
            CombatAudioEvents.PlayerDeath += HandlePlayerDeath;
            CombatAudioEvents.MagnetActivate += HandleMagnetActivate;
            CombatAudioEvents.ThunderStrike += HandleThunderStrike;
            CombatAudioEvents.TrapPlace += HandleTrapPlace;
            CombatAudioEvents.BananaPlace += HandleBananaPlace;
            CombatAudioEvents.GlovePunch += HandleGlovePunch;
            CombatAudioEvents.BananaSlip += HandleBananaSlip;
            CombatAudioEvents.PlayerFall += HandlePlayerFall;
            CombatAudioEvents.SpeedUpPickup += HandleSpeedUpPickup;
        }

        private void OnDisable()
        {
            CombatVfxEvents.PlayerHit -= HandlePlayerHit;

            CombatAudioEvents.GunFire -= HandleGunFire;
            CombatAudioEvents.PlayerDeath -= HandlePlayerDeath;
            CombatAudioEvents.MagnetActivate -= HandleMagnetActivate;
            CombatAudioEvents.ThunderStrike -= HandleThunderStrike;
            CombatAudioEvents.TrapPlace -= HandleTrapPlace;
            CombatAudioEvents.BananaPlace -= HandleBananaPlace;
            CombatAudioEvents.GlovePunch -= HandleGlovePunch;
            CombatAudioEvents.BananaSlip -= HandleBananaSlip;
            CombatAudioEvents.PlayerFall -= HandlePlayerFall;
            CombatAudioEvents.SpeedUpPickup -= HandleSpeedUpPickup;
        }

        private void HandleBombExplosion(Vector3 position)
        {
            AudioManager.Instance?.PlayBombExplosion(position);
        }

        private void HandleGunFire(Vector3 position)
        {
            AudioManager.Instance?.PlayGunFire(position);
        }

        private void HandlePlayerHit(Vector3 position)
        {
            AudioManager.Instance?.PlayBulletHit(position);
        }

        private void HandlePlayerDeath(Vector3 position)
        {
            AudioManager.Instance?.PlayPlayerDeath(position);
        }
        private void HandleMagnetActivate(Vector3 position)
            => AudioManager.Instance?.PlayMagnetActivate(position);

        private void HandleThunderStrike(Vector3 position)
            => AudioManager.Instance?.PlayThunderStrike(position);

        private void HandleTrapPlace(Vector3 position)
            => AudioManager.Instance?.PlayTrapPlace(position);

        private void HandleBananaPlace(Vector3 position)
            => AudioManager.Instance?.PlayBananaPlace(position);

        private void HandleGlovePunch(Vector3 position)
            => AudioManager.Instance?.PlayGlovePunch(position);

        private void HandleBananaSlip(Vector3 position)
            => AudioManager.Instance?.PlayBananaSlip(position);

        private void HandlePlayerFall(Vector3 position)
            => AudioManager.Instance?.PlayPlayerFall(position);
        private void HandleSpeedUpPickup(Vector3 position)
        {
            Debug.Log("[SPEED AUDIO] Handler received event");
            AudioManager.Instance?.PlaySpeedUpPickup(position);
        }
    }
}