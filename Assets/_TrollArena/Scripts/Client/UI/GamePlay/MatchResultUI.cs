using TrollArena.Client.Result;
using TrollArena.Client.Scene;
using TrollArena.Shared.Result;
using TrollArena.Shared.Room;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class MatchResultUI : MonoBehaviour
    {
        [SerializeField] private ClientMatchResultState clientMatchResultState;

        [Header("Panels")]
        [SerializeField] private GameObject endGamePanel;
        [SerializeField] private GameObject tableWinner;
        [SerializeField] private Image inGameBackground;
        [SerializeField] private GameObject endGameCanvas;
        [SerializeField] private GameObject inGameCanvas;

        [Header("Player Results")]
        [SerializeField] private MatchPlayerScoreSlotUI[] playerScoreSlots;
        [SerializeField] private MatchPlayerScoreSlotUI winnerSlot;

        [Header("Buttons")]
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        private RoomClientController roomClientController;
        [SerializeField] private GameObject map;
        [Header("Cursor")]
        [SerializeField] private GameCursorController gameCursorController;

        private void OnEnable()
        {
            if (clientMatchResultState != null)
            {
                clientMatchResultState.MatchResultChanged += HandleMatchResult;
            }
            if (clientMatchResultState.HasMatchResult)
            {
                HandleMatchResult(clientMatchResultState.CurrentMatchResult);
            }
            roomClientController = RoomClientController.Instance;
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged += HandleRoomStateChanged;
                roomClientController.RoomLeft += HandleRoomLeft;
                if (roomClientController.CurrentRoomState != null)
                {
                    HandleRoomStateChanged(roomClientController.CurrentRoomState);
                }
            }
            mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            lobbyButton.onClick.AddListener(HandleReturnToLobbyClicked);
            playAgainButton.onClick.AddListener(HandleReturnToLobbyClicked);
        }

        private void OnDisable()
        {
            if (clientMatchResultState != null)
            {
                clientMatchResultState.MatchResultChanged -= HandleMatchResult;
            }
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= HandleRoomStateChanged;
                roomClientController.RoomLeft -= HandleRoomLeft;
            }
            mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
            lobbyButton.onClick.RemoveListener(HandleReturnToLobbyClicked);
            playAgainButton.onClick.RemoveListener(HandleReturnToLobbyClicked);
        }

        private void HandleMatchResult(MatchResultSnapshot snapshot)
        {
            endGamePanel.SetActive(true);
            gameCursorController?.SetResultShowing(true);
            RenderPlayerResults(snapshot);
            RenderWinner(snapshot);
        }

        private void RenderPlayerResults(MatchResultSnapshot snapshot)
        {
            PlayerMatchResultSnapshot[] results = snapshot.PlayerMatchResultSnapshots;

            if (results == null || playerScoreSlots == null) return;

            for (int i = 0; i < playerScoreSlots.Length; i++)
            {
                MatchPlayerScoreSlotUI slot = playerScoreSlots[i];

                if (slot == null) continue;

                if (i >= results.Length)
                {
                    slot.Clear();
                    continue;
                }

                PlayerMatchResultSnapshot result = results[i];

                slot.gameObject.SetActive(true);

                slot.SetResult(
                    result.ClientId,
                    result.Score,
                    result.Rank
                );
            }
        }

        private void RenderWinner(MatchResultSnapshot snapshot)
        {
            if (winnerSlot == null) return;

            if (snapshot.CurrentGameMode == GameMode.FFA)
            {
                PlayerMatchResultSnapshot[] results =
                    snapshot.PlayerMatchResultSnapshots;

                if (results == null || results.Length == 0)
                {
                    winnerSlot.Clear();
                    return;
                }

                PlayerMatchResultSnapshot winner = results[0];

                winnerSlot.gameObject.SetActive(true);

                winnerSlot.SetResult(
                    winner.ClientId,
                    winner.Score,
                    winner.Rank
                );

                return;
            }

            if (snapshot.CurrentGameMode == GameMode.TEAM_2V2)
            {
                winnerSlot.gameObject.SetActive(false);
            }
        }

        private void HandleRoomStateChanged(RoomStateSnapshot snapshot)
        {
            if (snapshot == null) return;

            switch (snapshot.RoomState)
            {
                case RoomState.IN_MATCH:
                    gameCursorController?.SetResultShowing(false);
                    if (inGameBackground != null)
                    {
                        inGameBackground.enabled = false;
                    }

                    if (endGameCanvas != null)
                    {
                        endGameCanvas.SetActive(false);
                    }

                    break;

                case RoomState.ENDED:
                    if (endGameCanvas != null)
                    {
                        if (map != null) map.SetActive(false);
                        if (inGameCanvas != null) inGameCanvas.SetActive(false);
                        endGameCanvas.SetActive(true);
                    }

                    break;
                case RoomState.LOBBY:
                    ClientSceneManager.Instance.ShowLobby();
                    break;
            }
        }


        private void HandleMainMenuClicked()
        {
            if (roomClientController == null)
                return;
            mainMenuButton.interactable = false;
            roomClientController.LeaveRoom();
        }

        private void HandleRoomLeft()
        {
            ClientSceneManager.Instance.ShowRoomMenu();
        }

        private void HandleReturnToLobbyClicked()
        {
            if (roomClientController == null || roomClientController.CurrentRoomState == null) return;

            if (roomClientController.CurrentRoomState.RoomState != RoomState.ENDED) return;

            lobbyButton.interactable = false;
            playAgainButton.interactable = false;

            roomClientController.ReturnToLobby();

            ClientSceneManager.Instance.ShowLobby();
        }
    }
}