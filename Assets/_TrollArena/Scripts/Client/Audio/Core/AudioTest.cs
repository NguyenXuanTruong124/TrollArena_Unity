using UnityEngine;
using UnityEngine.InputSystem;

namespace TrollArena.Client.Audio
{
    public class AudioTest : MonoBehaviour
    {
        private void Start()
        {
            AudioManager.Instance?.PlayMenuMusic();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current == null)
                return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame)
                AudioManager.Instance?.PlayMenuMusic();

            if (Keyboard.current.digit2Key.wasPressedThisFrame)
                AudioManager.Instance?.PlayLobbyMusic();

            if (Keyboard.current.digit3Key.wasPressedThisFrame)
                AudioManager.Instance?.PlayGameplayMusic();

            if (Keyboard.current.digit4Key.wasPressedThisFrame)
                AudioManager.Instance?.PlayButtonClick();
#endif
        }
    }
}