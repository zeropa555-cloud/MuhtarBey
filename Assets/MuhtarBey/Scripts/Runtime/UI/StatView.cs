// ============================================================================
// Muhtar Bey: Mahalle Kararları · StatView.cs
// Mekanik: Gösterge görünümü: çay bardağı dolup boşalır; kart sürüklenirken etkilenecek göstergede
//          nokta yanar; boşalmak üzereyken titrer.
// Neden:   Sayı yerine mahalleye özgü bir görselle durumu okutmak ve kararın etkisini önceden ipucu
//          olarak göstermek için.
// ============================================================================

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

        [Header("Reigns gibi: ikonun kendisi dolar")]
        [Tooltip("Açık: ikon aşağıdan yukarı renkli dolar, boş kısmı soluk kalır. Kapalı: eski çubuk")]
        [SerializeField] private bool ikonDolsun = false;
        [Tooltip("İkon dolarken alttaki çubuk gizlensin mi")]
        [SerializeField] private bool hideBarInIconMode = true;
        [Tooltip("İkonun boş kısmının rengi")]
        [SerializeField] private Color emptyIconColor = new Color(0.133f, 0.212f, 0.400f, 0.22f);
        [Tooltip("Bu değerin altında ikon hafifçe kırmızıya döner ve nabız atar")]
        [SerializeField] private int dangerBelow = 20;

        private Image iconFull; // dolan (renkli) kopya ya da çay

        [Header("Çay bardağı (Resources/UI/cay_bardak, cay_ic, cay_cam)")]
        [Tooltip("Açık: gösterge ikon yerine çay bardağı olur, değer çayın seviyesi")]
        [SerializeField] private bool cayBardagi = false;
        [Tooltip("Bardağın ikona göre büyüklüğü")]
        [SerializeField] private float glassScale = 1.45f;
        [Tooltip("Bardağın içinin resimdeki alt ve üst sınırı (0-1)")]
        [SerializeField] private Vector2 teaRange = new Vector2(0.194f, 0.932f);
        [Tooltip("Göstergenin küçük ikonu bardağın neresinde dursun (bardağa oranla) ve boyu")]
        [SerializeField] private Vector2 badgePos = new Vector2(0.82f, 0.22f);
        [SerializeField] private float badgeScale = 0.42f;
        private RectTransform glassRoot;

        [Header("Tespih çubuğu (Resources/UI/boncuk_dolu, boncuk_bos)")]
        [Tooltip("Açık: çubuk yerine boncuk dizisi; her boncuk bir parça, kısmen dolabilir")]
        [SerializeField] private bool tespih = true;
        [SerializeField] private int beadCount = 5;
        [SerializeField] private float beadSize = 22f;
        [SerializeField] private float beadSpacing = 3f;
        private Image[] beadFills;
        private bool teaMode;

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
            if (iconFull != null) iconFull.fillAmount = teaMode ? TeaFill(amount) : amount;
            if (beadFills != null)
                for (int i = 0; i < beadFills.Length; i++)
                    beadFills[i].fillAmount = Mathf.Clamp01(amount * beadFills.Length - i);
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
            SetupIconFill();
        }

        private static Sprite LoadUi(string name)
        {
            var t = Resources.Load<Texture2D>("UI/" + name);
            return t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>İkonun yerine çay bardağı: arkada cam, ortada alttan dolan çay, üstte bardak çizgisi; ikon küçük rozet olur.</summary>
        private bool SetupTeaGlass()
        {
            if (!cayBardagi || icon == null) return false;
            var glassSp = LoadUi("cay_bardak"); var teaSp = LoadUi("cay_ic"); var camSp = LoadUi("cay_cam");
            if (glassSp == null || teaSp == null) return false;
            var ir = icon.rectTransform;
            var go = new GameObject("CayBardagi", typeof(RectTransform));
            go.layer = icon.gameObject.layer;
            glassRoot = (RectTransform)go.transform;
            glassRoot.SetParent(ir.parent, false);
            glassRoot.SetSiblingIndex(ir.GetSiblingIndex());
            glassRoot.anchorMin = ir.anchorMin; glassRoot.anchorMax = ir.anchorMax; glassRoot.pivot = ir.pivot;
            glassRoot.anchoredPosition = ir.anchoredPosition;
            float h = Mathf.Max(ir.rect.height, 40f) * glassScale;
            glassRoot.sizeDelta = new Vector2(h * glassSp.rect.width / glassSp.rect.height, h);
            var gle = go.AddComponent<LayoutElement>(); // düzen grubu içindeyse yer kaplasın
            gle.preferredWidth = glassRoot.sizeDelta.x; gle.minWidth = glassRoot.sizeDelta.x;
            gle.preferredHeight = h; gle.minHeight = h;

            Image Layer(string n, Sprite sp)
            {
                var l = new GameObject(n, typeof(RectTransform)); l.layer = go.layer;
                var r = (RectTransform)l.transform; r.SetParent(glassRoot, false);
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                var img = l.AddComponent<Image>(); img.sprite = sp; img.raycastTarget = false;
                return img;
            }
            if (camSp != null) Layer("Cam", camSp);
            iconFull = Layer("Cay", teaSp);
            iconFull.type = Image.Type.Filled; iconFull.fillMethod = Image.FillMethod.Vertical;
            iconFull.fillOrigin = (int)Image.OriginVertical.Bottom;
            Layer("Bardak", glassSp);

            // Göstergenin ikonu bardağın yanında küçük rozet
            ir.SetParent(glassRoot, false);
            ir.anchorMin = ir.anchorMax = badgePos; ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            ir.sizeDelta = new Vector2(h * badgeScale, h * badgeScale);
            ir.SetAsLastSibling();
            iconBaseScale = glassRoot.localScale;
            teaMode = true;
            if (hideBarInIconMode && fill != null)
            {
                var bar = fill.transform.parent != null && fill.transform.parent != transform ? fill.transform.parent.gameObject : fill.gameObject;
                bar.SetActive(false);
            }
            iconFull.fillAmount = TeaFill(amount);
            return true;
        }

        private float TeaFill(float a) => a <= 0.001f ? 0f : Mathf.Lerp(teaRange.x, teaRange.y, a);

        /// <summary>Çubuğun yerine tespih: boş boncuklar üstüne soldan sağa dolan hardal boncuklar.</summary>
        private void SetupBeads()
        {
            if (!tespih || fill == null || beadCount < 1) return;
            var full = LoadUi("boncuk_dolu"); var empty = LoadUi("boncuk_bos");
            if (full == null || empty == null) return;
            var barGo = fill.transform.parent != null && fill.transform.parent != transform ? fill.transform.parent.gameObject : fill.gameObject;
            var br = (RectTransform)barGo.transform;
            var go = new GameObject("Tespih", typeof(RectTransform));
            go.layer = barGo.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(br.parent, false);
            r.SetSiblingIndex(br.GetSiblingIndex());
            r.anchorMin = r.anchorMax = new Vector2((br.anchorMin.x + br.anchorMax.x) / 2f, (br.anchorMin.y + br.anchorMax.y) / 2f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = br.anchoredPosition + new Vector2((0.5f - br.pivot.x) * br.rect.width, (0.5f - br.pivot.y) * br.rect.height);
            float w = beadCount * beadSize + (beadCount - 1) * beadSpacing;
            r.sizeDelta = new Vector2(w, beadSize);
            var le = go.AddComponent<LayoutElement>(); le.preferredWidth = le.minWidth = w; le.preferredHeight = le.minHeight = beadSize;
            beadFills = new Image[beadCount];
            for (int i = 0; i < beadCount; i++)
            {
                var b = new GameObject("Boncuk" + i, typeof(RectTransform)); b.layer = go.layer;
                var bt = (RectTransform)b.transform; bt.SetParent(r, false);
                bt.anchorMin = bt.anchorMax = new Vector2(0f, 0.5f); bt.pivot = new Vector2(0f, 0.5f);
                bt.anchoredPosition = new Vector2(i * (beadSize + beadSpacing), 0f); bt.sizeDelta = new Vector2(beadSize, beadSize);
                var bi = b.AddComponent<Image>(); bi.sprite = empty; bi.raycastTarget = false;
                var f = new GameObject("Dolu", typeof(RectTransform)); f.layer = go.layer;
                var ft = (RectTransform)f.transform; ft.SetParent(bt, false);
                ft.anchorMin = Vector2.zero; ft.anchorMax = Vector2.one; ft.offsetMin = ft.offsetMax = Vector2.zero;
                var fi = f.AddComponent<Image>(); fi.sprite = full; fi.raycastTarget = false;
                fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal; fi.fillOrigin = (int)Image.OriginHorizontal.Left;
                beadFills[i] = fi;
            }
            barGo.SetActive(false);
            SetAmount(amount);
        }

        private void TintBeads(Color c) { if (beadFills != null) foreach (var b in beadFills) b.color = c; }

        private void SetupIconFill()
        {
            SetupBeads();
            if (SetupTeaGlass()) return;
            if (!ikonDolsun || icon == null || icon.sprite == null) return;
            var go = new GameObject("IkonDolu", typeof(RectTransform));
            go.layer = icon.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(icon.transform, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            iconFull = go.AddComponent<Image>();
            iconFull.sprite = icon.sprite; iconFull.preserveAspect = icon.preserveAspect; iconFull.raycastTarget = false;
            iconFull.type = Image.Type.Filled;
            iconFull.fillMethod = Image.FillMethod.Vertical;
            iconFull.fillOrigin = (int)Image.OriginVertical.Bottom;
            iconFull.color = icon.color;
            iconFull.fillAmount = amount;
            icon.color = emptyIconColor; // altta soluk kalıp
            if (hideBarInIconMode && fill != null)
            {
                var bar = fill.transform.parent != null && fill.transform.parent != transform ? fill.transform.parent.gameObject : fill.gameObject;
                bar.SetActive(false);
            }
        }

        private void Update()
        {
            if (beadFills != null && anim == null)
            {
                bool d = current >= 0 && current < dangerBelow;
                float kk = d ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)) * 0.7f : 0f;
                TintBeads(Color.Lerp(Color.white, downColor, kk));
            }
            if (iconFull == null || anim != null) return;
            bool danger = current >= 0 && current < dangerBelow;
            if (teaMode)
            {
                // Bardak boşalmak üzere: hafifçe titrer
                float z = danger ? Mathf.Sin(Time.unscaledTime * 22f) * 4f : 0f;
                glassRoot.localRotation = Quaternion.Euler(0f, 0f, z);
                return;
            }
            float k = danger ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)) * 0.55f : 0f;
            iconFull.color = Color.Lerp(Color.white, downColor, k);
        }

        /// <summary>0-100 arası değeri çubuğa yansıtır. animate=false: anında (yeni oyun başında).</summary>
        public void SetValue(int value, bool animate = true)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (showPercent && label != null) label.text = L.T($"%{value}");
            if (fill == null) return;

            if (!animate || current < 0 || !isActiveAndEnabled)
            {
                if (anim != null) StopCoroutine(anim);
                anim = null;
                current = value;
                SetAmount(value / 100f);
                fill.color = baseFillColor;
                if (iconFull != null) iconFull.color = Color.white;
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
            label.text = L.T(on ? $"%{Mathf.Max(current, 0)}" : baseLabel);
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
                if (iconFull != null) iconFull.color = Color.Lerp(flash, Color.white, k * k);
                TintBeads(Color.Lerp(flash, Color.white, k * k));

                var target2 = teaMode ? glassRoot : (icon != null ? icon.rectTransform : null);
                if (target2 != null)
                {
                    float p = Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI);
                    target2.localScale = iconBaseScale * (1f + punch * p);
                }
                yield return null;
            }

            SetAmount(target);
            fill.color = baseFillColor;
            if (iconFull != null) iconFull.color = Color.white;
            TintBeads(Color.white);
            if (teaMode) glassRoot.localScale = iconBaseScale;
            else if (icon != null) icon.rectTransform.localScale = iconBaseScale;
            anim = null;
        }
    }
}
