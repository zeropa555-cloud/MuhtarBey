// ============================================================================
// Muhtar Bey: Mahalle Kararları · NewsToast.cs
// Mekanik: 'Mahalle Grubu' mesaj balonu: karardan sonra üstten iner, birkaç saniye kalır; mesajlar
//          kuyruğa girer.
// Neden:   Kararın sonucunu oyunu durdurmadan, WhatsApp grubu gibi tanıdık bir dille anlatmak için.
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// "Mahalle Grubu" mesaj balonu: karardan sonra üstten iner, birkaç saniye kalır, kendiliğinden çıkar.
    /// Oyunu durdurmaz; dokunulursa hemen kapanır. Sırayla gelen mesajlar kuyruğa girer.
    /// Konumunu ve boyunu sahnede elle ayarlayabilirsin: açılış konumu, editördeki konumudur.
    /// </summary>
    public class NewsToast : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private GameObject reminderRoot;
        [SerializeField] private TMP_Text reminderText;
        [SerializeField] private Image avatar;
        [SerializeField] private GameObject avatarRoot;
        [SerializeField] private Image timerFill;
        [SerializeField] private Button tapToClose;
        [Tooltip("Etki etiketleri (Halk +10 gibi). Sırayla kullanılır, fazlası gizlenir.")]
        [SerializeField] private GameObject effectsRow;
        [SerializeField] private Image[] effectChips;
        [SerializeField] private TMP_Text[] effectTexts;
        [Tooltip("Varsa etiket zemini bu görselle değişir (renk beyaz kalır).")]
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Color upChip = new Color(0.902f, 0.953f, 0.925f);
        [SerializeField] private Color upText = new Color(0.122f, 0.478f, 0.361f);
        [SerializeField] private Color downChip = new Color(0.973f, 0.890f, 0.871f);
        [SerializeField] private Color downText = new Color(0.557f, 0.173f, 0.165f);
        [SerializeField, HideInInspector] private int buildVersion = 1;
        public int BuildVersion => buildVersion;

        [Header("Zamanlama")]
        [Tooltip("Mesajın ekranda kalma süresi (saniye), uzun yazılara biraz eklenir.")]
        [SerializeField] private float baseSeconds = 3f;
        [SerializeField] private float secondsPerChar = 0.025f;
        [SerializeField] private float maxSeconds = 6f;
        [SerializeField] private float slideSeconds = 0.25f;
        [Tooltip("Karardan sonra mesaj inmeden önce bekleme: önce gösterge çubuklarının değiştiği görülsün.")]
        [SerializeField] private float showDelay = 0.35f;
        [Tooltip("Oyuncu kart sürüklerken balonun saydamlığı (göstergeler görünsün diye).")]
        [Range(0f, 1f)] [SerializeField] private float dimAlpha = 0.18f;
        private bool dimmed;

        private readonly Queue<(string name, string body, Sprite face, string reminder, List<string> fx)> queue =
            new Queue<(string, string, Sprite, string, List<string>)>();
        private Vector2 shownPos;
        private bool busy;
        private bool closeNow;

        private void Awake()
        {
            // Fontta "…" yok: Unity her seferinde uyarı basıyordu, kesmeye geç
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                if (t.overflowMode == TextOverflowModes.Ellipsis) t.overflowMode = TextOverflowModes.Truncate;
            if (panel != null) shownPos = panel.anchoredPosition;
            if (tapToClose != null) tapToClose.onClick.AddListener(() => closeNow = true);
            SetVisible(false);
        }

        public void Show(string speaker, string body, Sprite face, string reminder = null, List<string> effects = null)
        {
            queue.Enqueue((speaker, body, face, reminder, effects));
            if (!busy && isActiveAndEnabled) StartCoroutine(Run());
        }

        /// <summary>Kart sürüklenirken balon saydamlaşır (göstergeler görünür), bırakınca geri gelir. Mesaj kaybolmaz.</summary>
        public void SetDimmed(bool on) => dimmed = on;

        /// <summary>Mesajı hemen kapatır.</summary>
        public void Dismiss()
        {
            queue.Clear();
            closeNow = true;
        }

        public void Clear()
        {
            queue.Clear();
            StopAllCoroutines();
            busy = false;
            SetVisible(false);
        }

        private IEnumerator Run()
        {
            busy = true;
            while (queue.Count > 0)
            {
                // Göstergelerin kayması görülsün diye kısa bekle
                for (float w = 0f; w < showDelay; w += Time.unscaledDeltaTime) yield return null;
                if (queue.Count == 0) break; // bu arada oyuncu karta dokunduysa iptal
                var m = queue.Dequeue();
                SetVisible(true);
                Fill(m.name, m.body, m.face, m.reminder, m.fx);
                closeNow = false;

                Sfx.Play("mesaj", 0.6f, 0.03f);
                float hiddenY = shownPos.y + panel.rect.height + 80f;
                panel.anchoredPosition = new Vector2(shownPos.x, hiddenY);
                yield return Slide(hiddenY, shownPos.y, 0f, 1f);

                float stay = Mathf.Min(maxSeconds, baseSeconds + (m.body?.Length ?? 0) * secondsPerChar);
                for (float t = 0f; t < stay && !closeNow; t += Time.unscaledDeltaTime)
                {
                    if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, dimmed ? dimAlpha : 1f, Time.unscaledDeltaTime * 6f);
                    if (dimmed) t -= Time.unscaledDeltaTime * 0.5f; // sürüklerken süre yavaş akar
                    SetTimer(1f - t / stay);
                    yield return null;
                }

                yield return Slide(shownPos.y, hiddenY, group != null ? group.alpha : 1f, 0f);
                SetVisible(false);
            }
            busy = false;
        }

        private IEnumerator Slide(float fromY, float toY, float fromA, float toA)
        {
            for (float t = 0f; t < slideSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / slideSeconds;
                k = 1f - (1f - k) * (1f - k); // yumuşak yavaşlama
                panel.anchoredPosition = new Vector2(shownPos.x, Mathf.Lerp(fromY, toY, k));
                if (group != null) group.alpha = Mathf.Lerp(fromA, toA, k);
                yield return null;
            }
            panel.anchoredPosition = new Vector2(shownPos.x, toY);
            if (group != null) group.alpha = toA;
        }

        private void Fill(string speaker, string body, Sprite face, string reminder, List<string> fx)
        {
            int n = fx != null ? fx.Count : 0;
            if (effectsRow != null) effectsRow.SetActive(n > 0);
            for (int i = 0; effectChips != null && i < effectChips.Length; i++)
            {
                bool on = i < n;
                if (effectChips[i] != null) effectChips[i].gameObject.SetActive(on);
                if (!on || effectTexts == null || i >= effectTexts.Length || effectTexts[i] == null) continue;
                bool up = fx[i].Contains("+");
                effectTexts[i].text = L.T(fx[i]);
                effectTexts[i].color = up ? upText : downText;
                if (effectChips[i] != null)
                {
                    Sprite sp = up ? upSprite : downSprite;
                    if (sp != null) { effectChips[i].sprite = sp; effectChips[i].color = Color.white; }
                    else effectChips[i].color = up ? upChip : downChip;
                }
            }
            if (nameText != null) nameText.text = L.T(speaker);
            if (bodyText != null) bodyText.text = L.T(body);
            if (timeText != null) timeText.text = L.T("şimdi");
            if (reminderRoot != null) reminderRoot.SetActive(!string.IsNullOrEmpty(reminder));
            if (reminderText != null) reminderText.text = L.T(reminder ?? "");
            if (avatar != null) avatar.sprite = face;
            if (avatarRoot != null) avatarRoot.SetActive(face != null);
            SetTimer(1f);
            // İçerik boyu değişince yerleşimi hemen tazele
            if (panel != null) LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        // Yuvarlak uçlu şerit görselinde genişlikle azalır; Filled ise fillAmount ile
        private void SetTimer(float a)
        {
            if (timerFill == null) return;
            a = Mathf.Clamp01(a);
            if (timerFill.type == Image.Type.Filled) { timerFill.fillAmount = a; return; }
            var rt = timerFill.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(a, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            timerFill.enabled = a > 0.01f;
        }

        private void SetVisible(bool on)
        {
            if (panel != null) panel.gameObject.SetActive(on);
            if (group != null)
            {
                group.blocksRaycasts = on;
                group.interactable = on;
            }
        }
    }
}
