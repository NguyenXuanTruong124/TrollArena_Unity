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
        public AudioClip winMusic;
        public AudioClip loseMusic;

        [Header("UI")]
        public AudioClip buttonHover;
        public AudioClip buttonClick;
        public AudioClip panelOpen;
        public AudioClip panelClose;
        public AudioClip errorSound;
        public AudioClip successSound;
        public AudioClip shopPurchaseSuccess;
        public AudioClip equipItem;

        [Header("Lobby & Match Flow")]
        public AudioClip playerReady;
        public AudioClip countdown;
        public AudioClip matchStart;
        public AudioClip timerTick;
        public AudioClip fireworkSfx;

        [Header("Gameplay")]
        public AudioClip giftPickup;
        public AudioClip itemPickup;
        public AudioClip giftDeposit;
        public AudioClip jump;

        [Header("Combat")]
        public AudioClip bombExplosion;
        public AudioClip gunFire;
        public AudioClip bulletHit;
        public AudioClip playerDeath;
        public AudioClip gloveMiss;       
        public AudioClip gloveHitScream;  
        public AudioClip gloveMissLaugh;  

        [Header("Item Effects")]
        public AudioClip magnetActivate;
        public AudioClip thunderStrike;
        public AudioClip trapPlace;
        public AudioClip bananaPlace;
        public AudioClip glovePunch;
        public AudioClip bananaSlip;
        public AudioClip playerFall;
        public AudioClip iceGunFreeze;
        public AudioClip iceGunBreak;
        public AudioClip trapTriggered;

        [Header("Power Up")]
        public AudioClip speedUpPickup;
        public AudioClip healPickup;
        public AudioClip shieldActivate;
        public AudioClip shieldImpact62;
        public AudioClip shieldImpact64;

        [Header("Player Voice")]
        public AudioClip playerScream;
        [Header("Footstep")]
        public AudioClip[] footstepWalk;
        public AudioClip[] footstepRun;

    }
}