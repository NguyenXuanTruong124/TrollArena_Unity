using TMPro;
using TrollArena.Shared.Combat;
using UnityEngine;

namespace TrollArena.Client.UI.GamePlay
{
    public class BombCountdownUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text countdownText;

        private NetworkBomb currentBomb;

        private void Awake()
        {
            SetVisible(false);
        }

        private void Update()
        {
            if (currentBomb == null)
                return;

            // Bomb đã despawn (nổ hoặc cancel).
            if (!currentBomb.IsSpawned)
            {
                Hide();
                return;
            }

            // Chưa nhận được thời điểm nổ từ server.
            // Tiếp tục giữ reference và đợi đồng bộ.
            if (currentBomb.ExplodeServerTime <= 0)
            {
                SetVisible(false);
                return;
            }

            float remaining =
                currentBomb.RemainingFuseTime;

            if (remaining <= 0f)
            {
                Hide();
                return;
            }

            SetVisible(true);

            if (countdownText != null)
            {
                countdownText.text =
                    $"{remaining:0.0}s";
            }
        }

        public void Show(NetworkBomb bomb)
        {
            if (bomb == null)
                return;

            currentBomb = bomb;

            // Để Update quyết định khi nào hiển thị.
            SetVisible(false);
        }

        public void Hide()
        {
            currentBomb = null;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (root != null &&
                root.activeSelf != visible)
            {
                root.SetActive(visible);
            }
        }
    }
}