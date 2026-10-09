using UnityEngine;
using UnityEngine.InputSystem;

public class GameCursorController : MonoBehaviour
{
    private bool isLocked;

    private void OnEnable()
    {
        LockCursor();
    }

    private void Update()
    {
        // Nhấn ESC để mở khóa chuột
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            UnlockCursor();
        }

        // Click chuột trái để khóa lại
        else if (!isLocked &&
                 Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame)
        {
            LockCursor();
        }
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        isLocked = true;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isLocked = false;
    }

    private void OnDisable()
    {
        UnlockCursor();
    }
}