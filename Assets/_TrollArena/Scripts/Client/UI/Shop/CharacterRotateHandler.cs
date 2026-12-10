using UnityEngine;
using UnityEngine.EventSystems;

namespace TrollArena.Client.UI.Shop
{
    public class CharacterRotateHandler : MonoBehaviour, IDragHandler, IEndDragHandler, IPointerDownHandler
    {
        [Tooltip("Tham chiếu trực tiếp đến CharacterPreviewStage (nếu để trống sẽ tự tìm qua Instance)")]
        [SerializeField] private CharacterPreviewStage previewStage;

        public void SetPreviewStage(CharacterPreviewStage stage)
        {
            previewStage = stage;
        }

        private CharacterPreviewStage TargetStage =>
            previewStage != null ? previewStage : CharacterPreviewStage.Instance;

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (TargetStage != null)
            {
                TargetStage.OnDragRotate(eventData.delta.x);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (TargetStage != null)
            {
                TargetStage.OnEndDrag();
            }
        }
    }
}

