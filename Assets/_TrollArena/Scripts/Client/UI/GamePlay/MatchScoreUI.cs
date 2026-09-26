using System.Collections.Generic;
using TrollArena.Client.Gift;
using TrollArena.Shared.Gift;
using TrollArena.Shared.Player;
using TrollArena.Shared.Room;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchScoreUI : MonoBehaviour
    {
        [SerializeField] private MatchPlayerScoreSlotUI[] matchPlayerScoreSlotUIs;
        [SerializeField] private MatchTeamScoreSlotUI[] matchTeamScoreSlotUIs;
        [SerializeField] private GameObject playerScoreContainer;
        [SerializeField] private GameObject teamScoreContainer;
        private RoomClientController roomClientController;
        [SerializeField] private ClientScoreState clientScoreState;
        private Dictionary<ulong, MatchPlayerScoreSlotUI> matchPlayers= new();
        private Dictionary<PlayerTeam, MatchTeamScoreSlotUI> teamPlayers= new();
        private bool initMap;
        

        private void OnEnable()
        {
            if(clientScoreState != null)
            {
                clientScoreState.ScoreChanged += MapPlayerScore;
                clientScoreState.TeamScoreChanged += MapTeamScore;
            }
            if (RoomClientController.Instance != null)
            {
                roomClientController = RoomClientController.Instance;
            }
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged += MapPlayerSlot;
                MapPlayerSlot(roomClientController.CurrentRoomState);
            }
        }

        private void OnDisable()
        {
            if (clientScoreState != null)
            {
                clientScoreState.ScoreChanged -= MapPlayerScore;
                clientScoreState.TeamScoreChanged -= MapTeamScore;
            }
            if (roomClientController != null)
            {
                roomClientController.RoomStateChanged -= MapPlayerSlot;
            }
            initMap = false;
            matchPlayers.Clear();
            teamPlayers.Clear();
        }

        private void MapPlayerSlot(RoomStateSnapshot roomStateSnapshot)
        {
            if (initMap) return;
            if (roomStateSnapshot == null) return;
            if(roomStateSnapshot.Players == null || roomStateSnapshot.Players.Length == 0) return;
            if(roomStateSnapshot.GameMode == GameMode.FFA)
            {
                playerScoreContainer.SetActive(true);
                teamScoreContainer.SetActive(false);
                int index = 0;
                foreach (RoomPlayerSnapshot playerSnapshot in roomStateSnapshot.Players)
                {
                    if (index >= matchPlayerScoreSlotUIs.Length) break;
                    matchPlayers.Add(playerSnapshot.ClientId, matchPlayerScoreSlotUIs[index]);
                    matchPlayerScoreSlotUIs[index].SetClientIdText(playerSnapshot.ClientId);
                    matchPlayerScoreSlotUIs[index].SetScoreText(0);
                    matchPlayerScoreSlotUIs[index].gameObject.SetActive(true);
                    index++;
                }
                if (roomStateSnapshot.Players.Length < matchPlayerScoreSlotUIs.Length)
                {
                    for (int i = roomStateSnapshot.Players.Length; i < matchPlayerScoreSlotUIs.Length; i++)
                    {
                        matchPlayerScoreSlotUIs[i].gameObject.SetActive(false);
                    }
                }
            } else if(roomStateSnapshot.GameMode == GameMode.TEAM_2V2)
            {
                playerScoreContainer.SetActive(false);
                teamScoreContainer.SetActive(true);
                teamPlayers.Add(PlayerTeam.TEAM_A, matchTeamScoreSlotUIs[0]);
                matchTeamScoreSlotUIs[0].SetTeamText(PlayerTeam.TEAM_A);
                matchTeamScoreSlotUIs[0].SetTeamScore(0);
                teamPlayers.Add(PlayerTeam.TEAM_B, matchTeamScoreSlotUIs[1]);
                matchTeamScoreSlotUIs[1].SetTeamText(PlayerTeam.TEAM_B);
                matchTeamScoreSlotUIs[1].SetTeamScore(0);
            }
            initMap = true;
        } 

        private void MapPlayerScore(Dictionary<ulong, int> carriedScore)
        {
            if(carriedScore == null || carriedScore.Count <=0) return;
            foreach(ulong clientId in carriedScore.Keys)
            {
                if (!matchPlayers.TryGetValue(clientId, out MatchPlayerScoreSlotUI matchPlayerScoreSlotUI)) continue;
                if(!carriedScore.TryGetValue(clientId, out int totalScore)) continue;
                matchPlayerScoreSlotUI.SetScoreText(totalScore);
            }
        }

        private void MapTeamScore(Dictionary<PlayerTeam, int> teamScores)
        {
            if(teamScores == null || teamScores.Count <=0) return;
            foreach (PlayerTeam team in teamScores.Keys)
            {
                if (!teamPlayers.TryGetValue(team, out MatchTeamScoreSlotUI matchTeamScoreSlotUI)) continue;
                if (!teamScores.TryGetValue(team, out int teamScore)) continue;
                matchTeamScoreSlotUI.SetTeamScore(teamScore);
            }
        }
    }
}
