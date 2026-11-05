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
        [SerializeField] private TrollArena.Client.Profile.AvatarDatabaseSO avatarDatabase;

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
                var db = avatarDatabase != null ? avatarDatabase : TrollArena.Client.Profile.AvatarDatabaseSO.Instance;
                if (db != null)
                {
                    Sprite sprite = db.GetAvatarSprite(avatarId, TrollArena.Client.Profile.AvatarType.Circle);
                    if (sprite != null)
                    {
                        avatar.sprite = sprite;
                        avatar.preserveAspect = true;
                    }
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

        public void SetStatus(string status)
        {
            if (statusText != null)
            {
                statusText.text = status;
            }
        }
    }
}
