using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuffIconUI : MonoBehaviour
{
    [SerializeField] private Image buffIcon;
    [SerializeField] private Image cooldownRing;

    public void Initialize(Sprite icon)
    {
        buffIcon.sprite = icon;
    }

    public void UpdateDisplay(float remaining, float duration)
    {
        float progress = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        cooldownRing.fillAmount = progress;
    }
}