using TrollArena.Client.Player;
using TrollArena.Shared.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI.GamePlay
{
    public class PlayerStatusView : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Image staminaFill;
        [SerializeField] private Image weightFill;

        private NetworkPlayerHealth networkPlayerHealth;
        private NetworkPlayerStamina networkPlayerStamina;

        private void Start()
        {
            TryBindToLocalPlayer();
        }

        private void OnEnable()
        {
            TryBindToLocalPlayer();
        }

        public void TryBindToLocalPlayer()
        {
            if (networkPlayerHealth != null && networkPlayerStamina != null)
                return;

            ClientPlayerSetup localPlayer = LocalPlayerProvider.LocalPlayer;
            if (localPlayer != null)
            {
                Bind(
                    localPlayer.GetComponent<NetworkPlayerHealth>(),
                    localPlayer.GetComponent<NetworkPlayerStamina>()
                );
            }
        }

        public bool ReconcileReconnect(NetworkPlayerHealth health, NetworkPlayerStamina stamina)
        {
            if (!isActiveAndEnabled || health == null || stamina == null || !health.IsSpawned || !stamina.IsSpawned ||
                healthFill == null || staminaFill == null || weightFill == null) return false;
            if (networkPlayerHealth != health || networkPlayerStamina != stamina) Bind(health, stamina);
            else RefreshAll();
            return healthFill.fillAmount == Mathf.Clamp01((float)health.Health.Value / health.MaxHealth) &&
                staminaFill.fillAmount == Mathf.Clamp01((float)(stamina.currentStamina.Value / stamina.MaxStamina)) &&
                weightFill.fillAmount == Mathf.Clamp01((float)((stamina.MaxStamina - stamina.availableStamina.Value) / stamina.MaxStamina));
        }
        public void Bind(
            NetworkPlayerHealth health,
            NetworkPlayerStamina stamina)
        {
            Unbind();

            networkPlayerHealth = health;
            networkPlayerStamina = stamina;

            if (networkPlayerHealth != null)
            {
                networkPlayerHealth.Health.OnValueChanged += UpdateHealthBar;
            }

            if (networkPlayerStamina != null)
            {
                networkPlayerStamina.currentStamina.OnValueChanged += UpdateStaminaBar;
                networkPlayerStamina.availableStamina.OnValueChanged += UpdateWeightBar;
            }

            RefreshAll();
        }

        public void Unbind()
        {
            if (networkPlayerHealth != null)
            {
                networkPlayerHealth.Health.OnValueChanged -= UpdateHealthBar;
            }

            if (networkPlayerStamina != null)
            {
                networkPlayerStamina.currentStamina.OnValueChanged -= UpdateStaminaBar;
                networkPlayerStamina.availableStamina.OnValueChanged -= UpdateWeightBar;
            }

            networkPlayerHealth = null;
            networkPlayerStamina = null;
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void RefreshAll()
        {
            if (networkPlayerHealth != null)
            {
                RefreshHealth(networkPlayerHealth.Health.Value);
            }

            if (networkPlayerStamina != null)
            {
                RefreshStamina(networkPlayerStamina.currentStamina.Value);
                RefreshWeight(networkPlayerStamina.availableStamina.Value);
            }
        }

        private void UpdateHealthBar(int previousValue, int newValue)
        {
            RefreshHealth(newValue);
        }

        private void UpdateStaminaBar(double previousValue, double newValue)
        {
            RefreshStamina(newValue);
        }

        private void UpdateWeightBar(double previousValue, double newValue)
        {
            RefreshWeight(newValue);
        }

        private void RefreshHealth(int currentHealth)
        {
            if (healthFill == null || networkPlayerHealth == null)
                return;

            healthFill.fillAmount = Mathf.Clamp01(
                (float)currentHealth / networkPlayerHealth.MaxHealth
            );
        }

        private void RefreshStamina(double currentStamina)
        {
            if (staminaFill == null || networkPlayerStamina == null)
                return;

            staminaFill.fillAmount = Mathf.Clamp01(
                (float)(currentStamina / networkPlayerStamina.MaxStamina)
            );
        }

        private void RefreshWeight(double availableStamina)
        {
            if (weightFill == null || networkPlayerStamina == null)
                return;

            double weight =
                networkPlayerStamina.MaxStamina - availableStamina;

            weightFill.fillAmount = Mathf.Clamp01(
                (float)(weight / networkPlayerStamina.MaxStamina)
            );
        }
    }
}
