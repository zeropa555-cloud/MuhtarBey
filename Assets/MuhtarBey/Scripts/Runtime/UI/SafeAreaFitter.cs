// ============================================================================
// Muhtar Bey: Mahalle Kararları · SafeAreaFitter.cs
// Mekanik: Arayüzü telefonun güvenli alanına (çentik, yuvarlak köşe) sığdırır.
// Neden:   Çentikli telefonlarda göstergelerin ve butonların kesilmemesi için.
// ============================================================================

using UnityEngine;

namespace MuhtarBey.UI
{
    /// <summary>Çentikli ve yuvarlak köşeli telefonlarda arayüzü güvenli alanın içinde tutar.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect lastSafeArea;
        private Vector2Int lastScreen;

        private void Awake() => Apply();

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || lastScreen.x != Screen.width || lastScreen.y != Screen.height)
                Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            lastScreen = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            var rt = (RectTransform)transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
