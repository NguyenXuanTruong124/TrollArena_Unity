using UnityEngine;
using UnityEngine.InputSystem;

public class GameCursorController : MonoBehaviour
{
    private bool isLocked;
    private bool isResultShowing;

    private void OnEnable()
    {
        LockCursor();
    }

    private void Update()
    {
        if (isResultShowing)
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                UnlockCursor();
            }
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            UnlockCursor();
        }
        else if (!isLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            LockCursor();
        }
    }

    public void LockCursor()
    {
        if (isResultShowing) return;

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

    public void SetResultShowing(bool showing)
    {
        isResultShowing = showing;

        if (showing)
        {
            UnlockCursor();
        }
        else
        { 
            LockCursor(); 
        } 
    }
}