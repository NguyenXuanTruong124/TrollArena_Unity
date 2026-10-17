using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHitFeedbackUI : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private CanvasGroup damageGroup;
    [SerializeField] private float damageFadeDuration = 0.5f;

    [Header("Ice Slow")]
    [SerializeField] private GameObject iceRoot;
    [SerializeField] private TMP_Text slowText;

    private Coroutine damageRoutine;

    private void Awake()
    {
        damageGroup.alpha = 0f;
        iceRoot.SetActive(false);
    }

    public void ShowDamage()
    {
        if (damageRoutine != null) StopCoroutine(damageRoutine);

        damageRoutine = StartCoroutine(DamageRoutine());
    }

    private IEnumerator DamageRoutine()
    {
        damageGroup.alpha = 1f;

        float elapsed = 0f;

        while (elapsed < damageFadeDuration)
        {
            elapsed += Time.deltaTime;

            damageGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / damageFadeDuration);
            yield return null;
        }

        damageGroup.alpha = 0f;
        damageRoutine = null;
    }

    public void SetSlowed(bool slowed)
    {
        iceRoot.SetActive(slowed);

        if (slowed && slowText != null) slowText.text = "Bạn đang bị làm chậm";
    }
}