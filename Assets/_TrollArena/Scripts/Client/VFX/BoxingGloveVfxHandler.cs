
using System.Collections;
using TrollArena.Shared.Combat;
using Unity.Netcode;
using UnityEngine;

public class BoxingGloveVfxHandler : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private NetworkObject playerNetworkObject;

    [Header("Boxing Glove VFX")]
    [SerializeField] private GameObject magicPoofEffect;
    [SerializeField] private GameObject whamEffect;

    [Header("Settings")]
    [SerializeField] private float effectDuration = 1.5f;

    private Coroutine hideCoroutine;

    private void Awake()
    {
        if (playerNetworkObject == null)
            playerNetworkObject = GetComponentInParent<NetworkObject>();

        SetEffectsActive(false);
    }

    private void OnEnable()
    {
        CombatVfxEvents.GloveHit += OnGloveHit;
    }

    private void OnDisable()
    {
        CombatVfxEvents.GloveHit -= OnGloveHit;

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        SetEffectsActive(false);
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
        if (effect == null)
            return;

        effect.SetActive(true);

        ParticleSystem[] particles =
            effect.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particle in particles)
        {
            particle.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }

        foreach (ParticleSystem particle in particles)
        {
            particle.Play();
        }
    }

    private IEnumerator HideEffects()
    {
        yield return new WaitForSeconds(effectDuration);

        SetEffectsActive(false);
        hideCoroutine = null;
    }

    private void SetEffectsActive(bool active)
    {
        if (magicPoofEffect != null)
            magicPoofEffect.SetActive(active);

        if (whamEffect != null)
            whamEffect.SetActive(active);
    }
}
