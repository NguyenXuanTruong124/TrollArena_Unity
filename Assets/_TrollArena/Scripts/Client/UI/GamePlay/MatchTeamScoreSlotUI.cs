using TMPro;
using TrollArena.Shared.Player;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchTeamScoreSlotUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text teamText;
        [SerializeField] private TMP_Text scoreText;

        public void SetTeamText(PlayerTeam team)
        {
            if(team == PlayerTeam.TEAM_A)
            {
                teamText.text = "Team A";
            } else if(team == PlayerTeam.TEAM_B)
            {
                teamText.text = "Team B";
            }
        }

        public void SetTeamScore(int score) 
        {
            scoreText.text = score.ToString();
        }
    }
}
