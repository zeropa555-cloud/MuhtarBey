// ============================================================================
// Muhtar Bey: Mahalle Kararları · UiKit.cs
// Mekanik: Kodla arayüz kurmak için küçük yardımcılar (panel, yazı, buton, çubuk, satır).
// Neden:   Pencereleri kodla kurarken aynı stili tekrar tekrar yazmamak için.
// ============================================================================

using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>Kodla pencere kurmak için küçük yardımcılar (Defter, Eşyalar, Ayarlar, dönem sonu ekranı).</summary>
    public static class UiKit
    {
        public static readonly Color Cream = new Color(0.961f, 0.937f, 0.890f);
        public static readonly Color Navy = new Color(0.133f, 0.212f, 0.400f);
        public static readonly Color Mustard = new Color(0.851f, 0.627f, 0.180f);
        public static readonly Color Ink = new Color(0.20f, 0.18f, 0.16f);
        public static readonly Color Faded = new Color(0.20f, 0.18f, 0.16f, 0.45f);

        /// <summary>Bütün yazı ve buton boyutlarının çarpanı (telefonda okunur olsun diye büyük).</summary>
        public static float S = 1.5f;

        public static void Width(Component c, float w)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = w * S;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            return r;
        }

        public static void Stretch(RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t);
        }

        public static Image Img(Transform parent, string name, Color c)
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.color = c;
            return img;
        }

        public static TextMeshProUGUI Txt(Transform parent, string text, TMP_FontAsset font, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Rect(parent, "Yazi").gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = L.T(text); t.fontSize = size * S; t.color = color; t.fontStyle = style; t.alignment = align;
            t.raycastTarget = false; t.richText = true;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            return t;
        }

        public static Button Btn(Transform parent, string label, TMP_FontAsset font, Color bg, Color fg, Vector2 size, Action onClick, float fontSize = 34f)
        {
            var img = Img(parent, "Buton_" + label, bg);
            size *= S;
            img.rectTransform.sizeDelta = size;
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size.x; le.preferredHeight = size.y; le.minHeight = size.y;
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var t = Txt(img.transform, label, font, fontSize, fg, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
            if (onClick != null) b.onClick.AddListener(() => { Sfx.Play("tik", 0.6f); onClick(); });
            return b;
        }

        /// <summary>Karartılmış zemin + krem kutu + başlık + kaydırılabilir içerik + Kapat. İçerik dikey dizilir.</summary>
        public static RectTransform Modal(Transform canvas, string name, string title, TMP_FontAsset font, out GameObject root, Action onClose)
        {
            var dim = Img(canvas, name, new Color(0f, 0f, 0f, 0.6f));
            Stretch(dim.rectTransform);
            root = dim.gameObject;
            var rootGo = root;

            var box = Img(dim.transform, "Kutu", Cream);
            Stretch(box.rectTransform, 40f, 110f, 40f, 110f);
            var o = box.gameObject.AddComponent<Outline>(); o.effectColor = Navy; o.effectDistance = new Vector2(6f, -6f);

            var head = Txt(box.transform, title, font, 54f, Navy, FontStyles.Bold, TextAlignmentOptions.Center);
            var hr = head.rectTransform;
            hr.anchorMin = new Vector2(0f, 1f); hr.anchorMax = new Vector2(1f, 1f); hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -30f); hr.sizeDelta = new Vector2(0f, 80f * S);

            var scroll = Rect(box.transform, "Liste");
            Stretch(scroll, 40f, 110f + 96f * S, 40f, 50f + 80f * S);
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
            var vp = Img(scroll, "Viewport", new Color(1f, 1f, 1f, 0.004f));
            Stretch(vp.rectTransform);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = Rect(vp.transform, "Icerik");
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 12f * S; v.padding = new RectOffset(4, 4, 6, 20);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp.rectTransform; sr.content = content;

            var close = Btn(box.transform, "Kapat", font, Mustard, Navy, new Vector2(360f, 96f), () => { onClose?.Invoke(); UnityEngine.Object.Destroy(rootGo); });
            var cr = (RectTransform)close.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f); cr.anchoredPosition = new Vector2(0f, 30f + 48f * S);

            root.transform.SetAsLastSibling();
            return content;
        }

        /// <summary>İçerik listesine bir satır yazı.</summary>
        public static TextMeshProUGUI Line(Transform content, string text, TMP_FontAsset font, float size, Color color, FontStyles style = FontStyles.Normal)
        {
            var t = Txt(content, text, font, size, color, style);
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>İlerleme çubuğu (0-1).</summary>
        public static void Bar(Transform content, float fraction)
        {
            var bg = Img(content, "Cubuk", new Color(0.13f, 0.21f, 0.40f, 0.18f));
            var le = bg.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = le.minHeight = 16f * S;
            var fill = Img(bg.transform, "Dolu", Mustard);
            var r = fill.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public static void Space(Transform content, float h)
        {
            var le = Rect(content, "Bosluk").gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = h * S;
        }

        /// <summary>Yatay satır (ayarlar için): etiket + düğmeler.</summary>
        public static RectTransform HRow(Transform content, float height)
        {
            var row = Rect(content, "Satir");
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 14f * S; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            var le = row.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = le.minHeight = height * S;
            return row;
        }

        public static IEnumerator FadeIn(CanvasGroup g, float t)
        {
            for (float x = 0f; x < 1f; x += Time.unscaledDeltaTime / t) { g.alpha = x; yield return null; }
            g.alpha = 1f;
        }
    }
}
