using System;
using System.Collections.Generic;
using TMPro;
using TrollArena.Client.Chat;
using TrollArena.Client.UI.Settings;
using TrollArena.Shared.Chat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TrollArena.Client.UI
{
    [DefaultExecutionOrder(-100)]
    public class GameplayChatUI : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private ClientChatController chatController;

        [Header("Chat Panels")]
        [SerializeField] private GameObject messagePanel;
        [SerializeField] private GameObject inputPanel;

        [Header("Message List")]
        [SerializeField] private ScrollRect messageScrollView;
        [SerializeField] private RectTransform messageContent;
        [SerializeField] private ChatMessageUI messagePrefab;

        [Header("Input")]
        [SerializeField] private TMP_InputField chatInputField;
        [SerializeField] private TMP_Text channelText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button sendButton;

        [Header("Settings")]
        [SerializeField] private float autoHideDuration = 8f;
        [SerializeField] private Color allChannelColor = new Color32(241, 211, 145, 255);
        [SerializeField] private Color teamChannelColor = new Color32(135, 202, 255, 255);

        private const int MaxVisibleMessages = 30;

        private readonly Queue<ChatMessageUI> messageViews = new();

        private bool isTyping;
        private bool scrollToBottomRequested;
        private float hideAt;

        public bool IsTyping => isTyping;

        public event Action<bool> TypingStateChanged;
        [SerializeField] private SettingsUIController settingsUIController;
        private void OnEnable()
        {
            if (chatController == null) return;

            chatController.MessageReceived += HandleMessageReceived;
            chatController.ChannelChanged += HandleChannelChanged;
            chatController.MessagesCleared += HandleMessagesCleared;
            chatController.ChatAvailabilityChanged += HandleChatAvailabilityChanged;

            sendButton.onClick.AddListener(SendMessage);

            HandleChannelChanged(chatController.CurrentChannel);
            HandleChatAvailabilityChanged(chatController.IsChatAvailable);

            foreach (ChatMessage message in chatController.Messages)
            {
                HandleMessageReceived(message);
            }
        }

        private void OnDisable()
        {
            if (chatController != null)
            {
                chatController.MessageReceived -= HandleMessageReceived;
                chatController.ChannelChanged -= HandleChannelChanged;
                chatController.MessagesCleared -= HandleMessagesCleared;
                chatController.ChatAvailabilityChanged -= HandleChatAvailabilityChanged;
            }

            sendButton.onClick.RemoveListener(SendMessage);

            CloseChat();
            ClearMessageViews();
        }

        private void Update()
        {
            if (chatController == null || !chatController.IsChatAvailable)
                return;

            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
            {
                HandleKeyboardInput(keyboard);
            }

            if (!isTyping && messagePanel.activeSelf && Time.unscaledTime >= hideAt)
            {
                messagePanel.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!scrollToBottomRequested || !messagePanel.activeInHierarchy)
                return;

            scrollToBottomRequested = false;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(messageContent);

            messageScrollView.StopMovement();
            messageScrollView.verticalNormalizedPosition = 0f;
        }

        private void HandleKeyboardInput(Keyboard keyboard)
        {
            bool enterPressed = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;

            if (!isTyping)
            {
                if (enterPressed)
                    OpenChat();

                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseChat();
                return;
            }

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                chatController.ToggleChannel();
                chatInputField.ActivateInputField();
                return;
            }

            if (enterPressed)
            {
                SendMessage();
            }
        }

        public void OpenChat()
        {
            if (settingsUIController != null && settingsUIController.IsSettingsShowing) return;
            if (isTyping || chatController == null || !chatController.IsChatAvailable)
                return;

            isTyping = true;
            ClientChatInputLock.SetLocked(true);
            messagePanel.SetActive(true);
            inputPanel.SetActive(true);

            chatInputField.SetTextWithoutNotify(string.Empty);
            chatInputField.Select();
            chatInputField.ActivateInputField();

            RefreshHint();

            scrollToBottomRequested = true;

            TypingStateChanged?.Invoke(true);
        }

        public void CloseChat()
        {
            bool wasTyping = isTyping;

            isTyping = false;
            ClientChatInputLock.SetLocked(false);
            chatInputField.DeactivateInputField();
            chatInputField.SetTextWithoutNotify(string.Empty);

            inputPanel.SetActive(false);

            hideAt = Time.unscaledTime + autoHideDuration;

            RefreshHint();

            if (wasTyping)
                TypingStateChanged?.Invoke(false);
        }

        private void SendMessage()
        {
            if (!isTyping || chatController == null)
                return;

            string content = chatInputField.text;

            if (string.IsNullOrWhiteSpace(content))
            {
                CloseChat();
                return;
            }

            if (!chatController.TrySendMessage(content))
            {
                chatInputField.ActivateInputField();
                return;
            }

            CloseChat();
        }

        private void HandleMessageReceived(ChatMessage message)
        {
            while (messageViews.Count >= MaxVisibleMessages)
            {
                ChatMessageUI oldestMessage = messageViews.Dequeue();

                if (oldestMessage != null)
                {
                    oldestMessage.gameObject.SetActive(false);
                    Destroy(oldestMessage.gameObject);
                }
            }

            ChatMessageUI messageView = Instantiate(messagePrefab, messageContent);

            messageView.Bind(message);
            messageViews.Enqueue(messageView);

            messagePanel.SetActive(true);

            hideAt = Time.unscaledTime + autoHideDuration;
            scrollToBottomRequested = true;
        }

        private void HandleChannelChanged(ChatChannel channel)
        {
            bool isTeamChat = channel == ChatChannel.Team;

            channelText.text = isTeamChat ? "[Team]" : "[All]";
            channelText.color = isTeamChat ? teamChannelColor : allChannelColor;
        }

        private void HandleMessagesCleared()
        {
            CloseChat();
            ClearMessageViews();

            messagePanel.SetActive(false);
        }

        private void HandleChatAvailabilityChanged(bool available)
        {
            if (!available)
            {
                CloseChat();
                ClearMessageViews();

                messagePanel.SetActive(false);
                hintText.gameObject.SetActive(false);

                return;
            }

            RefreshHint();
        }

        private void ClearMessageViews()
        {
            while (messageViews.Count > 0)
            {
                ChatMessageUI messageView = messageViews.Dequeue();

                if (messageView != null)
                {
                    messageView.gameObject.SetActive(false);
                    Destroy(messageView.gameObject);
                }
            }

            scrollToBottomRequested = false;
        }

        private void RefreshHint()
        {
            bool available = chatController != null && chatController.IsChatAvailable;

            hintText.gameObject.SetActive(available);

            if (!available) return;

            if (!isTyping)
            {
                hintText.text = "Press Enter to chat";
                return;
            }

            hintText.text = chatController.CanUseTeamChat
                ? "Enter: Send | Tab: Channel | Esc: Close"
                : "Enter: Send | Esc: Close";
        }
    }
}