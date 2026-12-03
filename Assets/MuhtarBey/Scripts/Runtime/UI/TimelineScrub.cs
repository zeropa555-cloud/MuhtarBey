// ============================================================================
// Muhtar Bey: Mahalle Kararları · TimelineScrub.cs
// Mekanik: Menüdeki zaman çizgisinde parmakla gezinme.
// Neden:   Geçmiş dönemleri kaydırarak inceleyebilmek için.
// ============================================================================

using UnityEngine;
using UnityEngine.EventSystems;

namespace MuhtarBey.UI
{
    /// <summary>Mahalle şeridinde sürükleme: dokunulan yere zıplamaz, parmağın kaydığı kadar (göreli) ilerler. Reigns gibi.</summary>
    public class TimelineScrub : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public System.Action<float> onScrubDelta; // şerit genişliğine oranla kayma (-1..1)
        public System.Action onRelease;

        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e)
        {
            var r = (RectTransform)transform;
            float w = r.rect.width * r.lossyScale.x;
            if (w > 1f) onScrubDelta?.Invoke(e.delta.x / w);
        }
        public void OnEndDrag(PointerEventData e) => onRelease?.Invoke();
    }
}
