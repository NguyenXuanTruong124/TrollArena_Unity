using System.Collections.Generic;
using UnityEngine;

public class BuffHUDController : MonoBehaviour
{
    [SerializeField] private BuffIconUI buffPrefab;
    [SerializeField] private Transform buffContainer;

    [SerializeField] private Sprite speedUpIcon;
    [SerializeField] private Sprite shieldIcon;

    private readonly Dictionary<BuffType, BuffIconUI> activeBuffs
        = new();

    public void ShowOrUpdateBuff(
        BuffType type,
        float remaining,
        float duration)
    {
        if (!activeBuffs.TryGetValue(type, out BuffIconUI ui))
        {
            ui = Instantiate(buffPrefab, buffContainer);

            Sprite icon = type switch
            {
                BuffType.SpeedUp => speedUpIcon,
                BuffType.Shield => shieldIcon,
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

        activeBuffs.Clear();
    }
}