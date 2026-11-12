using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Kartı parmakla kaydırma: sürüklerken kart döner ve cevap görünür,
    /// yeterince kaydırılırsa kart uçar ve karar verilir, az kaydırılırsa yerine döner.
    /// Hissi ayarlamak için Inspector'daki değerlerle oyna.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SwipeController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private CardView view;

        [Header("Karar eşikleri")]
        [Tooltip("Bu kadar kaydırınca bırakıldığında karar verilir (canvas pikseli).")]
        [SerializeField] private float commitDistance = 280f;
        [Tooltip("Hızlı fiske: bu hızın üstünde kısa kaydırma da karar sayılır (piksel/sn).")]
        [SerializeField] private float flickSpeed = 1800f;
        [Tooltip("Cevabın görünmeye başladığı mesafe.")]
        [SerializeField] private float previewDistance = 40f;

        [Header("His")]
        [Tooltip("Kart en fazla kaç derece döner.")]
        [SerializeField] private float maxRotation = 12f;
        [Tooltip("Kart dikeyde parmağı ne kadar takip eder (0 = hiç, 1 = tam).")]
        [Range(0f, 1f)] [SerializeField] private float verticalFollow = 0.25f;
        [SerializeField] private float flyOutDuration = 0.25f;
        [SerializeField] private float returnDuration = 0.18f;
        [SerializeField] private float enterDuration = 0.22f;

        [Header("Cevap yazıları (oyun yöneticisi her kartta değiştirir)")]
        [SerializeField] private string yesText = "Evet";
        [SerializeField] private string noText = "Hayır";

        /// <summary>Sürüklerken yön değişti: 1 = evet, -1 = hayır, 0 = ortada.</summary>
        public event Action<int> PreviewChanged;

        /// <summary>Karar verildi: true = evet (sağ), false = hayır (sol). Kart uçtuktan sonra çağrılır.</summary>
        public event Action<bool> Decided;

        public bool InputEnabled { get; set; } = true;

        private RectTransform rt;
        private Canvas canvas;
        private Vector2 homePos;
        private Vector2 dragOffset;
        private int previewDir;
        private bool dragging;
        private bool busy;
        private float lastDragTime;
        private float velocityX;

        private void Awake()
        {
            rt = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            homePos = rt.anchoredPosition; // prefabda/sahnede elle verdiğin yer korunur
            if (view == null) view = GetComponent<CardView>();
        }

        /// <summary>Oyun yöneticisi her yeni kartta çağırır.</summary>
        public void SetAnswers(string yes, string no)
        {
            yesText = yes;
            noText = no;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!InputEnabled || busy) return;
            dragging = true;
            dragOffset = Vector2.zero;
            velocityX = 0f;
            lastDragTime = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging) return;

            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 delta = e.delta / scale;
            dragOffset += delta;

            float dt = Mathf.Max(Time.unscaledTime - lastDragTime, 0.0001f);
            velocityX = Mathf.Lerp(velocityX, delta.x / dt, 0.5f);
            lastDragTime = Time.unscaledTime;

            ApplyOffset(dragOffset);
            UpdatePreview(dragOffset.x);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;

            float x = dragOffset.x;
            bool farEnough = Mathf.Abs(x) >= commitDistance;
            bool flicked = Mathf.Abs(velocityX) >= flickSpeed && Mathf.Abs(x) >= previewDistance
                           && Mathf.Sign(velocityX) == Mathf.Sign(x);

            if (farEnough || flicked)
                StartCoroutine(FlyOut(x > 0f));
            else
                StartCoroutine(ReturnHome());
        }

        private void ApplyOffset(Vector2 offset)
        {
            rt.anchoredPosition = homePos + new Vector2(offset.x, offset.y * verticalFollow);
            float t = Mathf.Clamp(offset.x / commitDistance, -1.5f, 1.5f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -t * maxRotation);
        }

        private void UpdatePreview(float x)
        {
            int dir = x > previewDistance ? 1 : x < -previewDistance ? -1 : 0;
            if (dir == previewDir) return;
            previewDir = dir;

            if (view != null)
            {
                if (dir == 0) view.HideAnswer();
                else view.ShowAnswer(dir > 0 ? yesText : noText);
            }
            PreviewChanged?.Invoke(dir);
        }

        private IEnumerator ReturnHome()
        {
            busy = true;
            Vector2 start = dragOffset;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / returnDuration)
            {
                ApplyOffset(Vector2.Lerp(start, Vector2.zero, EaseOut(t)));
                yield return null;
            }
            ApplyOffset(Vector2.zero);
            dragOffset = Vector2.zero;
            UpdatePreview(0f);
            busy = false;
        }

        private IEnumerator FlyOut(bool yes)
        {
            busy = true;
            Vector2 start = dragOffset;
            float width = canvas != null ? ((RectTransform)canvas.transform).rect.width : 1080f;
            Vector2 end = new Vector2((yes ? 1f : -1f) * (width + rt.rect.width), start.y + 150f);

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / flyOutDuration)
            {
                ApplyOffset(Vector2.Lerp(start, end, EaseIn(t)));
                yield return null;
            }

            dragOffset = Vector2.zero;
            UpdatePreview(0f);
            Decided?.Invoke(yes); // yönetici burada yeni kartın içeriğini koyar

            yield return Enter();
            busy = false;
        }

        /// <summary>Yeni kart ortada hafif büyüyerek belirir.</summary>
        private IEnumerator Enter()
        {
            ApplyOffset(Vector2.zero);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / enterDuration)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, EaseOut(t));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            // yarıda kesilirse kart yamuk kalmasın
            dragging = false;
            busy = false;
            dragOffset = Vector2.zero;
            if (rt != null)
            {
                rt.anchoredPosition = homePos;
                rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one;
            }
        }

        private static float EaseOut(float t) => 1f - (1f - Mathf.Clamp01(t)) * (1f - Mathf.Clamp01(t));
        private static float EaseIn(float t) => Mathf.Clamp01(t) * Mathf.Clamp01(t);
    }
}
