using UnityEngine;
using UnityEngine.InputSystem;

public class GameCursorController : MonoBehaviour
{
    private bool isLocked;
    private bool isResultShowing;
    private bool isSettingsShowing;
    private TrollArena.Client.UI.Settings.SettingsUIController settingsController;

    public void RegisterSettings(TrollArena.Client.UI.Settings.SettingsUIController controller)
    {
        settingsController = controller;
    }

    private void OnEnable()
    {
        LockCursor();
    }

    private void Update()
    {
        if (isResultShowing || isSettingsShowing)
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                UnlockCursor();
            }
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsController != null)
            {
                settingsController.ToggleSetting();
            }
            else
            {
                UnlockCursor();
            }
            return;
        }
        else if (!isLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            LockCursor();
        }
    }

    public void LockCursor()
    {
        if (isResultShowing || isSettingsShowing) return;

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
        else if (!isSettingsShowing)
        { 
            LockCursor(); 
        } 
    }

    public void SetSettingsShowing(bool showing)
    {
        isSettingsShowing = showing;

        if (showing)
        {
            UnlockCursor();
        }
        else if (!isResultShowing)
        { 
            LockCursor(); 
        } 
    }
}