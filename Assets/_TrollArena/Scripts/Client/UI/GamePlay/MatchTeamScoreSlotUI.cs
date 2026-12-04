using TMPro;
using TrollArena.Shared.Player;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchTeamScoreSlotUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text teamText;
        [SerializeField] private TMP_Text scoreText;

        [Header("Glow")]
        [Tooltip("GameObject Glow phát sáng khi người chơi thuộc team này")]
        [SerializeField] private GameObject teamGlow;

        public bool HasReconnectPresentation => teamText != null && scoreText != null;
        public bool IsReconnectScoreReady(PlayerTeam team, int score) => HasReconnectPresentation &&
            scoreText.text == score.ToString() && teamText.text == (team == PlayerTeam.TEAM_A ? "Team A" : "Team B");
        private void Awake()
        {
            AutoFindGlow();
        }

        private void Reset()
        {
            AutoFindGlow();
        }

        private void AutoFindGlow()
        {
            if (teamGlow != null) return;

            Transform found = transform.Find("Glow-Team A");
            if (found == null) found = transform.Find("Glow_Team B");
            if (found == null) found = transform.Find("Glow-Team B");
            if (found == null) found = transform.Find("Glow_Team A");

            if (found == null)
            {
                foreach (Transform child in transform)
                {
                    if (child.name.ToLower().Contains("glow"))
                    {
                        found = child;
                        break;
                    }
                }
            }

            if (found != null)
            {
                teamGlow = found.gameObject;
            }
        }

        public void SetTeamText(PlayerTeam team)
        {
            if (team == PlayerTeam.TEAM_A)
            {
                teamText.text = "Team A";
            }
            else if (team == PlayerTeam.TEAM_B)
            {
                teamText.text = "Team B";
            }
        }

        public void SetTeamScore(int score) 
        {
            scoreText.text = score.ToString();
        }

        public void SetGlow(bool isLocalTeam)
        {
            AutoFindGlow();
            if (teamGlow != null)
            {
                teamGlow.SetActive(isLocalTeam);
            }
        }
    }
}
