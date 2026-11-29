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
            CombatAudioEvents.IceGunFreeze += HandleIceGunFreeze;
            CombatAudioEvents.IceGunBreak += HandleIceGunBreak;
            CombatAudioEvents.PlayerScream += HandlePlayerScream;
            CombatAudioEvents.TrapTriggered += HandleTrapTriggered;
            CombatAudioEvents.HealPickup += HandleHealPickup;
            CombatAudioEvents.ShieldActivate += HandleShieldActivate;
            CombatAudioEvents.ShieldImpact62 += HandleShieldImpact62;
            CombatAudioEvents.ShieldImpact64 += HandleShieldImpact64;
            CombatAudioEvents.GloveMiss += HandleGloveMiss;
            CombatAudioEvents.GloveHitScream += HandleGloveHitScream;
            CombatAudioEvents.GloveMissLaugh += HandleGloveMissLaugh;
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
            CombatAudioEvents.IceGunFreeze -= HandleIceGunFreeze;
            CombatAudioEvents.IceGunBreak -= HandleIceGunBreak;
            CombatAudioEvents.PlayerScream -= HandlePlayerScream;
            CombatAudioEvents.TrapTriggered -= HandleTrapTriggered;
            CombatAudioEvents.HealPickup -= HandleHealPickup;
            CombatAudioEvents.ShieldActivate -= HandleShieldActivate;
            CombatAudioEvents.ShieldImpact62 -= HandleShieldImpact62;
            CombatAudioEvents.ShieldImpact64 -= HandleShieldImpact64;
            CombatAudioEvents.GloveMiss -= HandleGloveMiss;
            CombatAudioEvents.GloveHitScream -= HandleGloveHitScream;
            CombatAudioEvents.GloveMissLaugh -= HandleGloveMissLaugh;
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
            AudioManager.Instance?.PlaySpeedUpPickup(position);
        }
        private void HandleIceGunFreeze(Vector3 position)
        {
            AudioManager.Instance?.PlayIceGunFreeze(position);
        }

        private void HandleIceGunBreak(Vector3 position)
        {
            AudioManager.Instance?.PlayIceGunBreak(position);
        }
        private void HandlePlayerScream(Vector3 position)
        {
            AudioManager.Instance?.PlayPlayerScream(position);
        }
        private void HandleTrapTriggered(Vector3 position)
        {
            AudioManager.Instance?.PlayTrapTriggered(position);
        }
        private void HandleHealPickup(Vector3 position)
            => AudioManager.Instance?.PlayHealPickup(position);

        private void HandleShieldActivate(Vector3 position)
            => AudioManager.Instance?.PlayShieldActivate(position);

        private void HandleShieldImpact62(Vector3 position)
            => AudioManager.Instance?.PlayShieldImpact62(position);

        private void HandleShieldImpact64(Vector3 position)
            => AudioManager.Instance?.PlayShieldImpact64(position);
        private void HandleGloveMiss(Vector3 position)
        {
            AudioManager.Instance?.PlayGloveMiss(position);
        }

        private void HandleGloveHitScream(Vector3 position)
        {
            AudioManager.Instance?.PlayGloveHitScream(position);
        }

        private void HandleGloveMissLaugh(Vector3 position)
        {
            AudioManager.Instance?.PlayGloveMissLaugh(position);
        }
    }
}