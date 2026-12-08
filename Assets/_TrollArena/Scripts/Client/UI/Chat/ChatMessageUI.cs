using TMPro;
using TrollArena.Shared.Chat;
using UnityEngine;

namespace TrollArena.Client.UI
{
    public class ChatMessageUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;

        [Header("Channel Colors")]
        [SerializeField] private Color allChatColor = Color.white;
        [SerializeField] private Color teamChatColor = new Color32(135, 202, 255, 255);

        public void Bind(ChatMessage message)
        {
            if (messageText == null) return;

            bool isTeamChat = message.Channel == ChatChannel.Team;
            string channel = isTeamChat ? "[Team]" : "[All]";

            messageText.richText = false;
            messageText.color = isTeamChat ? teamChatColor : allChatColor;
            messageText.text = $"{channel} {message.SenderName}: {message.Content}";
        }
    }
}