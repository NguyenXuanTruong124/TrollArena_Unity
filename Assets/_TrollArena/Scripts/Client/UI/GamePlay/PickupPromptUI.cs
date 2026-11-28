using TMPro;
using UnityEngine;

public class PickupPromptUI : MonoBehaviour
{
    public static PickupPromptUI Instance { get; private set; }

    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;

    private Object currentTarget;

    private void Awake()
    {
        Instance = this;

        if (promptRoot == null)
            promptRoot = gameObject;

        promptRoot.SetActive(false);
    }

    public void Show(Object target, string message = "<color=#FFD476>[F]</color>   Nhặt")
    {
        if (target == null)
            return;

        currentTarget = target;
        promptText.text = message;
        promptRoot.SetActive(true);
    }

    public void Hide(Object target)
    {
        if (currentTarget != target)
            return;

        currentTarget = null;
        promptRoot.SetActive(false);
    }
}