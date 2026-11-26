using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrollArena.Client.Auth;
using TrollArena.Client.Profile;

namespace TrollArena.Client.UI.Room
{
    public class UserProfileUI : MonoBehaviour
    {
        [Header("Profile Display")]
        [Tooltip("Text hiển thị tên người chơi (Text_Name)")]
        [SerializeField] private TMP_Text nameText;

        [Header("Avatar Display")]
        [Tooltip("Image hiển thị ảnh avatar người chơi")]
        [SerializeField] private Image avatarImage;

        [Tooltip("ScriptableObject chứa danh sách avatar (nếu để trống sẽ tự lấy từ Resources)")]
        [SerializeField] private AvatarDatabaseSO avatarDatabase;

        [Header("Wallet Display (Optional)")]
        [Tooltip("Text hiển thị Gems (nếu có)")]
        [SerializeField] private TMP_Text gemsText;

        [Tooltip("Text hiển thị Coins (nếu có)")]
        [SerializeField] private TMP_Text coinsText;

        [Header("Profile Panel Reference")]
        [Tooltip("Button để click mở Profile (kéo chính Table_Profile hoặc Button vào đây, nếu để trống script sẽ tự lấy/thêm Button)")]
        [SerializeField] private Button profileButton;

        [Tooltip("GameObject Profile_Panel để mở khi click vào thanh Profile (kéo Profile_Panel từ Hierarchy vào đây)")]
        [SerializeField] private GameObject profilePanel;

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
                AuthManager.Instance.OnProfileLoaded += HandleLoginSuccess;
                AuthManager.Instance.OnProfileUpdated += HandleLoginSuccess;
                AuthManager.Instance.OnLogout += HandleLogout;
            }

            UpdateProfileDisplay();
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnLoginSuccess -= HandleLoginSuccess;
                AuthManager.Instance.OnProfileLoaded -= HandleLoginSuccess;
                AuthManager.Instance.OnProfileUpdated -= HandleLoginSuccess;
                AuthManager.Instance.OnLogout -= HandleLogout;
            }
        }

        private void Start()
        {
            if (profileButton == null)
            {
                profileButton = GetComponent<Button>();
                if (profileButton == null)
                {
                    profileButton = gameObject.AddComponent<Button>();
                    profileButton.transition = Selectable.Transition.None;
                }
            }

            profileButton.onClick.RemoveListener(OpenProfilePanel);
            profileButton.onClick.AddListener(OpenProfilePanel);

            UpdateProfileDisplay();
        }

        public void OpenProfilePanel()
        {
            if (profilePanel == null)
            {
                // Tự động tìm Profile_Panel trong Canvas nếu chưa gán
                Transform canvas = transform.root.Find("Canvas");
                if (canvas == null && transform.parent != null && transform.parent.parent != null)
                {
                    canvas = transform.parent.parent;
                }
                if (canvas != null)
                {
                    Transform found = canvas.Find("Profile_Panel");
                    if (found != null) profilePanel = found.gameObject;
                }

                if (profilePanel == null)
                {
                    GameObject foundObj = GameObject.Find("Profile_Panel");
                    if (foundObj != null) profilePanel = foundObj;
                }
            }

            if (profilePanel != null)
            {
                RectTransform rt = profilePanel.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                profilePanel.SetActive(true);
            }
            else
            {
                Debug.LogWarning("[USER PROFILE UI] profilePanel chưa được gán! Vui lòng kéo GameObject 'Profile_Panel' vào trường Profile Panel trên Table_Profile.");
            }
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

            // Tự động tìm avatar Image nếu chưa gán
            if (avatarImage == null)
            {
                Transform foundAvatar = transform.Find("Avatar");
                if (foundAvatar == null) foundAvatar = transform.Find("Image_Avatar");
                if (foundAvatar == null) foundAvatar = transform.Find("Avatar_Mask/Avatar");
                if (foundAvatar != null) avatarImage = foundAvatar.GetComponent<Image>();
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

                if (avatarImage != null)
                {
                    AvatarDatabaseSO db = avatarDatabase != null ? avatarDatabase : AvatarDatabaseSO.Instance;
                    if (db != null)
                    {
                        avatarImage.sprite = db.GetAvatarSprite(user.avatar, AvatarType.Circle);
                    }
                }

                var wallet = user.ActiveWallet;
                if (wallet != null)
                {
                    if (gemsText != null)
                    {
                        gemsText.text = wallet.gems.ToString("N0");
                    }

                    if (coinsText != null)
                    {
                        coinsText.text = wallet.coins.ToString("N0");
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
