using UnityEngine;
using UnityEngine.EventSystems;

namespace TrollArena.Client.UI.Shop
{
    /// <summary>
    /// Gắn vào UI (ví dụ RawImage hiển thị 3D Preview).
    /// Bắt sự kiện kéo chuột hoặc vuốt cảm ứng để xoay nhân vật 3D trên bục xem trước.
    /// </summary>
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
            // Được gọi khi nhấn xuống vùng preview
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

