using TMPro;
using UnityEngine;
using TrollArena.Client.Auth;

namespace TrollArena.Client.UI.Room
{
    public class UserProfileUI : MonoBehaviour
    {
        [Header("Profile Display")]
        [Tooltip("Text hiển thị tên người chơi (Text_Name)")]
        [SerializeField] private TMP_Text nameText;

        [Header("Wallet Display (Optional)")]
        [Tooltip("Text hiển thị Gems (nếu có)")]
        [SerializeField] private TMP_Text gemsText;

        [Tooltip("Text hiển thị Coins (nếu có)")]
        [SerializeField] private TMP_Text coinsText;

        [Header("Format")]
        [SerializeField] private string defaultName = "Guest";

        private void Awake()
        {
            FindComponentsIfNeeded();
        }

        private void OnEnable()
        {
            FindComponentsIfNeeded();

            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnLoginSuccess += HandleLoginSuccess;
                AuthManager.Instance.OnLogout += HandleLogout;
            }

            UpdateProfileDisplay();
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnLoginSuccess -= HandleLoginSuccess;
                AuthManager.Instance.OnLogout -= HandleLogout;
            }
        }

        private void Start()
        {
            UpdateProfileDisplay();
        }

        private void FindComponentsIfNeeded()
        {
            if (nameText == null)
            {
                // Tự động tìm Text_Name ở con của Table_Profile
                Transform foundName = transform.Find("Text_Name");
                if (foundName != null)
                {
                    nameText = foundName.GetComponent<TMP_Text>();
                }
                else
                {
                    nameText = GetComponentInChildren<TMP_Text>();
                }
            }

            // Tự động tìm Gems và Coins ở các Table lân cận (nếu chưa gán)
            if (transform.parent != null)
            {
                if (gemsText == null)
                {
                    Transform foundGems = transform.parent.Find("Table_Gems/Text (TMP)");
                    if (foundGems == null) foundGems = transform.parent.Find("Table_Gems");
                    if (foundGems != null) gemsText = foundGems.GetComponentInChildren<TMP_Text>();
                }

                if (coinsText == null)
                {
                    Transform foundCoins = transform.parent.Find("Table_Coin/Text (TMP)");
                    if (foundCoins == null) foundCoins = transform.parent.Find("Table_Coin");
                    if (foundCoins != null) coinsText = foundCoins.GetComponentInChildren<TMP_Text>();
                }
            }
        }

        private void HandleLoginSuccess(UserData user)
        {
            UpdateProfileDisplay(user);
        }

        private void HandleLogout()
        {
            ClearProfileDisplay();
        }

        public void UpdateProfileDisplay(UserData user = null)
        {
            if (user == null && AuthManager.Instance != null)
            {
                user = AuthManager.Instance.CurrentUser;
            }

            if (user != null)
            {
                string displayName = !string.IsNullOrWhiteSpace(user.displayName)
                    ? user.displayName
                    : (!string.IsNullOrWhiteSpace(user.username) ? user.username : defaultName);

                if (nameText != null)
                {
                    nameText.text = displayName;
                }

                if (user.wallets != null)
                {
                    if (gemsText != null)
                    {
                        gemsText.text = user.wallets.gems.ToString("N0");
                    }

                    if (coinsText != null)
                    {
                        coinsText.text = user.wallets.coins.ToString("N0");
                    }
                }
            }
            else
            {
                if (nameText != null)
                {
                    nameText.text = defaultName;
                }
            }
        }

        public void ClearProfileDisplay()
        {
            if (nameText != null)
            {
                nameText.text = defaultName;
            }

            if (gemsText != null)
            {
                gemsText.text = "0";
            }

            if (coinsText != null)
            {
                coinsText.text = "0";
            }
        }
    }
}
