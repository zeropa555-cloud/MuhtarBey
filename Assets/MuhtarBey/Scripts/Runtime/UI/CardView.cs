// ============================================================================
// Muhtar Bey: Mahalle Kararları · CardView.cs
// Mekanik: Kartın görünümü: portre, isim, istek metni, cevap bandı ve karakter tepkileri (mutluyken
//          zıplama, kızgınken titreme, konuşurken ağız).
// Neden:   Karakterin oyuncunun kararına anında tepki vermesi için; kartı okunur ve canlı tutar.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>Ekrandaki kartın görünümü: portre, isim, istek metni ve kaydırırken çıkan cevap.</summary>
    public class CardView : MonoBehaviour
    {
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private GameObject answerBanner;
        [SerializeField] private TMP_Text answerText;

        [Header("Göz kırpma")]
        [Tooltip("Boş bırakılırsa portrenin içine otomatik oluşturulur (portreyle aynı boyutta).")]
        [SerializeField] private Image blinkLayer;

        [Header("Karakter tepkisi")]
        [Tooltip("Mutluyken portrenin hafif zıplama miktarı (ölçek).")]
        [SerializeField] private float happyBounce = 0.025f;
        [Tooltip("Kızgınken portrenin titreme miktarı (derece).")]
        [SerializeField] private float angryShake = 1.5f;
        [Tooltip("Gülerken ağzın saniyede kaç kez açılıp kapandığı.")]
        [SerializeField] private float laughRate = 2.5f;
        [Tooltip("Kızgınken söylenme hızı: ağzın saniyede kaç kez açılıp kapandığı.")]
        [SerializeField] private float grumbleRate = 3f;

        [Header("Kart arkası (gelirken dönerek açılır)")]
        [SerializeField] private Sprite backSprite;

        private Image backFace;
        public bool HasBack => backSprite != null;
        public Sprite BackSprite => backSprite;

        /// <summary>Kartın arkasını gösterir/gizler (yazı da arkadayken saklanır).</summary>
        public void SetBack(bool on)
        {
            if (backSprite == null) return;
            if (backFace == null)
            {
                var go = new GameObject("KartArkasi", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                backFace = go.GetComponent<Image>();
                backFace.sprite = backSprite; backFace.raycastTarget = false;
            }
            backFace.transform.SetAsLastSibling();
            backFace.gameObject.SetActive(on);
            if (bodyText != null) bodyText.enabled = !on;
        }

        private Sprite defaultSprite;
        private int mood;
        private Coroutine moodRoutine;
        private Image mouthLayer;
        private BlinkAnimator glancer;
        private Color defaultColor = Color.white;
        private BlinkAnimator blinker;
        private Image cardBg;
        private Color cardBgDefault;

        public RectTransform Rect => (RectTransform)transform;

        private void Awake()
        {
            if (portrait != null)
            {
                defaultSprite = portrait.sprite;
                defaultColor = portrait.color;
            }
            cardBg = GetComponent<Image>();
            if (cardBg != null) cardBgDefault = cardBg.color;
            SetupBlinkLayer();
            HideAnswer();
        }

        /// <summary>Kartın zemin rengini karaktere göre değiştirir. Alfa 0 ise varsayılan renk.</summary>
        public void SetCardColor(Color c)
        {
            if (cardBg != null) cardBg.color = c.a > 0f ? c : cardBgDefault;
        }

        public void Show(string characterName, string body, Sprite portraitSprite, Sprite blinkSprite = null, Sprite glanceSprite = null)
        {
            if (nameText != null) nameText.text = L.T(characterName);
            if (bodyText != null)
            {
                bodyText.text = L.T(body);
                bodyText.fontStyle = FontStyles.Normal;
            }
            if (portrait != null)
            {
                // Çizimi olan karakter gerçek renkleriyle görünür. Çizimi olmayan:
                // büyük portre düzeninde gizlenir (kart zemini kalır), eski küçük düzende gri yuvarlak.
                bool hasArt = portraitSprite != null;
                bool bigLayout = portrait.rectTransform.anchorMin == Vector2.zero && portrait.rectTransform.anchorMax == Vector2.one;
                portrait.sprite = hasArt ? portraitSprite : defaultSprite;
                portrait.color = hasArt ? Color.white : defaultColor;
                portrait.enabled = hasArt || !bigLayout;
            }
            SetCardColor(Color.clear);
            if (blinker != null) blinker.SetSprite(portraitSprite != null ? blinkSprite : null);
            if (glancer != null) glancer.SetSprite(portraitSprite != null ? glanceSprite : null);
            ResetMood();
            HideAnswer();
        }

        /// <summary>Kart sürüklenirken ifadeyi değiştirir: 1 mutlu, -1 kızgın, 0 normal.</summary>
        public void SetMood(int newMood, Sprite moodSprite, Sprite laughMouth = null, Sprite moodBlink = null)
        {
            if (newMood == mood || portrait == null || !portrait.enabled) return;
            mood = newMood;
            if (moodSprite != null) portrait.sprite = moodSprite;
            // Göz kırpma: her ifade kendi kapaklarıyla; o ifadenin kapağı yoksa (örn. Ayşe mutluyken gözü zaten kapalı) durur
            if (glancer != null) glancer.Paused = mood != 0; // yana bakış sadece boştayken
            if (blinker != null)
            {
                if (moodBlink == null) blinker.Paused = true;
                else
                {
                    blinker.SwapSprite(moodBlink);
                    blinker.Paused = false;
                }
            }
            if (moodRoutine != null) StopCoroutine(moodRoutine);
            ResetPortraitTransform();
            if (mouthLayer != null)
            {
                mouthLayer.sprite = laughMouth;
                mouthLayer.enabled = false;
            }
            if (mood != 0 && isActiveAndEnabled) moodRoutine = StartCoroutine(MoodMotion(mood));
        }

        private void ResetMood()
        {
            mood = 0;
            if (blinker != null) blinker.Paused = false;
            if (glancer != null) glancer.Paused = false;
            if (moodRoutine != null) StopCoroutine(moodRoutine);
            moodRoutine = null;
            if (mouthLayer != null) mouthLayer.enabled = false;
            ResetPortraitTransform();
        }

        private void ResetPortraitTransform()
        {
            if (portrait == null) return;
            portrait.rectTransform.localScale = Vector3.one;
            portrait.rectTransform.localRotation = Quaternion.identity;
        }

        private System.Collections.IEnumerator MoodMotion(int m)
        {
            var rt = portrait.rectTransform;
            float t = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                if (m > 0)
                {
                    // gülme: hafif zıplama
                    // ağız açılıp kapanır, zıplama ağızla aynı ritimde
                    float wave = Mathf.Abs(Mathf.Sin(t * laughRate * Mathf.PI));
                    float s = 1f + happyBounce * wave;
                    rt.localScale = new Vector3(s, s, 1f);
                    if (mouthLayer != null && mouthLayer.sprite != null) mouthLayer.enabled = wave < 0.35f;
                }
                else
                {
                    // kızgınlık: kısa titreme, sonra söylenme (ağız düzensiz açılıp kapanır)
                    float fade = Mathf.Clamp01(1f - t / 0.6f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, angryShake * fade * Mathf.Sin(t * 45f));
                    float talk = Mathf.Sin(t * grumbleRate * Mathf.PI) + 0.5f * Mathf.Sin(t * grumbleRate * 2.3f);
                    if (mouthLayer != null && mouthLayer.sprite != null) mouthLayer.enabled = talk < -0.2f;
                }
                yield return null;
            }
        }

        /// <summary>Sonuç kartı: aynı kart, italik metin; kararın ardından ne olduğunu anlatır.</summary>
        public void ShowResult(string title, string body, Sprite portraitSprite, Sprite blinkSprite = null)
        {
            Show(title, body, portraitSprite, blinkSprite);
            if (bodyText != null) bodyText.fontStyle = FontStyles.Italic;
        }

        public void ShowAnswer(string text)
        {
            if (answerBanner == null) return;
            answerBanner.SetActive(true);
            if (answerText != null) answerText.text = L.T(text);
        }

        public void HideAnswer()
        {
            if (answerBanner != null) answerBanner.SetActive(false);
        }

        private void SetupBlinkLayer()
        {
            // Yana bakış katmanı göz kapağının altında olsun (kırpınca kapak üstte kalır)
            if (glancer == null && portrait != null && portrait.transform.Find("GlanceLayer") == null)
            {
                var ggo = new GameObject("GlanceLayer", typeof(RectTransform), typeof(Image));
                var grt = (RectTransform)ggo.transform;
                grt.SetParent(portrait.transform, false);
                grt.anchorMin = Vector2.zero;
                grt.anchorMax = Vector2.one;
                grt.offsetMin = Vector2.zero;
                grt.offsetMax = Vector2.zero;
                var gimg = ggo.GetComponent<Image>();
                gimg.preserveAspect = portrait.preserveAspect;
                gimg.raycastTarget = false;
                glancer = ggo.AddComponent<BlinkAnimator>();
                glancer.Configure(new Vector2(4f, 9f), 0.9f, 0f);
            }
            if (blinkLayer == null && portrait != null)
            {
                var go = new GameObject("BlinkLayer", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(portrait.transform, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                blinkLayer = go.GetComponent<Image>();
                blinkLayer.preserveAspect = portrait.preserveAspect;
                blinkLayer.raycastTarget = false;
            }
            if (blinkLayer == null) return;
            if (mouthLayer == null && portrait != null)
            {
                var mgo = new GameObject("MouthLayer", typeof(RectTransform), typeof(Image));
                var mrt = (RectTransform)mgo.transform;
                mrt.SetParent(portrait.transform, false);
                mrt.anchorMin = Vector2.zero;
                mrt.anchorMax = Vector2.one;
                mrt.offsetMin = Vector2.zero;
                mrt.offsetMax = Vector2.zero;
                mouthLayer = mgo.GetComponent<Image>();
                mouthLayer.preserveAspect = portrait.preserveAspect;
                mouthLayer.raycastTarget = false;
                mouthLayer.enabled = false;
            }
            blinker = blinkLayer.GetComponent<BlinkAnimator>();
            if (blinker == null) blinker = blinkLayer.gameObject.AddComponent<BlinkAnimator>();
        }
    }
}
