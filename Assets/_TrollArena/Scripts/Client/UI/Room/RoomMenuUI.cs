using TMPro;
using TrollArena.Client.Audio;
using TrollArena.Client.Scene;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI.Room
{
    public class RoomMenuUI : MonoBehaviour
    {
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


        private RoomClientController roomClientController;

        private void OnEnable()
        {
            if (RoomClientController.Instance == null) return;
            roomClientController = RoomClientController.Instance;
            AudioManager.Instance?.PlayMenuMusic();
            createRoomButton.onClick.AddListener(HandleCreateRoomClicked);
            joinRoomButton.onClick.AddListener(HandleJoinRoomClicked);
            roomClientController.RoomEntered += HandleRoomEntered;
            openCreateRoomButton.onClick.AddListener(HandleOpenCreateRoomClicked);
            backFromCreateRoomPanel.onClick.AddListener(HandleBackToMainCanvasClicked);
            backFromJoinRoomPanel.onClick.AddListener(HandleBackToMainCanvasClicked);
            openJoinRoomButton.onClick.AddListener(HandleOpenJoinRoomClicked);
            ffaButton.onClick.AddListener(HandleFFASelected);
            team2V2Button.onClick.AddListener(HandleTeam2V2Selected);
            roomIdInput.onValueChanged.AddListener(HandleRoomCodeChanged);
            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(false);


        }

        private void OnDisable()
        {
            createRoomButton.onClick.RemoveListener(HandleCreateRoomClicked);
            joinRoomButton.onClick.RemoveListener(HandleJoinRoomClicked);
            openCreateRoomButton.onClick.RemoveListener(HandleOpenCreateRoomClicked);
            backFromCreateRoomPanel.onClick.RemoveListener(HandleBackToMainCanvasClicked);
            backFromJoinRoomPanel.onClick.RemoveListener(HandleBackToMainCanvasClicked);
            openJoinRoomButton.onClick.RemoveListener(HandleOpenJoinRoomClicked);
            ffaButton.onClick.RemoveListener(HandleFFASelected);
            team2V2Button.onClick.RemoveListener(HandleTeam2V2Selected);
            roomIdInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);
            if (roomClientController != null)
            {
                roomClientController.RoomEntered -= HandleRoomEntered;
            }
        }

        private void HandleCreateRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            Debug.Log(
                $"[ROOM MENU UI] Creating room. " +
                $"GameMode={selectedMode}"
            );

            roomClientController.CreateRoom(selectedMode);
        }

        private void HandleJoinRoomClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            string roomId = roomIdInput.text.Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(roomId))
            {
                Debug.LogWarning(
                    "[ROOM MENU UI] Room ID is empty."
                );
                return;
            }

            Debug.Log(
                $"[ROOM MENU UI] Joining room. " +
                $"RoomId={roomId}"
            );

            roomClientController.JoinRoom(roomId);
        }

        private void HandleRoomEntered(string roomId)
        {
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
            ffaSelectedVisual.SetActive(selectedMode == GameMode.FFA);
            team2V2SelectedVisual.SetActive(selectedMode == GameMode.TEAM_2V2);
        }
    }
}