using System;

using System.Collections;
using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Auth;
using TrollArena.Client.Network;
using TrollArena.Client.Scene;
using TrollArena.Client.UI.Common;
using TrollArena.Shared.Room;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Room
{
    public class RoomMenuUI : MonoBehaviour
    {
        private bool isRequestingTopUp = false;
        private Coroutine topUpPollingCoroutine;
        private string currentRoomCode = "";
        private bool isCreateRoomRequest = false;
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

        [Header("Shop")]
        [Tooltip("Bảng Shop UI (ShopPanel)")]
        [SerializeField] private GameObject shopPanel;
        [Tooltip("Nút mở Shop (Table_Shop)")]
        [SerializeField] private Button openShopButton;

        [Header("Inventory")]
        [Tooltip("Bảng Inventory UI (InventoryPanel)")]
        [SerializeField] private GameObject inventoryPanel;
        [Tooltip("Nút mở Túi đồ (Table_Inventory / Button_Inventory)")]
        [SerializeField] private Button openInventoryButton;

        [Header("Top Up / Payment")]
        [Tooltip("Nút dấu cộng nạp tiền (Table_Gems/Button_Cộng)")]
        [SerializeField] private Button addGemsButton;

        [Tooltip("Đường link web nạp game")]
        [SerializeField] private string topUpUrl = "https://trollarena.kaelvercula.me/";

        // NEW: Multiplayer connection
        [Header("Networking")]
        [SerializeField] private ClientMultiplayerBootstrap multiplayerBootstrap;
        [SerializeField] private ServerManagerApi serverManagerApi;
        [SerializeField] private float connectionTimeout = 20f;
        [Header("Room Request Feedback")]
        [SerializeField] private TMP_Text createRoomErrorText;
        [SerializeField] private TMP_Text joinRoomErrorText;

        [SerializeField] private float roomResponseTimeout = 10f;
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
                roomClientController.RoomCreateFailed += HandleRoomCreateFailed;
                roomClientController.RoomJoinFailed += HandleRoomJoinFailed;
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

            if (roomIdInput != null)
            {
                int maxLen = (roomCodeTexts != null && roomCodeTexts.Length > 0) ? roomCodeTexts.Length : 6;
                roomIdInput.characterLimit = maxLen;
                roomIdInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);
                roomIdInput.onValueChanged.AddListener(HandleRoomCodeChanged);
            }

            // Gắn sự kiện click vào các ô hiển thị mã phòng để tự động focus
            if (roomCodeTexts != null)
            {
                for (int i = 0; i < roomCodeTexts.Length; i++)
                {
                    if (roomCodeTexts[i] == null) continue;
                    GameObject targetObj = (roomCodeTexts[i].transform.parent != null && roomCodeTexts[i].transform.parent != transform)
                        ? roomCodeTexts[i].transform.parent.gameObject
                        : roomCodeTexts[i].gameObject;

                    Button btn = targetObj.GetComponent<Button>();
                    if (btn == null)
                    {
                        btn = targetObj.AddComponent<Button>();
                        btn.transition = Selectable.Transition.None;
                    }
                    btn.onClick.RemoveListener(OnRoomCodeDigitBoxClicked);
                    btn.onClick.AddListener(OnRoomCodeDigitBoxClicked);
                }
            }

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

            if (openShopButton != null)
            {
                openShopButton.onClick.RemoveListener(HandleOpenShopClicked);
            }

            if (addGemsButton != null)
            {
                addGemsButton.onClick.RemoveListener(HandleTopUpClicked);
                addGemsButton.onClick.AddListener(HandleTopUpClicked);
            }

            if (openShopButton == null && mainPanel != null)
            {
                Transform foundShop = mainPanel.transform.Find("Table_Shop");
                if (foundShop != null)
                {
                    openShopButton = foundShop.GetComponent<Button>();
                    if (openShopButton == null) openShopButton = foundShop.gameObject.AddComponent<Button>();
                }
            }

            if (openShopButton != null)
            {
                openShopButton.onClick.RemoveListener(HandleOpenShopClicked);
                openShopButton.onClick.AddListener(HandleOpenShopClicked);
            }

            // Kiểm tra an toàn: Nếu kéo nhầm nút Table_Inventory vào ô inventoryPanel
            if (inventoryPanel != null && inventoryPanel.name.IndexOf("Table_", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Debug.LogWarning("[ROOM MENU UI] Phát hiện kéo nhầm Table_Inventory vào inventoryPanel, đang tự sửa lại...");
                if (openInventoryButton == null) openInventoryButton = inventoryPanel.GetComponent<Button>();
                inventoryPanel = null;
            }

            if (openInventoryButton == null && mainPanel != null)
            {
                Transform foundInven = mainPanel.transform.Find("Table_Inventory") ?? mainPanel.transform.Find("Table_Inven") ?? mainPanel.transform.Find("Button_Inventory");
                if (foundInven != null)
                {
                    openInventoryButton = foundInven.GetComponent<Button>();
                    if (openInventoryButton == null) openInventoryButton = foundInven.gameObject.AddComponent<Button>();
                }
            }

            if (openInventoryButton != null)
            {
                openInventoryButton.gameObject.SetActive(true);
                openInventoryButton.onClick.RemoveListener(HandleOpenInventoryClicked);
                openInventoryButton.onClick.AddListener(HandleOpenInventoryClicked);
            }

            if (inventoryPanel == null)
            {
                // Tìm kiếm cả khi panel đang bị disable
                foreach (var t in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (t.name.Equals("InventoryPanel", StringComparison.OrdinalIgnoreCase) && t.scene.isLoaded)
                    {
                        inventoryPanel = t;
                        break;
                    }
                }
            }
            if (inventoryPanel != null && !inventoryPanel.name.StartsWith("Table_"))
            {
                inventoryPanel.SetActive(false);
            }

            if (shopPanel == null)
            {
                var found = GameObject.Find("ShopPanel");
                if (found != null) shopPanel = found;
            }

            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (inventoryPanel != null) inventoryPanel.SetActive(false);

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
            Debug.LogError(
        $"[ROOM TEST 3] OnDisable CALLED. " +
        $"Processing={isProcessingRequest}"
    );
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

            if (createRoomButton != null)
            {
                createRoomButton.interactable = true;
                createRoomButton.onClick.RemoveListener(HandleCreateRoomClicked);
            }

            if (joinRoomButton != null)
            {
                joinRoomButton.interactable = true;
                joinRoomButton.onClick.RemoveListener(HandleJoinRoomClicked);
            }

            if (openCreateRoomButton != null) openCreateRoomButton.onClick.RemoveListener(HandleOpenCreateRoomClicked);
            if (backFromCreateRoomPanel != null) backFromCreateRoomPanel.onClick.RemoveListener(HandleBackToMainCanvasClicked);
            if (backFromJoinRoomPanel != null) backFromJoinRoomPanel.onClick.RemoveListener(HandleBackToMainCanvasClicked);
            if (openJoinRoomButton != null) openJoinRoomButton.onClick.RemoveListener(HandleOpenJoinRoomClicked);
            if (ffaButton != null) ffaButton.onClick.RemoveListener(HandleFFASelected);
            if (team2V2Button != null) team2V2Button.onClick.RemoveListener(HandleTeam2V2Selected);
            if (roomIdInput != null) roomIdInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);

            if (addGemsButton != null)
            {
                addGemsButton.onClick.RemoveListener(HandleTopUpClicked);
            }

            if (openInventoryButton != null)
            {
                openInventoryButton.onClick.RemoveListener(HandleOpenInventoryClicked);
            }

            if (roomClientController != null)
            {
                roomClientController.RoomEntered -= HandleRoomEntered;
                roomClientController.RoomCreateFailed -= HandleRoomCreateFailed;
                roomClientController.RoomJoinFailed -= HandleRoomJoinFailed;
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

            string roomId = (!string.IsNullOrEmpty(currentRoomCode) ? currentRoomCode : roomIdInput != null ? roomIdInput.text : "").Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(roomId))
            {
                Debug.LogWarning(
                    "[ROOM MENU UI] Room ID is empty."
                );
                ShowRoomError("Enter a room code.", false);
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
            Debug.LogError("[ROOM TEST 1] ProcessRoomRequest START");
            isProcessingRequest = true;
            isCreateRoomRequest = createRoom;
            createRoomButton.interactable = false;
            joinRoomButton.interactable = false;
            ClearRoomErrors();

            if (AuthManager.Instance == null ||
                !AuthManager.Instance.IsLoggedIn)
            {
                ShowRoomError("Please log in first.", createRoom);
                FinishRoomRequest();
                yield break;
            }

            if (multiplayerBootstrap == null)
                multiplayerBootstrap =
                    FindFirstObjectByType<ClientMultiplayerBootstrap>();
            Debug.LogError(
    $"[ROOM DEBUG] MultiplayerBootstrap found = " +
    $"{multiplayerBootstrap != null}"
);
            if (multiplayerBootstrap != null)
            {
                serverManagerApi = multiplayerBootstrap.GetComponent<ServerManagerApi>();
            }

            if (serverManagerApi == null)
            {
                serverManagerApi = FindFirstObjectByType<ServerManagerApi>();
            }
            if (roomClientController == null)
                roomClientController = RoomClientController.Instance;

            NetworkManager networkManager = NetworkManager.Singleton;

            if (multiplayerBootstrap == null ||
                serverManagerApi == null ||
                roomClientController == null ||
                networkManager == null)
            {
                ShowRoomError(
                    "Unable to connect right now. Please restart the game and try again.",
                    createRoom
                );
                FinishRoomRequest();
                yield break;
            }

            // Bước 1: Hỏi Server Manager
            ManagedRoomInfo managedRoom = null;
            string apiError = null;

            if (createRoom)
            {
                yield return serverManagerApi.CreateRoom(
                    result => managedRoom = result,
                    error => apiError = error
                );
            }
            else
            {
                yield return serverManagerApi.GetRoom(
                    roomId,
                    result => managedRoom = result,
                    error => apiError = error
                );
            }
            Debug.LogError("[ROOM TEST 2] Server Manager API FINISHED");
            if (!string.IsNullOrEmpty(apiError) || managedRoom == null)
            {
                ShowRoomError(
                    apiError ?? "Room not found.",
                    createRoom
                );
                FinishRoomRequest();
                yield break;
            }

            // Bước 2: Kiểm tra trạng thái NGO hiện tại.
            // Không đổi endpoint khi đang kết nối server khác.
            Debug.LogError(
    $"[ROOM CHECK] " +
    $"IsListening={networkManager.IsListening}, " +
    $"IsClient={networkManager.IsClient}, " +
    $"IsConnectedClient={networkManager.IsConnectedClient}, " +
    $"LocalReady={roomClientController.IsLocalRoomClientReady}"
);
            if (networkManager.IsListening)
            {
                Debug.LogWarning(
                    "[ROOM CHECK] Phát hiện kết nối cũ chưa tắt. Đang tự động Shutdown NetworkManager trước khi kết nối phòng mới..."
                );
                networkManager.Shutdown();
                yield return new WaitForSecondsRealtime(0.2f);
            }

            // Bước 3: Cập nhật IP và port từ Manager
            if (!multiplayerBootstrap.SetServerEndpoint(
                managedRoom.serverIp,
                managedRoom.port,
                managedRoom.relayTicket))
            {
                ShowRoomError(
                    "Unable to connect to the game server. Please try again.",
                    createRoom
                );
                FinishRoomRequest();
                yield break;
            }

            Debug.Log(
                $"[ROOM MENU UI] Target Room={managedRoom.roomId}, " +
                $"Server={managedRoom.serverIp}:{managedRoom.port}"
            );

            // Bước 4: Cho server mới thời gian khởi động.
            // Đây là khoảng chờ tạm thời, chưa phải readiness check.
            if (createRoom)
                yield return new WaitForSecondsRealtime(0.5f);

            multiplayerBootstrap.Connect();

            float startTime = Time.realtimeSinceStartup;
            Debug.Log(
    $"[ROOM DEBUG] Before wait: " +
    $"Connected={networkManager.IsConnectedClient}, " +
    $"LocalReady={roomClientController.IsLocalRoomClientReady}, " +
    $"UIActive={gameObject.activeInHierarchy}"
);
            float nextDebugTime = 0f;
            // Bước 5: Chờ NGO kết nối và local player spawn
            while (!networkManager.IsConnectedClient ||
                   !roomClientController.IsLocalRoomClientReady)
            {
                if (Time.realtimeSinceStartup >= nextDebugTime)
                {
                    Debug.LogWarning(
                        $"[ROOM DEBUG] Waiting: " +
                        $"Connected={networkManager.IsConnectedClient}, " +
                        $"LocalReady={roomClientController.IsLocalRoomClientReady}"
                    );

                    nextDebugTime = Time.realtimeSinceStartup + 1f;
                }
                if (Time.realtimeSinceStartup - startTime >= connectionTimeout)
                {
                    ShowRoomError(
                        "Connection timed out. Please try again.",
                        createRoom
                    );

                    if (networkManager.IsListening)
                        networkManager.Shutdown();

                    FinishRoomRequest();
                    yield break;
                }

                yield return null;
            }

            // Bước 6: Gửi RPC đến đúng Dedicated Server
            if (createRoom)
            {
                Debug.Log(
                    $"[ROOM MENU UI] CreateRoomRpc: {managedRoom.roomId}"
                );
                Debug.Log("[ROOM DEBUG] Sending CreateRoomRpc NOW");
                roomClientController.CreateRoom(gameMode);
            }
            else
            {
                Debug.Log(
                    $"[ROOM MENU UI] JoinRoomRpc: {managedRoom.roomId}"
                );

                roomClientController.JoinRoom(managedRoom.roomId);
            }

            float responseStartTime = Time.realtimeSinceStartup;

            while (isProcessingRequest)
            {
                if (Time.realtimeSinceStartup - responseStartTime
                    >= roomResponseTimeout)
                {
                    ShowRoomError(
                        "Server did not respond to room request.",
                        createRoom
                    );

                    FinishRoomRequest();
                    yield break;
                }

                yield return null;
            }
        }


        // NEW: Reset UI after sending request or encountering an error
        private void FinishRoomRequest()
        {
            isProcessingRequest = false;
            roomRequestCoroutine = null;

            createRoomButton.interactable = true;
            joinRoomButton.interactable = true;
        }
        private void ShowRoomError(string error, bool isCreate)
        {
            string actionName = isCreate ? "Create room" : "Join room";
            Debug.LogError($"[ROOM MENU UI] {actionName} failed: {error}");

            string displayError = !string.IsNullOrWhiteSpace(error)
                ? error
                : (isCreate ? "Create room failed." : "Failed to join room.");

            NotificationPopupUI.ShowError(displayError);

            TMP_Text target = isCreate
                ? createRoomErrorText
                : joinRoomErrorText;

            if (target != null && NotificationPopupUI.Instance == null)
            {
                target.gameObject.SetActive(true);
                target.ShowAnimatedError(displayError);
            }
        }

        private void ClearRoomErrors()
        {
            if (createRoomErrorText != null)
            {
                createRoomErrorText.ClearAnimatedError();
                createRoomErrorText.gameObject.SetActive(false);
            }

            if (joinRoomErrorText != null)
            {
                joinRoomErrorText.ClearAnimatedError();
                joinRoomErrorText.gameObject.SetActive(false);
            }
        }

        private void HandleRoomCreateFailed(string error)
        {
            Debug.LogWarning($"[ROOM MENU UI] Create failed: {error}");

            ShowRoomError(error, true);
            FinishRoomRequest();
        }

        private void HandleRoomJoinFailed(string error)
        {
            Debug.LogWarning($"[ROOM MENU UI] Join failed: {error}");

            ShowRoomError(error, false);
            FinishRoomRequest();
        }
        private void HandleRoomEntered(string roomId)
        {
            Debug.Log(
                $"[ROOM MENU UI] Entered room successfully. RoomId={roomId}"
            );
            FinishRoomRequest();

            // Nếu người chơi chủ động bấm Tạo phòng mới thì luôn vào Lobby ngay lập tức
            if (isCreateRoomRequest)
            {
                AudioManager.Instance?.PlayLobbyMusic();
                ClientSceneManager.Instance.ShowLobby();
                return;
            }

            // Nếu người chơi nhập mã vào phòng (Join / Rejoin trận đang diễn ra)
            StartCoroutine(RouteEnteredRoomRoutine(roomId));
        }

        private IEnumerator RouteEnteredRoomRoutine(string enteredRoomId)
        {
            // Chờ snapshot trạng thái đúng của phòng vừa vào từ Server gửi tới (tối đa 2 giây)
            float waitTimer = 0f;
            while (roomClientController != null && waitTimer < 2.0f)
            {
                var snap = roomClientController.CurrentRoomState;
                if (snap != null && (string.IsNullOrEmpty(enteredRoomId) || string.Equals(snap.RoomId, enteredRoomId, System.StringComparison.OrdinalIgnoreCase)))
                {
                    break;
                }
                waitTimer += Time.unscaledDeltaTime;
                yield return null;
            }

            var currentRoom = roomClientController != null ? roomClientController.CurrentRoomState : null;
            if (currentRoom != null && (currentRoom.RoomState == RoomState.IN_MATCH || currentRoom.RoomState == RoomState.STARTING))
            {
                Debug.Log("[ROOM MENU UI] 🔄 Room is currently IN_MATCH. Rejoining gameplay directly!");
                AudioManager.Instance?.PlayGameplayMusic();
                ClientSceneManager.Instance.ShowGameplay();
            }
            else
            {
                AudioManager.Instance?.PlayLobbyMusic();
                ClientSceneManager.Instance.ShowLobby();
            }
        }

        private void HandleOpenCreateRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            selectedMode = GameMode.FFA;
            UpdateGameModeVisual();
            mainPanel.SetActive(false);
            createRoomPanel.SetActive(true);
        }

        private void HandleOpenShopClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (shopPanel != null)
            {
                shopPanel.SetActive(true);
            }
        }

        private void HandleOpenInventoryClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(true);
            }
        }

        private void HandleBackToMainCanvasClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            ClearRoomCodeDisplay();
            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        private void HandleOpenJoinRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            ClearRoomCodeDisplay();
            mainPanel.SetActive(false);
            joinRoomPanel.SetActive(true);

            if (roomIdInput != null)
            {
                roomIdInput.Select();
                roomIdInput.ActivateInputField();
            }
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
            currentRoomCode = roomCode;

            if (roomIdInput != null && roomIdInput.text != roomCode)
            {
                roomIdInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);
                roomIdInput.text = roomCode;
                roomIdInput.caretPosition = roomCode.Length;
                roomIdInput.stringPosition = roomCode.Length;
                roomIdInput.onValueChanged.AddListener(HandleRoomCodeChanged);
            }

            UpdateRoomCodeVisuals();
        }

        private void Update()
        {
            if (joinRoomPanel != null && joinRoomPanel.activeInHierarchy)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    // Ưu tiên 1: Phím Backspace luôn xóa được ký tự cuối cùng trong mọi trường hợp (kể cả khi input field đang focus)
                    if (kb.backspaceKey.wasPressedThisFrame)
                    {
                        RemoveLastRoomCodeChar();
                        return;
                    }

                    // Ưu tiên 2: Phím Enter để vào phòng ngay
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    {
                        HandleJoinRoomClicked();
                        return;
                    }
                }

                // Nếu người chơi chưa focus vào InputField, bắt phím New Input System trực tiếp
                if (roomIdInput == null || !roomIdInput.isFocused)
                {
                    HandleRoomCodeKeyboardInput();
                }
            }
        }

        #region Room Code Input Helpers
        private static readonly Key[] NumberKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        private void HandleRoomCodeKeyboardInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // 1. Quét hàng phím số (0 - 9) và Numpad (0 - 9)
            for (int i = 0; i <= 9; i++)
            {
                if (kb[NumberKeys[i]].wasPressedThisFrame || kb[NumpadKeys[i]].wasPressedThisFrame)
                {
                    AddRoomCodeChar((char)('0' + i));
                    return;
                }
            }

            // 2. Quét chữ cái (A - Z)
            for (Key k = Key.A; k <= Key.Z; k++)
            {
                if (kb[k].wasPressedThisFrame)
                {
                    AddRoomCodeChar((char)('A' + (k - Key.A)));
                    return;
                }
            }

            // Phím xóa lùi Backspace
            if (kb.backspaceKey.wasPressedThisFrame)
            {
                RemoveLastRoomCodeChar();
            }
            // Phím Enter để vào phòng ngay
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                HandleJoinRoomClicked();
            }
        }

        private void RemoveLastRoomCodeChar()
        {
            if (currentRoomCode.Length > 0)
            {
                currentRoomCode = currentRoomCode.Substring(0, currentRoomCode.Length - 1);
                SyncRoomCodeToInputField();
                UpdateRoomCodeVisuals();
            }
        }

        private void SyncRoomCodeToInputField()
        {
            if (roomIdInput != null)
            {
                roomIdInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);
                roomIdInput.text = currentRoomCode;
                roomIdInput.caretPosition = currentRoomCode.Length;
                roomIdInput.stringPosition = currentRoomCode.Length;
                roomIdInput.onValueChanged.AddListener(HandleRoomCodeChanged);
            }
        }

        private void AddRoomCodeChar(char c)
        {
            int maxLen = (roomCodeTexts != null && roomCodeTexts.Length > 0) ? roomCodeTexts.Length : 6;
            if (currentRoomCode.Length < maxLen)
            {
                currentRoomCode += char.ToUpperInvariant(c);
                SyncRoomCodeToInputField();
                UpdateRoomCodeVisuals();
            }
        }

        private void UpdateRoomCodeVisuals()
        {
            if (roomCodeTexts == null) return;

            for (int i = 0; i < roomCodeTexts.Length; i++)
            {
                if (roomCodeTexts[i] == null) continue;

                if (i < currentRoomCode.Length)
                {
                    roomCodeTexts[i].text = currentRoomCode[i].ToString();
                }
                else
                {
                    roomCodeTexts[i].text = "";
                }
            }
        }

        private void ClearRoomCodeDisplay()
        {
            currentRoomCode = "";
            SyncRoomCodeToInputField();
            UpdateRoomCodeVisuals();
            ClearRoomErrors();
        }

        private void OnRoomCodeDigitBoxClicked()
        {
            if (roomIdInput != null)
            {
                roomIdInput.Select();
                roomIdInput.ActivateInputField();
                roomIdInput.caretPosition = currentRoomCode.Length;
                roomIdInput.stringPosition = currentRoomCode.Length;
            }
        }
        #endregion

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

            // Đồng bộ ngay danh sách kho đồ và trang bị từ Backend khi đăng nhập
            if (ShopApiClient.Instance != null && AuthManager.Instance != null && AuthManager.Instance.IsLoggedIn)
            {
                StartCoroutine(ShopApiClient.Instance.FetchMyInventory(null, null));
            }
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
