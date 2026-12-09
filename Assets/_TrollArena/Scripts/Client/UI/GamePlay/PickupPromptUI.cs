using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PickupPromptUI : MonoBehaviour
{
    public static PickupPromptUI Instance { get; private set; }

    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private float horizontalPadding = 48f;

    private Object currentTarget;
    private RectTransform backgroundRect;
    private float defaultBackgroundWidth;

    private void Awake()
    {
        Instance = this;

        if (promptRoot == null)
            promptRoot = gameObject;

        Image bgImage = promptRoot.GetComponentInChildren<Image>(true);
        backgroundRect = bgImage != null ? bgImage.rectTransform : promptRoot.GetComponent<RectTransform>();
        if (backgroundRect != null)
            defaultBackgroundWidth = backgroundRect.sizeDelta.x;

        promptRoot.SetActive(false);
    }

    public void Show(Object target, string message = "<color=#FFD476>[F]</color>   Pick up")
    {
        if (target == null)
            return;

        if (currentTarget == target && promptRoot != null && promptRoot.activeSelf && promptText != null && promptText.text == message)
            return;

        currentTarget = target;
        promptRoot.SetActive(true);

        if (promptText != null)
        {
            promptText.text = message;
            promptText.ForceMeshUpdate();

            if (backgroundRect != null)
            {
                float preferredWidth = promptText.GetPreferredValues(message).x;
                float targetWidth = Mathf.Max(defaultBackgroundWidth, preferredWidth + horizontalPadding);
                backgroundRect.sizeDelta = new Vector2(targetWidth, backgroundRect.sizeDelta.y);
            }
        }
    }

    public void Hide(Object target)
    {
        if (currentTarget != target)
            return;

        currentTarget = null;
        promptRoot.SetActive(false);
    }
}