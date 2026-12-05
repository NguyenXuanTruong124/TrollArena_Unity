
using System.Collections;
using TrollArena.Shared.Combat;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEngine;

public class BoxingGloveVfxHandler : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private NetworkObject playerNetworkObject;

    [Header("Boxing Glove VFX")]
    [SerializeField] private GameObject magicPoofEffect;
    [SerializeField] private GameObject whamEffect;
    [Header("Boxing Glove Use VFX")]
    [SerializeField] private GameObject gloveUseEffect;
    [Header("Settings")]
    [SerializeField] private float effectDuration = 1.5f;

    private Coroutine hideCoroutine;
    private Coroutine useHideCoroutine;

    private NetworkPlayerCombatAnimation combatAnimation;
    private NetworkPlayerState playerState;

    private void Awake()
    {
        if (playerNetworkObject == null) playerNetworkObject = GetComponentInParent<NetworkObject>();
        if (playerNetworkObject != null)
        {
            combatAnimation =
                playerNetworkObject.GetComponent<NetworkPlayerCombatAnimation>();

            playerState =
                playerNetworkObject.GetComponent<NetworkPlayerState>();
        }
        ResetEffects();
        //SetEffectsActive(false);
    }

    private void OnEnable()
    {
        CombatVfxEvents.GloveHit += OnGloveHit;
        if (combatAnimation != null)
        {
            combatAnimation.PunchReceived += OnGloveUsed;
        }

        if (playerState != null)
        {
            playerState.IsAlive.OnValueChanged += OnAliveChanged;
        }
    }

    private void OnDisable()
    {
        CombatVfxEvents.GloveHit -= OnGloveHit;
        if (combatAnimation != null)
        {
            combatAnimation.PunchReceived -= OnGloveUsed;
        }

        if (playerState != null)
        {
            playerState.IsAlive.OnValueChanged -= OnAliveChanged;
        }
        //if (hideCoroutine != null)
        //{
        //    StopCoroutine(hideCoroutine);
        //    hideCoroutine = null;
        //}

        //SetEffectsActive(false);
        ResetEffects();
    }
    private bool CanPlayEffects()
    {
        return isActiveAndEnabled &&
               playerNetworkObject != null &&
               playerNetworkObject.IsSpawned &&
               playerState != null &&
               playerState.IsClient &&
               playerState.IsAlive.Value;
    }

    private void OnGloveUsed()
    {
        if (!CanPlayEffects() || gloveUseEffect == null)
            return;

        if (useHideCoroutine != null)
        {
            StopCoroutine(useHideCoroutine);
            useHideCoroutine = null;
        }

        PlayEffect(gloveUseEffect);

        useHideCoroutine = StartCoroutine(HideUseEffect());
    }
    private void OnGloveHit(
        ulong targetNetworkObjectId,
        Vector3 impactPosition)
    {
        if (playerNetworkObject == null ||
            !playerNetworkObject.IsSpawned ||
            playerNetworkObject.NetworkObjectId != targetNetworkObjectId)
            return;

        PlayHitEffects();
    }

    private void PlayHitEffects()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        PlayEffect(magicPoofEffect);
        PlayEffect(whamEffect);

        hideCoroutine = StartCoroutine(HideEffects());
    }

    private void PlayEffect(GameObject effect)
    {
        if (effect == null) return;

        effect.SetActive(true);

        ParticleSystem[] particles = effect.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particle in particles)
        {
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        foreach (ParticleSystem particle in particles)
        {
            particle.Play(false);
        }
    }
    private void StopEffect(GameObject effect)
    {
        if (effect == null)
            return;

        ParticleSystem[] particles = effect.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particle in particles)
        {
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        effect.SetActive(false);
    }
    private IEnumerator HideEffects()
    {
        yield return new WaitForSeconds(effectDuration);
        StopEffect(magicPoofEffect);
        StopEffect(whamEffect);
        //SetEffectsActive(false);
        hideCoroutine = null;
    }
    private IEnumerator HideUseEffect()
    {
        yield return new WaitForSeconds(effectDuration);

        StopEffect(gloveUseEffect);

        useHideCoroutine = null;
    }
    private void OnAliveChanged(bool previous, bool current)
    {
        if (!current)
        {
            ResetEffects();
        }
    }

    public void ResetEffects()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        if (useHideCoroutine != null)
        {
            StopCoroutine(useHideCoroutine);
            useHideCoroutine = null;
        }

        StopEffect(magicPoofEffect);
        StopEffect(whamEffect);
        StopEffect(gloveUseEffect);
    }
}
