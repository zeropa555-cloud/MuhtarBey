// ============================================================================
// Muhtar Bey: Mahalle Kararları · BlinkAnimator.cs
// Mekanik: Karakter portresinde arada bir göz kırpma.
// Neden:   Statik çizimleri canlı göstermek için ucuz bir yöntem; kapak sprite'ı yoksa hiçbir şey
//          yapmaz.
// ============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Göz kırpma: portrenin üstündeki göz kapağı katmanını arada bir kısa süre gösterir.
    /// Kapak sprite'ı yoksa hiçbir şey yapmaz.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class BlinkAnimator : MonoBehaviour
    {
        [Tooltip("İki göz kırpma arasındaki süre (saniye), bu aralıkta rastgele.")]
        [SerializeField] private Vector2 interval = new Vector2(2.5f, 5f);
        [Tooltip("Gözün kapalı kaldığı süre (saniye).")]
        [SerializeField] private float closedTime = 0.1f;
        [Tooltip("Çift göz kırpma ihtimali.")]
        [Range(0f, 1f)] [SerializeField] private float doubleBlinkChance = 0.2f;

        private Image image;
        private Coroutine loop;
        private bool paused;

        /// <summary>Gözler başka bir ifadedeyken (mutlu/kızgın) kırpmayı durdurur.</summary>
        public bool Paused
        {
            get => paused;
            set { paused = value; if (paused && image != null) image.enabled = false; }
        }

        private void Awake()
        {
            image = GetComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
        }

        public void SetSprite(Sprite lids)
        {
            if (image == null) image = GetComponent<Image>();
            image.sprite = lids;
            image.enabled = false;
            if (loop != null) StopCoroutine(loop);
            loop = lids != null && isActiveAndEnabled ? StartCoroutine(Loop()) : null;
        }

        /// <summary>Kod ile oluşturulan katmanlar için zamanlama ayarı.</summary>
        public void Configure(Vector2 newInterval, float shownTime, float doubleChance)
        {
            interval = newInterval;
            closedTime = shownTime;
            doubleBlinkChance = doubleChance;
        }

        /// <summary>Kırpma döngüsünü bozmadan kapak resmini değiştirir (ifade değişince).</summary>
        public void SwapSprite(Sprite lids)
        {
            if (lids == null) return;
            if (image == null) image = GetComponent<Image>();
            if (loop == null) { SetSprite(lids); return; }
            image.sprite = lids;
        }

        private void OnDisable()
        {
            if (loop != null) StopCoroutine(loop);
            loop = null;
            if (image != null) image.enabled = false;
        }

        private IEnumerator Loop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
                yield return Blink();
                if (Random.value < doubleBlinkChance)
                {
                    yield return new WaitForSeconds(closedTime);
                    yield return Blink();
                }
            }
        }

        private IEnumerator Blink()
        {
            if (paused) yield break;
            image.enabled = true;
            yield return new WaitForSeconds(closedTime);
            image.enabled = false;
        }
    }
}
