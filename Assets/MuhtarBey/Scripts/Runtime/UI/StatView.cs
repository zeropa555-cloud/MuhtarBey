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

        private void Awake()
        {
            if (fill != null) baseFillColor = fill.color; // prefabda verdiğin renk korunur
            if (icon != null) iconBaseScale = icon.rectTransform.localScale;
            ShowChangeHint(false);
        }

        /// <summary>0-100 arası değeri çubuğa yansıtır. animate=false: anında (yeni oyun başında).</summary>
        public void SetValue(int value, bool animate = true)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (fill == null) return;

            if (!animate || current < 0 || !isActiveAndEnabled)
            {
                if (anim != null) StopCoroutine(anim);
                anim = null;
                current = value;
                fill.fillAmount = value / 100f;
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
        public void ShowChangeHint(bool show)
        {
            if (changeDot != null) changeDot.SetActive(show);
        }

        private IEnumerator Animate(float target, bool up)
        {
            float start = fill.fillAmount;
            Color flash = up ? upColor : downColor;
            float total = Mathf.Max(fillDuration, flashDuration);

            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                float f = Mathf.Clamp01(t / fillDuration);
                fill.fillAmount = Mathf.Lerp(start, target, 1f - (1f - f) * (1f - f));

                float k = Mathf.Clamp01(t / flashDuration);
                fill.color = Color.Lerp(flash, baseFillColor, k * k);

                if (icon != null)
                {
                    float p = Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI);
                    icon.rectTransform.localScale = iconBaseScale * (1f + punch * p);
                }
                yield return null;
            }

            fill.fillAmount = target;
            fill.color = baseFillColor;
            if (icon != null) icon.rectTransform.localScale = iconBaseScale;
            anim = null;
        }
    }
}
