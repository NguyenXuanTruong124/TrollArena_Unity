using TrollArena.Shared.Combat;
using UnityEngine;

namespace TrollArena.Client.Audio
{
    public class CombatAudioHandler : MonoBehaviour
    {
        private void OnEnable()
        {
            //CombatVfxEvents.BombExplosion += HandleBombExplosion;
            CombatVfxEvents.PlayerHit += HandlePlayerHit;

            CombatAudioEvents.GunFire += HandleGunFire;
            CombatAudioEvents.PlayerDeath += HandlePlayerDeath;
        }

        private void OnDisable()
        {
            //CombatVfxEvents.BombExplosion -= HandleBombExplosion;
            CombatVfxEvents.PlayerHit -= HandlePlayerHit;

            CombatAudioEvents.GunFire -= HandleGunFire;
            CombatAudioEvents.PlayerDeath -= HandlePlayerDeath;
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
    }
}