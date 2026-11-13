using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>Üst bardaki tek bir gösterge (ikon, ad, doluluk çubuğu, değişim noktası).</summary>
    public class StatView : MonoBehaviour
    {
        [SerializeField] private Stat stat;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image fill;
        [SerializeField] private GameObject changeDot;

        [Header("Animasyon (karar verilince)")]
        [Tooltip("Çubuğun yeni değere kayma süresi.")]
        [SerializeField] private float fillDuration = 0.35f;
        [Tooltip("Renk parlamasının sönme süresi.")]
        [SerializeField] private float flashDuration = 0.5f;
        [SerializeField] private Color upColor = new Color32(63, 163, 77, 255);
        [SerializeField] private Color downColor = new Color32(214, 69, 69, 255);
        [Tooltip("İkonun kısa büyüme miktarı (0.18 = %18).")]
        [SerializeField] private float punch = 0.18f;

        public Stat Stat => stat;

        private int current = -1;
        private Color baseFillColor = Color.white;
        private Vector3 iconBaseScale = Vector3.one;
        private Coroutine anim;
        private Image dotImage;
        private Color dotBaseColor = Color.white;
        private string baseLabel;
        private bool showPercent;
        private float amount;
        private bool widthFill; // şerit görseli (yuvarlak uçlu) genişlikle dolar, Filled yerine

        private void SetAmount(float a)
        {
            amount = Mathf.Clamp01(a);
            if (fill == null) return;
            if (!widthFill) { fill.fillAmount = amount; return; }
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(amount, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            fill.enabled = amount > 0.005f;
        }

        private void Awake()
        {
            if (fill != null) baseFillColor = fill.color; // prefabda verdiğin renk korunur
            widthFill = fill != null && fill.type != Image.Type.Filled;
            if (icon != null) iconBaseScale = icon.rectTransform.localScale;
            if (changeDot != null) { dotImage = changeDot.GetComponent<Image>(); if (dotImage != null) dotBaseColor = dotImage.color; }
            if (label != null) baseLabel = label.text;
            ShowChangeHint(false);
        }

        /// <summary>0-100 arası değeri çubuğa yansıtır. animate=false: anında (yeni oyun başında).</summary>
        public void SetValue(int value, bool animate = true)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (showPercent && label != null) label.text = $"%{value}";
            if (fill == null) return;

            if (!animate || current < 0 || !isActiveAndEnabled)
            {
                if (anim != null) StopCoroutine(anim);
                anim = null;
                current = value;
                SetAmount(value / 100f);
                fill.color = baseFillColor;
                if (icon != null) icon.rectTransform.localScale = iconBaseScale;
                return;
            }

            int delta = value - current;
            current = value;
            if (delta == 0) return;

            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Animate(value / 100f, delta > 0));
        }

        /// <summary>Kart sürüklenirken bu göstergenin değişeceğini işaretler (yönünü değil).</summary>
        public void ShowChangeHint(bool show) => ShowChangeHint(show, 0);

        /// <summary>sign: 0 = sadece değişecek (normal), +1 artacak (yeşil), -1 azalacak (kırmızı). Dedikodu eşyası için.</summary>
        public void ShowChangeHint(bool show, int sign)
        {
            if (changeDot != null) changeDot.SetActive(show);
            if (dotImage != null) dotImage.color = sign > 0 ? upColor : sign < 0 ? downColor : dotBaseColor;
            if (changeDot != null) changeDot.transform.localScale = Vector3.one * (sign != 0 ? 1.5f : 1f);
        }

        /// <summary>Anket eşyası: gösterge adı yerine yüzde yazar.</summary>
        public void ShowPercent(bool on)
        {
            showPercent = on;
            if (label == null) return;
            if (baseLabel == null) baseLabel = label.text;
            label.text = on ? $"%{Mathf.Max(current, 0)}" : baseLabel;
        }

        private IEnumerator Animate(float target, bool up)
        {
            float start = amount;
            Color flash = up ? upColor : downColor;
            float total = Mathf.Max(fillDuration, flashDuration);

            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                float f = Mathf.Clamp01(t / fillDuration);
                SetAmount(Mathf.Lerp(start, target, 1f - (1f - f) * (1f - f)));

                float k = Mathf.Clamp01(t / flashDuration);
                fill.color = Color.Lerp(flash, baseFillColor, k * k);

                if (icon != null)
                {
                    float p = Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI);
                    icon.rectTransform.localScale = iconBaseScale * (1f + punch * p);
                }
                yield return null;
            }

            SetAmount(target);
            fill.color = baseFillColor;
            if (icon != null) icon.rectTransform.localScale = iconBaseScale;
            anim = null;
        }
    }
}
