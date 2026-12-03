// ============================================================================
// Muhtar Bey: Mahalle Kararları · SwipeController.cs
// Mekanik: Kartı parmakla kaydırma: sürüklerken kart döner ve cevap görünür; yeterince kaydırılırsa
//          uçar ve karar verilir, az kaydırılırsa yerine döner.
// Neden:   Oyunun temel hissi: tek elle, hızlı ve geri dönülebilir karar. Eşik ve hız değerleri
//          Inspector'dan ayarlanır.
// ============================================================================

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
        [Tooltip("Kartın dönüşünün yarı süresi (arka → yüz).")]
        [SerializeField] private float flipHalf = 0.09f;

        [Header("Deste (kartın arkasında üst üste kart arkaları)")]
        [Range(0, 5)] [SerializeField] private int stackCount = 3;
        [Tooltip("Her alt kart ne kadar yukarıda dursun (piksel). Yukarı: alttaki yazının üstüne binmesin.")]
        [SerializeField] private float stackStep = 9f;
        [Tooltip("Alt kartların hafif yamukluğu (derece).")]
        [SerializeField] private float stackTilt = 1.2f;

        private RectTransform[] stack;
        private Vector3 homeLocal;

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
            yesText = L.T(yes);
            noText = L.T(no);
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

        private void Start() => BuildStack();

        /// <summary>Kartın arkasına üst üste kart arkaları koyar (görsel deste). Kart arkası yoksa bir şey yapmaz.</summary>
        private void BuildStack()
        {
            if (view == null || !view.HasBack || stackCount <= 0 || rt.parent == null || stack != null) return;
            homeLocal = rt.localPosition;
            Vector2 size = rt.rect.size;
            stack = new RectTransform[stackCount];
            for (int i = stackCount - 1; i >= 0; i--) // en alttaki önce, böylece 0 kartın hemen arkasında kalır
            {
                var go = new GameObject("Deste_" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var r = (RectTransform)go.transform;
                r.SetParent(rt.parent, false);
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.pivot = rt.pivot;
                r.sizeDelta = size;
                // Kartlar yukarı ve hafif yana taşar; aşağıdaki kart yazısını kapatmaz
                r.localPosition = homeLocal + new Vector3((i % 2 == 0 ? 1f : -1f) * 5f * (i + 1), stackStep * (i + 1), 0f);
                r.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * stackTilt * (i + 1));
                var img = go.GetComponent<UnityEngine.UI.Image>();
                img.sprite = view.BackSprite; img.raycastTarget = false;
                float shade = 1f - 0.1f * (i + 1);
                img.color = new Color(shade, shade, shade, 1f);
                r.SetSiblingIndex(rt.GetSiblingIndex()); // kartın hemen arkası
                stack[i] = r;
            }
        }

        /// <summary>Kartı dışarıdan baştan girdirir (açılıştan sonra ilk kart dönerek gelsin).</summary>
        public void PlayEnter()
        {
            if (!isActiveAndEnabled) return;
            StartCoroutine(PlayEnterRoutine());
        }

        private IEnumerator PlayEnterRoutine()
        {
            busy = true;
            yield return Enter();
            busy = false;
        }

        /// <summary>Yeni kart ortada hafif büyüyerek belirir.</summary>
        private IEnumerator Enter()
        {
            ApplyOffset(Vector2.zero);
            if (view != null && view.HasBack)
            {
                // Reigns gibi: önce kart arkası gelir, sonra dönüp yüzü açılır
                view.SetBack(true);
                float grow = enterDuration * 0.7f;
                bool fromStack = stack != null && stack.Length > 0 && stack[0] != null;
                Vector3 from = fromStack ? stack[0].localPosition : rt.localPosition;
                Quaternion fromRot = fromStack ? stack[0].localRotation : Quaternion.identity;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / grow)
                {
                    float e = EaseOut(t);
                    if (fromStack)
                    {
                        // destenin en üstündeki kart yukarı kayıp yerine oturur
                        rt.localPosition = Vector3.Lerp(from, homeLocal, e);
                        rt.localRotation = Quaternion.Slerp(fromRot, Quaternion.identity, e);
                        rt.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, e);
                    }
                    else rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);
                    yield return null;
                }
                ApplyOffset(Vector2.zero);
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / flipHalf)
                {
                    rt.localScale = new Vector3(Mathf.Lerp(1f, 0f, EaseIn(t)), 1f, 1f);
                    yield return null;
                }
                view.SetBack(false);
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / flipHalf)
                {
                    rt.localScale = new Vector3(Mathf.Lerp(0f, 1f, EaseOut(t)), 1f, 1f);
                    yield return null;
                }
                rt.localScale = Vector3.one;
                yield break;
            }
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
