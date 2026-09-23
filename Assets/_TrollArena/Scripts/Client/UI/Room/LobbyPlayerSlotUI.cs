using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    public class LobbyPlayerSlotUI : MonoBehaviour
    {
        [SerializeField] private Image avatar;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text statusText;

        public void SetPlayer(
            string playerName,
            bool isReady,
            bool isHost,
            bool isLocalPlayer)
        {
            playerNameText.text = playerName;
            if (isHost)
            {
                playerNameText.text += " [HOST]";
            }
            if (isLocalPlayer)
            {
                playerNameText.text += " [YOU]";
            }
            statusText.text = isReady ? "READY" : "NOT READY";
            gameObject.SetActive(true);
        }

        public void Clear()
        {
            playerNameText.text = "";
            statusText.text = "";
            gameObject.SetActive(false);
        }
    }
}
