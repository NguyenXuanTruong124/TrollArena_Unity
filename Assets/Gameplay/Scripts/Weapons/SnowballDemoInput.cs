using UnityEngine;
using UnityEngine.InputSystem;

namespace Capstone.Gameplay.Weapons
{
    // Optional local preview only. Production inventory/network code calls TryFire itself.
    public sealed class SnowballDemoInput : MonoBehaviour
    {
        public SnowballShooter shooter;
        private System.Collections.IEnumerator Start()
        {
            yield return null; // Allow GameHudCanvas.Start to construct ItemView first.
            var hud=FindFirstObjectByType<Capstone.Gameplay.UI.GameHudCanvas>();
            if(hud!=null && hud.ItemView!=null)hud.ItemView.PreviewLauncher();
        }
        private void Update()
        {
            if(shooter!=null && Application.isFocused && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
                shooter.TryFire();
        }
    }
}
