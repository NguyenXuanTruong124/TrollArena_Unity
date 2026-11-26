using UnityEngine;
using UnityEngine.InputSystem;
using TrollArena.Client.UI;

public class PickupFlyAnimationTester : MonoBehaviour
{
    [SerializeField] private Sprite testGiftSprite;
    [SerializeField] private Sprite testItemSprite;

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        // Nhấn 1 để test Gift
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            Debug.Log("[PICKUP TEST] Gift animation");

            PickupFlyAnimationUI.Instance?.PlayGift(testGiftSprite);
        }

        // Nhấn 2 để test Item
        if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            Debug.Log("[PICKUP TEST] Item animation");

            PickupFlyAnimationUI.Instance?.PlayItem(testItemSprite);
        }
    }
}