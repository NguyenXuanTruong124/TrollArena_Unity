using System.Collections;
using UnityEngine;

namespace TrollArena.Client.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private AudioLibrary audioLibrary;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Settings")]
        [SerializeField, Range(0f, 1f)]
        private float musicVolume = 0.15f;

        [SerializeField, Range(0f, 1f)]
        private float sfxVolume = 1f;

        [SerializeField]
        private float fadeDuration = 0.5f;

        private Coroutine musicFadeCoroutine;
        private AudioClip pendingMusicClip;

        private const string PREF_MUSIC_VOLUME = "TrollArena_MusicVolume";
        private const string PREF_SFX_VOLUME = "TrollArena_SFXVolume";

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                if (musicSource != null)
                {
                    musicSource.volume = musicVolume;
                }
                PlayerPrefs.SetFloat(PREF_MUSIC_VOLUME, musicVolume);
                PlayerPrefs.Save();
            }
        }

        public float SFXVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PREF_SFX_VOLUME, sfxVolume);
                PlayerPrefs.Save();
            }
        }

        public AudioLibrary Library => audioLibrary;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            musicVolume = PlayerPrefs.GetFloat(PREF_MUSIC_VOLUME, musicVolume);
            sfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOLUME, sfxVolume);

            if (musicSource != null)
            {
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
                musicSource.volume = musicVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource == null)
                return;

            if (musicSource.clip == clip && musicSource.isPlaying && musicSource.loop == loop)
                return;

            if (musicFadeCoroutine != null)
                StopCoroutine(musicFadeCoroutine);

            pendingMusicClip = clip;
            musicFadeCoroutine = StartCoroutine(
                FadeMusic(clip, loop)
            );
        }

        private IEnumerator FadeMusic(AudioClip nextClip, bool loop)
        {
            if (musicSource.isPlaying)
            {
                float startVolume = musicSource.volume;
                float elapsed = 0f;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;

                    float t = Mathf.Clamp01(
                        elapsed / Mathf.Max(0.001f, fadeDuration)
                    );

                    musicSource.volume =
                        Mathf.Lerp(startVolume, 0f, t);

                    yield return null;
                }
            }

            musicSource.Stop();
            musicSource.clip = nextClip;
            musicSource.loop = loop;
            musicSource.volume = 0f;
            musicSource.Play();

            float fadeElapsed = 0f;

            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    fadeElapsed / Mathf.Max(0.001f, fadeDuration)
                );

                musicSource.volume =
                    Mathf.Lerp(0f, musicVolume, t);

                yield return null;
            }

            musicSource.volume = musicVolume;
            pendingMusicClip = null;
            musicFadeCoroutine = null;
        }

        public void PlaySFX(AudioClip clip)
        {
            if (clip == null || sfxSource == null)
                return;

            sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayMenuMusic()
        {
            if (audioLibrary != null)
                PlayMusic(audioLibrary.menuMusic);
        }

        public void PlayLobbyMusic()
        {
            if (audioLibrary != null)
                PlayMusic(audioLibrary.lobbyMusic);
        }

        public void PlayGameplayMusic()
        {
            if (audioLibrary != null)
                PlayMusic(audioLibrary.gameplayMusic);
        }

        public void PlayResultMusic()
        {
            if (audioLibrary != null)
                PlayMusic(audioLibrary.resultMusic);
        }

        public void PlayWinMusic()
        {
            if (audioLibrary == null) return;
            AudioClip clip = audioLibrary.winMusic != null ? audioLibrary.winMusic : audioLibrary.resultMusic;
            if (clip != null) PlayMusic(clip, true);
        }

        public void PlayLoseMusic()
        {
            if (audioLibrary == null) return;
            AudioClip clip = audioLibrary.loseMusic != null ? audioLibrary.loseMusic : audioLibrary.resultMusic;
            if (clip != null) PlayMusic(clip, true);
        }

        public void StopAllResultAudio()
        {
            bool isResultClip = audioLibrary != null &&
                ((musicSource != null &&
                  (musicSource.clip == audioLibrary.winMusic ||
                   musicSource.clip == audioLibrary.loseMusic ||
                   musicSource.clip == audioLibrary.resultMusic)) ||
                 pendingMusicClip == audioLibrary.winMusic ||
                 pendingMusicClip == audioLibrary.loseMusic ||
                 pendingMusicClip == audioLibrary.resultMusic);

            if (isResultClip)
            {
                if (musicFadeCoroutine != null)
                {
                    StopCoroutine(musicFadeCoroutine);
                    musicFadeCoroutine = null;
                }

                pendingMusicClip = null;
                if (musicSource != null)
                {
                    musicSource.Stop();
                    musicSource.clip = null;
                    musicSource.loop = true;
                    musicSource.volume = musicVolume;
                }
            }

            if (sfxSource != null)
            {
                sfxSource.Stop();
            }
        }

        public void PlayFirework()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.fireworkSfx);
        }

        public void PlayCountdown()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.countdown);
        }

        public void PlayTimerTick()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.timerTick);
        }

        public void PlayShopPurchaseSuccess()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.shopPurchaseSuccess);
        }

        public void PlayEquipItem()
        {
            if (audioLibrary == null) return;
            AudioClip clip = audioLibrary.equipItem != null ? audioLibrary.equipItem : audioLibrary.buttonClick;
            if (clip != null) PlaySFX(clip);
        }

        public void PlayButtonClick()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.buttonClick);
        }

        public void PlayGiftPickup()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.giftPickup);
        }

        public void PlayItemPickup()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.itemPickup);
        }

        public void PlayButtonHover()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.buttonHover);
        }

        public void PlayPanelOpen()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.panelOpen);
        }

        public void PlayPanelClose()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.panelClose);
        }

        public void PlayErrorSound()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.errorSound);
        }

        public void PlaySuccessSound()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.successSound);
        }

        public void PlayPlayerReady()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.playerReady);
        }

        public void PlayMatchStart()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.matchStart);
        }

        public void PlayGiftDeposit()
        {
            if (audioLibrary != null)
                PlaySFX(audioLibrary.giftDeposit);
        }
        public void PlayJump()
        {
            if (audioLibrary == null) return;

            PlaySFX(audioLibrary.jump);
        }
        public void PlaySFX3D(
    AudioClip clip,
    Vector3 position,
    float volume = 1f,
    float minDistance = 2f,
    float maxDistance = 35f)
        {
            if (clip == null) return;

            GameObject audioObject = new GameObject($"SFX_{clip.name}");
            audioObject.transform.position = position;

            AudioSource source = audioObject.AddComponent<AudioSource>();

            source.clip = clip;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.volume = Mathf.Clamp01(volume * sfxVolume);

            source.Play();

            Destroy(audioObject, clip.length + 0.1f);
        }
        public void PlayFootstep(
            Vector3 position,
            bool isRunning,
            float volume = 0.35f)
        {
            if (audioLibrary == null || sfxVolume <= 0f)
                return;

            AudioClip[] clips = isRunning
                ? audioLibrary.footstepRun
                : audioLibrary.footstepWalk;

            if (clips == null || clips.Length == 0)
                return;

            AudioClip clip = clips[
                Random.Range(0, clips.Length)
            ];

            if (clip == null)
                return;

            PlaySFX3D(clip, position, volume, 1.5f, 18f);
        }
        public void PlayBombExplosion(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.bombExplosion, position, 1f, 4f, 45f);
        }

        public void PlayGunFire(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.gunFire, position, 1f, 2f, 35f);
        }

        public void PlayBulletHit(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.bulletHit, position, 1f, 2f, 25f);
        }
        public void PlayPlayerDeath(Vector3 position)
        {
            if (audioLibrary == null)
                return;

            PlaySFX3D(audioLibrary.playerDeath, position, 1f, 3f, 30f);
        }
        public void PlayMagnetActivate(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.magnetActivate, position, 1f, 3f, 35f);
        }

        public void PlayThunderStrike(Vector3 position)
        {
            if (audioLibrary == null || audioLibrary.thunderStrike == null) return;
            if(sfxSource == null) return;

            PlaySFX(audioLibrary.thunderStrike);
        }

        public void PlayTrapPlace(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.trapPlace, position, 1f, 2f, 25f);
        }

        public void PlayBananaPlace(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.bananaPlace, position, 1f, 2f, 25f);
        }

        public void PlayGlovePunch(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.glovePunch, position, 1f, 3f, 30f);
        }

        public void PlayBananaSlip(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.bananaSlip, position, 1f, 3f, 30f);
        }

        public void PlayPlayerFall(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.playerFall, position, 1f, 3f, 30f);
        }
        public void PlaySpeedUpPickup(Vector3 position)
        {
            if (audioLibrary == null || audioLibrary.speedUpPickup == null) return;
            PlaySFX(audioLibrary.speedUpPickup);
        }
        public void PlayIceGunFreeze(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.iceGunFreeze, position, 1f, 3f, 30f);
        }

        public void PlayIceGunBreak(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.iceGunBreak, position, 1f, 3f, 30f);
        }

        public void PlayPlayerScream(Vector3 position)
        {
            if (audioLibrary == null || audioLibrary.playerScream == null) return;

            PlaySFX3D(audioLibrary.playerScream, position, 1f, 3f, 30f);
        }

        public void PlayTrapTriggered(Vector3 position)
        {
            if (audioLibrary == null)
                return;

            PlaySFX3D(
                audioLibrary.trapTriggered,
                position,
                1f,
                3f,
                30f
            );
        }
        public void PlayHealPickup(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.healPickup, position, 1f, 3f, 30f);
        }

        public void PlayShieldActivate(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.shieldActivate, position, 1f, 3f, 30f);
        }

        public void PlayShieldImpact62(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.shieldImpact62, position, 1f, 3f, 30f);
        }

        public void PlayShieldImpact64(Vector3 position)
        {
            if (audioLibrary == null) return;

            PlaySFX3D(audioLibrary.shieldImpact64, position, 1f, 3f, 30f);
        }

        public void PlayGloveMiss(Vector3 position)
        {
            PlaySFX3D(audioLibrary.gloveMiss, position);
        }

        public void PlayGloveHitScream(Vector3 position)
        {
            PlaySFX3D(audioLibrary.gloveHitScream, position);
        }

        public void PlayGloveMissLaugh(Vector3 position)
        {
            PlaySFX3D(audioLibrary.gloveMissLaugh, position);
        }
    }
}