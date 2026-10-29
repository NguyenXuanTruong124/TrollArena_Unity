
using System.Collections;
using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.Network;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Room
{
    public class RoomMenuUI : MonoBehaviour
    {
        private bool isRequestingTopUp = false;
        private Coroutine topUpPollingCoroutine;
        [Header("Create Room")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject createRoomPanel;
        [SerializeField] private Button createRoomButton;
        [SerializeField] private Button openCreateRoomButton;
        [SerializeField] private Button backFromCreateRoomPanel;
        [SerializeField] private Button ffaButton;
        [SerializeField] private Button team2V2Button;
        [SerializeField] private GameObject ffaSelectedVisual;
        [SerializeField] private GameObject team2V2SelectedVisual;
        [SerializeField] private GameMode selectedMode = GameMode.FFA;

        [Header("Join Room")]
        [SerializeField] private GameObject joinRoomPanel;
        [SerializeField] private TMP_InputField roomIdInput;
        [SerializeField] private Button joinRoomButton;
        [SerializeField] private Button openJoinRoomButton;
        [SerializeField] private TMP_Text[] roomCodeTexts;
        [SerializeField] private Button backFromJoinRoomPanel;

        [Header("Profile")]
        [Tooltip("Text hiển thị tên người chơi ở Table_Profile/Text_Name")]
        [SerializeField] private TMP_Text profileNameText;

        [Header("Top Up / Payment")]
        [Tooltip("Nút dấu cộng nạp tiền (Table_Gems/Button_Cộng)")]
        [SerializeField] private Button addGemsButton;

        [Tooltip("Đường link web nạp game")]
        [SerializeField] private string topUpUrl = "https://trollarena.kaelvercula.me/";

        // NEW: Multiplayer connection
        [Header("Networking")]
        [SerializeField] private ClientMultiplayerBootstrap multiplayerBootstrap;
        [SerializeField] private float connectionTimeout = 20f;

        private RoomClientController roomClientController;

        // NEW: Prevent duplicate room requests
        private Coroutine roomRequestCoroutine;
        private bool isProcessingRequest;

        private void OnEnable()
        {
            roomClientController = RoomClientController.Instance;

            if (roomClientController != null)
            {
                roomClientController.RoomEntered += HandleRoomEntered;
            }
            else
            {
                Debug.LogWarning(
                    "[ROOM MENU UI] RoomClientController not found."
                );
            }

            AudioManager.Instance?.PlayMenuMusic();

            createRoomButton.onClick.AddListener(HandleCreateRoomClicked);
            joinRoomButton.onClick.AddListener(HandleJoinRoomClicked);
            openCreateRoomButton.onClick.AddListener(HandleOpenCreateRoomClicked);
            backFromCreateRoomPanel.onClick.AddListener(HandleBackToMainCanvasClicked);
            backFromJoinRoomPanel.onClick.AddListener(HandleBackToMainCanvasClicked);
            openJoinRoomButton.onClick.AddListener(HandleOpenJoinRoomClicked);
            ffaButton.onClick.AddListener(HandleFFASelected);
            team2V2Button.onClick.AddListener(HandleTeam2V2Selected);
            roomIdInput.onValueChanged.AddListener(HandleRoomCodeChanged);

            if (addGemsButton == null && mainPanel != null)
            {
                Transform found = mainPanel.transform.Find("Table_Gems/Button_Cộng");
                if (found == null) found = mainPanel.transform.Find("Table_Gems/Button_Cong");
                if (found != null)
                {
                    addGemsButton = found.GetComponent<Button>();
                    if (addGemsButton == null) addGemsButton = found.gameObject.AddComponent<Button>();
                }
            }

            if (addGemsButton != null)
            {
                addGemsButton.onClick.RemoveListener(HandleTopUpClicked);
                addGemsButton.onClick.AddListener(HandleTopUpClicked);
            }

            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(false);

            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnLoginSuccess += HandleLoginSuccess;
                AuthManager.Instance.OnProfileLoaded += HandleLoginSuccess;
                AuthManager.Instance.OnProfileUpdated += HandleLoginSuccess;
                AuthManager.Instance.OnLogout += HandleLogout;
            }

            UpdateProfileVisual();
        }

        private void Start()
        {
            UpdateProfileVisual();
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

            // NEW: Stop pending request when UI is disabled
            if (roomRequestCoroutine != null)
            {
                StopCoroutine(roomRequestCoroutine);
                roomRequestCoroutine = null;
            }

            isProcessingRequest = false;

            if (topUpPollingCoroutine != null)
            {
                StopCoroutine(topUpPollingCoroutine);
                topUpPollingCoroutine = null;
            }

            createRoomButton.interactable = true;
            joinRoomButton.interactable = true;

            createRoomButton.onClick.RemoveListener(HandleCreateRoomClicked);
            joinRoomButton.onClick.RemoveListener(HandleJoinRoomClicked);
            openCreateRoomButton.onClick.RemoveListener(HandleOpenCreateRoomClicked);
            backFromCreateRoomPanel.onClick.RemoveListener(HandleBackToMainCanvasClicked);
            backFromJoinRoomPanel.onClick.RemoveListener(HandleBackToMainCanvasClicked);
            openJoinRoomButton.onClick.RemoveListener(HandleOpenJoinRoomClicked);
            ffaButton.onClick.RemoveListener(HandleFFASelected);
            team2V2Button.onClick.RemoveListener(HandleTeam2V2Selected);
            roomIdInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);

            if (addGemsButton != null)
            {
                addGemsButton.onClick.RemoveListener(HandleTopUpClicked);
            }

            if (roomClientController != null)
            {
                roomClientController.RoomEntered -= HandleRoomEntered;
            }
        }

        public void HandleTopUpClicked()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (string.IsNullOrEmpty(topUpUrl))
            {
                Debug.LogWarning("[ROOM MENU UI] topUpUrl đang để trống!");
                return;
            }

            if (isRequestingTopUp) return;

            string targetUrl = topUpUrl.TrimEnd('/');
            if (!targetUrl.Contains("/topup") && !targetUrl.Contains("/nap-gems"))
            {
                targetUrl += "/topup";
            }

            if (AuthManager.Instance != null && AuthManager.Instance.IsLoggedIn)
            {
                isRequestingTopUp = true;
                Debug.Log("[ROOM MENU UI] Đang lấy SSO ticket để tự động đăng nhập Web nạp tiền...");
                AuthManager.Instance.RequestSsoTicket(
                    ticket =>
                    {
                        isRequestingTopUp = false;
                        string separator = targetUrl.Contains("?") ? "&" : "?";
                        string fullUrl = $"{targetUrl}{separator}ticket={ticket}";
                        Debug.Log($"[ROOM MENU UI] Mở trang nạp game kèm SSO ticket: {fullUrl}");
                        Application.OpenURL(fullUrl);
                        StartTopUpPolling();
                    },
                    error =>
                    {
                        isRequestingTopUp = false;
                        Debug.LogWarning($"[ROOM MENU UI] Không lấy được SSO ticket ({error}), mở web ở chế độ thường.");
                        Application.OpenURL(targetUrl);
                        StartTopUpPolling();
                    }
                );
            }
            else
            {
                Debug.Log($"[ROOM MENU UI] Chưa đăng nhập trong game, mở web ở chế độ thường: {targetUrl}");
                Application.OpenURL(targetUrl);
            }
        }

        private void StartTopUpPolling()
        {
            if (topUpPollingCoroutine != null)
            {
                StopCoroutine(topUpPollingCoroutine);
            }
            topUpPollingCoroutine = StartCoroutine(PollWalletAfterTopUpRoutine());
        }

        private IEnumerator PollWalletAfterTopUpRoutine()
        {
            int initialGems = AuthManager.Instance?.CurrentUser?.ActiveWallet?.gems ?? 0;
            Debug.Log($"[ROOM MENU UI] Bắt đầu tự động kiểm tra số dư sau nạp tiền (Số Gems hiện tại: {initialGems})...");

            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForSecondsRealtime(3f);

                if (AuthManager.Instance == null || !AuthManager.Instance.IsLoggedIn)
                    yield break;

                AuthManager.Instance.LoadMyProfile();

                int currentGems = AuthManager.Instance?.CurrentUser?.ActiveWallet?.gems ?? 0;
                if (currentGems > initialGems)
                {
                    Debug.Log($"[ROOM MENU UI] ✅ Đã nhận diện thanh toán thành công! Gems tăng từ {initialGems} -> {currentGems}");
                    topUpPollingCoroutine = null;
                    yield break;
                }
            }

            topUpPollingCoroutine = null;
        }

        private void HandleCreateRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (isProcessingRequest)
                return;

            Debug.Log(
                $"[ROOM MENU UI] Creating room. GameMode={selectedMode}"
            );

            GameMode requestedMode = selectedMode;

            // NEW: Connect first, then create room
            roomRequestCoroutine = StartCoroutine(
                ProcessRoomRequest(true, requestedMode, null)
            );
        }

        private void HandleJoinRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (isProcessingRequest)
                return;

            string roomId = roomIdInput.text.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(roomId))
            {
                Debug.LogWarning(
                    "[ROOM MENU UI] Room ID is empty."
                );
                return;
            }

            Debug.Log(
                $"[ROOM MENU UI] Joining room. RoomId={roomId}"
            );

            // NEW: Connect first, then join room
            roomRequestCoroutine = StartCoroutine(
                ProcessRoomRequest(false, selectedMode, roomId)
            );
        }

        // NEW: Wait for network connection and local room client
        private IEnumerator ProcessRoomRequest(
            bool createRoom,
            GameMode gameMode,
            string roomId)
        {
            isProcessingRequest = true;
            createRoomButton.interactable = false;
            joinRoomButton.interactable = false;

            if (AuthManager.Instance == null ||
                !AuthManager.Instance.IsLoggedIn)
            {
                Debug.LogWarning(
                    "[ROOM MENU UI] User is not logged in."
                );

                FinishRoomRequest();
                yield break;
            }

            if (multiplayerBootstrap == null)
            {
                multiplayerBootstrap = FindFirstObjectByType<ClientMultiplayerBootstrap>();
            }

            if (multiplayerBootstrap == null)
            {
                Debug.LogError(
                    "[ROOM MENU UI] ClientMultiplayerBootstrap not found."
                );

                FinishRoomRequest();
                yield break;
            }

            NetworkManager networkManager = NetworkManager.Singleton;

            if (networkManager == null)
            {
                Debug.LogError(
                    "[ROOM MENU UI] NetworkManager not found."
                );

                FinishRoomRequest();
                yield break;
            }

            if (roomClientController == null)
            {
                roomClientController = RoomClientController.Instance;
            }

            if (roomClientController == null)
            {
                Debug.LogError(
                    "[ROOM MENU UI] RoomClientController not found."
                );

                FinishRoomRequest();
                yield break;
            }

            // NEW: Start connection if necessary
            if (!networkManager.IsConnectedClient)
            {
                if (!networkManager.IsClient &&
                    !networkManager.IsServer)
                {
                    Debug.Log(
                        "[ROOM MENU UI] Connecting to Dedicated Server..."
                    );

                    multiplayerBootstrap.Connect();
                }
                else
                {
                    Debug.Log(
                        "[ROOM MENU UI] Waiting for existing connection..."
                    );
                }
            }

            float startTime = Time.realtimeSinceStartup;

            // NEW: Wait until local NetworkRoomClient is spawned
            while (!networkManager.IsConnectedClient ||
                   !roomClientController.IsLocalRoomClientReady)
            {
                if (!networkManager.IsClient && !networkManager.IsConnectedClient && (Time.realtimeSinceStartup - startTime > 2f))
                {
                    Debug.LogError(
                        "[ROOM MENU UI] Failed to connect to Dedicated Server. Please verify that the Game Server is running and serverAddress is correct."
                    );
                    FinishRoomRequest();
                    yield break;
                }

                if (Time.realtimeSinceStartup - startTime >= connectionTimeout)
                {
                    Debug.LogError(
                        "[ROOM MENU UI] Connection timed out. " +
                        "NetworkRoomClient is not ready."
                    );

                    FinishRoomRequest();
                    yield break;
                }

                yield return null;
            }

            Debug.Log(
                "[ROOM MENU UI] Connected. Local NetworkRoomClient ready."
            );

            // Existing room core remains unchanged
            if (createRoom)
            {
                Debug.Log(
                    $"[ROOM MENU UI] Sending CreateRoom. GameMode={gameMode}"
                );

                roomClientController.CreateRoom(gameMode);
            }
            else
            {
                Debug.Log(
                    $"[ROOM MENU UI] Sending JoinRoom. RoomId={roomId}"
                );

                roomClientController.JoinRoom(roomId);
            }

            FinishRoomRequest();
        }

        // NEW: Reset UI after sending request or encountering an error
        private void FinishRoomRequest()
        {
            isProcessingRequest = false;
            roomRequestCoroutine = null;

            createRoomButton.interactable = true;
            joinRoomButton.interactable = true;
        }

        private void HandleRoomEntered(string roomId)
        {
            Debug.Log(
                $"[ROOM MENU UI] Entered room successfully. RoomId={roomId}"
            );

            AudioManager.Instance?.PlayLobbyMusic();
            ClientSceneManager.Instance.ShowLobby();
        }

        private void HandleOpenCreateRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedMode = GameMode.FFA;
            UpdateGameModeVisual();
            mainPanel.SetActive(false);
            createRoomPanel.SetActive(true);
        }

        private void HandleBackToMainCanvasClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        private void HandleOpenJoinRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            roomIdInput.Select();
            roomIdInput.ActivateInputField();
            mainPanel.SetActive(false);
            joinRoomPanel.SetActive(true);
        }

        private void HandleFFASelected()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedMode = GameMode.FFA;
            UpdateGameModeVisual();
        }

        private void HandleTeam2V2Selected()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedMode = GameMode.TEAM_2V2;
            UpdateGameModeVisual();
        }

        private void HandleRoomCodeChanged(string roomCode)
        {
            roomCode = roomCode.Trim().ToUpperInvariant();

            for (int i = 0; i < roomCodeTexts.Length; i++)
            {
                if (i < roomCode.Length)
                {
                    roomCodeTexts[i].text = roomCode[i].ToString();
                }
                else
                {
                    roomCodeTexts[i].text = "";
                }
            }
        }

        private void UpdateGameModeVisual()
        {
            ffaSelectedVisual.SetActive(
                selectedMode == GameMode.FFA
            );

            team2V2SelectedVisual.SetActive(
                selectedMode == GameMode.TEAM_2V2
            );
        }

        private void HandleLoginSuccess(UserData user)
        {
            UpdateProfileVisual(user);
        }

        private void HandleLogout()
        {
            if (profileNameText != null)
            {
                profileNameText.text = "";
            }
        }

        public void UpdateProfileVisual(UserData user = null)
        {
            if (profileNameText == null)
            {
                if (mainPanel != null)
                {
                    Transform foundName = mainPanel.transform.Find("Table_Profile/Text_Name");
                    if (foundName != null) profileNameText = foundName.GetComponent<TMP_Text>();
                }

                if (profileNameText == null)
                {
                    GameObject profileObj = GameObject.Find("Table_Profile");
                    if (profileObj != null)
                    {
                        Transform foundName = profileObj.transform.Find("Text_Name");
                        if (foundName != null) profileNameText = foundName.GetComponent<TMP_Text>();
                    }
                }
            }

            if (profileNameText == null) return;

            if (user == null && AuthManager.Instance != null)
            {
                user = AuthManager.Instance.CurrentUser;
            }

            if (user != null)
            {
                string displayName = !string.IsNullOrWhiteSpace(user.displayName)
                    ? user.displayName
                    : (!string.IsNullOrWhiteSpace(user.username) ? user.username : "Guest");

                profileNameText.text = displayName;
            }
        }
    }
}
