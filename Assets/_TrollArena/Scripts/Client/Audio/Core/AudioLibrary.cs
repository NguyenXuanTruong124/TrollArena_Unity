using UnityEngine;

namespace TrollArena.Client.Audio
{
    [CreateAssetMenu(
        fileName = "GameAudioLibrary",
        menuName = "Troll Arena/Audio Library"
    )]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Background Music")]
        public AudioClip menuMusic;
        public AudioClip lobbyMusic;
        public AudioClip gameplayMusic;
        public AudioClip resultMusic;

        [Header("UI")]
        public AudioClip buttonHover;
        public AudioClip buttonClick;
        public AudioClip panelOpen;
        public AudioClip panelClose;

        [Header("Lobby")]
        public AudioClip playerReady;
        public AudioClip countdown;
        public AudioClip matchStart;

        [Header("Gameplay")]
        public AudioClip giftPickup;
        public AudioClip itemPickup;
        public AudioClip giftDeposit;

        [Header("Combat")]
        public AudioClip bombExplosion;
        public AudioClip gunFire;
        public AudioClip bulletHit;
        public AudioClip playerDeath;

        [Header("Item Effects")]
        public AudioClip magnetActivate;
        public AudioClip thunderStrike;
        public AudioClip trapPlace;
        public AudioClip bananaPlace;
        public AudioClip glovePunch;
        public AudioClip bananaSlip;
        public AudioClip playerFall;

        [Header("Power Up")]
        public AudioClip speedUpPickup;

    }
}