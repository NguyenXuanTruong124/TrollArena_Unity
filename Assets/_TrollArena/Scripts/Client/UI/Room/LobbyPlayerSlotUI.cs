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
            bool isLocalPlayer,
            string avatarId = null)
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

            if (avatar != null)
            {
                var db = TrollArena.Client.Profile.AvatarDatabaseSO.Instance;
                if (db != null)
                {
                    avatar.sprite = db.GetAvatarSprite(avatarId);
                }
            }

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
