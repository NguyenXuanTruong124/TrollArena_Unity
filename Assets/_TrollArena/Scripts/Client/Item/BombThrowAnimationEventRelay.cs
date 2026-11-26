using TrollArena.Client.Player;
using UnityEngine;

namespace TrollArena.Client.Item
{
    public class BombThrowAnimationEventRelay : MonoBehaviour
    {
        [SerializeField]
        private ClientPlayerAnimator playerAnimator;

        public void OnBombRelease()
        {
            playerAnimator?.OnBombRelease();
        }

        public void OnBombThrowFinished()
        {
            playerAnimator?.OnBombThrowFinished();
        }
        public void OnPlaceItem()
        {
            playerAnimator?.OnPlaceItem();
        }

        public void OnPlaceFinished()
        {
            playerAnimator?.OnPlaceFinished();
        }
        public void OnPickup()
        {
            playerAnimator?.OnPickup();
        }

        public void OnPickupFinished()
        {
            playerAnimator?.OnPickupFinished();
        }
    }
}