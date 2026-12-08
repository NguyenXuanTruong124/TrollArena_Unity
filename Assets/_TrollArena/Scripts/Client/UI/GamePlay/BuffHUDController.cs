using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuffHUDController : MonoBehaviour
{
    [SerializeField] private BuffIconUI buffPrefab;
    [SerializeField] private Transform buffContainer;

    [SerializeField] private Sprite speedUpIcon;
    [SerializeField] private Sprite shieldIcon;
    [SerializeField] private Sprite healIcon;
    [SerializeField] private Sprite magnetIcon;
     
    private Coroutine healIconCoroutine;
    private BuffIconUI healIconInstance;
    [SerializeField] private float healIconDuration = 1f;
    [Header("Debuff UI")]
    [SerializeField] private BuffIconUI debuffPrefab;
    [SerializeField] private Transform debuffContainer;

    [SerializeField] private Sprite slowedIcon;
    [SerializeField] private Sprite stunnedIcon;
    [SerializeField] private Sprite trappedIcon;
    [SerializeField] private Sprite bananaIcon;
    [SerializeField] private Sprite boxingGloveIcon;

    private readonly Dictionary<BuffType, BuffIconUI> activeBuffs
        = new();

    public bool HasReconnectConfiguration => buffPrefab != null && debuffPrefab != null && buffContainer != null && debuffContainer != null;
    public bool IsReconnectBuffReady(BuffType type, bool expected) => expected
        ? activeBuffs.TryGetValue(type, out BuffIconUI ui) && ui != null && ui.gameObject.activeSelf
        : !activeBuffs.ContainsKey(type);
    public void ShowOrUpdateBuff(
        BuffType type,
        float remaining,
        float duration)
    {
        if (!activeBuffs.TryGetValue(type, out BuffIconUI ui))
        {
            //ui = Instantiate(buffPrefab, buffContainer);
            bool isDebuff = type == BuffType.Slowed || type == BuffType.Thundered || type == BuffType.Trapped || type == BuffType.BananaSlip || type == BuffType.BoxingGlove; 

            ui = Instantiate(isDebuff ? debuffPrefab : buffPrefab, isDebuff ? debuffContainer : buffContainer);
            Sprite icon = type switch
            {
                BuffType.SpeedUp => speedUpIcon,
                BuffType.Shield => shieldIcon,
                BuffType.Slowed => slowedIcon,
                BuffType.Thundered => stunnedIcon,
                BuffType.Trapped => trappedIcon,
                BuffType.BananaSlip => bananaIcon,
                BuffType.BoxingGlove => boxingGloveIcon,
                BuffType.Magnet => magnetIcon,
                _ => null
            };

            ui.Initialize(icon);
            activeBuffs.Add(type, ui);
        }

        ui.UpdateDisplay(remaining, duration);
    }

    public void HideBuff(BuffType type)
    {
        if (!activeBuffs.TryGetValue(type, out BuffIconUI ui))
            return;
        Debug.Log($"[DEBUFF UI] Destroying {type}");
        activeBuffs.Remove(type);
        Destroy(ui.gameObject);
    }

    public void ClearAll()
    {
        foreach (BuffIconUI ui in activeBuffs.Values)
        {
            if (ui != null)
                Destroy(ui.gameObject);
        }
        if (healIconCoroutine != null)
        {
            StopCoroutine(healIconCoroutine);
            healIconCoroutine = null;
        }

        if (healIconInstance != null)
        {
            Destroy(healIconInstance.gameObject);
            healIconInstance = null;
        }
        activeBuffs.Clear();
    }
    public void ShowHealIcon()
    {
        if (healIconCoroutine != null)
        {
            StopCoroutine(healIconCoroutine);
            healIconCoroutine = null;
        }

        if (healIconInstance != null)
            Destroy(healIconInstance.gameObject);

        healIconCoroutine = StartCoroutine(ShowHealRoutine());
    }

    private IEnumerator ShowHealRoutine()
    {
        healIconInstance = Instantiate(buffPrefab, buffContainer);
        healIconInstance.Initialize(healIcon);

        float remaining = healIconDuration;

        while (remaining > 0f)
        {
            healIconInstance.UpdateDisplay(
                remaining,
                healIconDuration
            );

            remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        Destroy(healIconInstance.gameObject);
        healIconInstance = null;
        healIconCoroutine = null;
    }
}