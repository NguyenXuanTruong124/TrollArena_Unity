using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class MatchPlayerScoreSlotUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text clientIdText;
        [SerializeField] private TMP_Text scoreText; 

        public void SetClientIdText(ulong clientId)
        {
            this.clientIdText.text = clientId.ToString();
        }

        public void SetScoreText(int score)
        {
            this.scoreText.text = score.ToString();
        }
    }
}
