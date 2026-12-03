// ============================================================================
// Muhtar Bey: Mahalle Kararları · ItemBar.cs
// Mekanik: Göstergelerin altındaki eşya çubuğu: her yuvada bir eşya ve adedi; dokununca ne işe
//          yaradığı ve kullan butonu.
// Neden:   Eşyaları oyunu durdurmadan, tek dokunuşla kullanılabilir yapmak için.
// ============================================================================

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Göstergelerin altındaki eşya çubuğu: her yuva bir eşya, sağ altta adedi.
    /// Dokununca GameManager eşyayı kullanmayı dener. Yerleşimi sahnede elle ayarlanabilir.
    /// </summary>
    public class ItemBar : MonoBehaviour
    {
        [Serializable]
        public class Slot
        {
            public ItemType type;
            public Button button;
            public Image icon;
            public TMP_Text count;
            public GameObject badge;
        }

        [SerializeField] private Slot[] slots = new Slot[0];
        [Range(0f, 1f)] [SerializeField] private float emptyAlpha = 0.35f;

        /// <summary>Oyuncu eşya penceresinde "Kullan"a bastı.</summary>
        public event Action<ItemType> Clicked;

        private GameObject popup;
        private Image popIcon;
        private TMP_Text popTitle, popDesc, popCount, popUseLabel;
        private Button popUse;
        private ItemType popType;

        private void Awake()
        {
            Inventory.EnsureStarterPack();
            foreach (var s in slots)
            {
                if (s?.button == null) continue;
                var t = s.type;
                s.button.onClick.AddListener(() => ShowInfo(t));
            }
        }

        private void OnEnable() { Inventory.Changed += Refresh; Refresh(); }
        private void OnDisable() { Inventory.Changed -= Refresh; }

        public void Refresh()
        {
            foreach (var s in slots)
            {
                if (s == null) continue;
                int n = Inventory.Count(s.type);
                if (s.count != null) s.count.text = n.ToString();
                if (s.badge != null) s.badge.SetActive(n > 0);
                if (s.icon != null) { var c = s.icon.color; c.a = n > 0 ? 1f : emptyAlpha; s.icon.color = c; }
            }
        }

        // ───── Eşya penceresi: ne işe yarar, kaç tane var, kullan ─────
        private void ShowInfo(ItemType t)
        {
            if (popup == null) BuildPopup();
            if (popup == null) { Clicked?.Invoke(t); return; }
            popType = t;
            int n = Inventory.Count(t);
            Slot slot = null; foreach (var s in slots) if (s != null && s.type == t) slot = s;
            popIcon.sprite = slot?.icon != null ? slot.icon.sprite : null;
            popIcon.color = n > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            popTitle.text = L.T(Inventory.Name(t));
            popDesc.text = L.T(Inventory.Description(t));
            popCount.text = L.T(n > 0 ? $"Elinde: {n}" : "Elinde yok. " + Inventory.HowToEarn);
            bool passive = t == ItemType.Nazar;
            popUse.gameObject.SetActive(n > 0 && !passive);
            Sfx.Play("tik", 0.6f);
            popup.SetActive(true);
            popup.transform.SetAsLastSibling();
        }

        private void HideInfo() { if (popup != null) popup.SetActive(false); }

        private void BuildPopup()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var root = canvas.rootCanvas.transform;
            TMP_FontAsset font = null;
            foreach (var s in slots) if (s?.count != null) { font = s.count.font; break; }
            var navy = new Color(0.133f, 0.212f, 0.400f);
            var cream = new Color(0.961f, 0.937f, 0.890f);

            popup = new GameObject("EsyaPenceresi", typeof(RectTransform), typeof(Image), typeof(Button));
            var prt = (RectTransform)popup.transform; prt.SetParent(root, false);
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;
            popup.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            popup.GetComponent<Button>().onClick.AddListener(HideInfo); // boşluğa dokununca kapanır

            var box = NewChild(popup.transform, "Kutu", new Vector2(820f, 720f), Vector2.zero);
            var bimg = box.gameObject.AddComponent<Image>(); bimg.color = cream;
            box.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // kutuya dokunmak kapatmasın
            var o = box.gameObject.AddComponent<Outline>(); o.effectColor = navy; o.effectDistance = new Vector2(6f, -6f);

            popIcon = NewChild(box, "Ikon", new Vector2(180f, 180f), new Vector2(0f, 230f)).gameObject.AddComponent<Image>();
            popIcon.preserveAspect = true; popIcon.raycastTarget = false;
            popTitle = NewText(box, "Ad", font, 50f, navy, FontStyles.Bold, new Vector2(760f, 70f), new Vector2(0f, 100f));
            popDesc = NewText(box, "Aciklama", font, 36f, new Color(0.2f, 0.18f, 0.16f), FontStyles.Normal, new Vector2(740f, 170f), new Vector2(0f, -15f));
            popCount = NewText(box, "Adet", font, 32f, navy, FontStyles.Italic, new Vector2(740f, 90f), new Vector2(0f, -140f));

            popUse = NewButton(box, "Kullan", "Kullan", font, new Color(0.851f, 0.627f, 0.180f), navy, new Vector2(-170f, -275f));
            popUse.onClick.AddListener(() => { HideInfo(); Clicked?.Invoke(popType); });
            var close = NewButton(box, "Kapat", "Kapat", font, navy, Color.white, new Vector2(170f, -275f));
            close.onClick.AddListener(HideInfo);
            popup.SetActive(false);
        }

        private static RectTransform NewChild(Transform parent, string name, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = size; r.anchoredPosition = pos;
            return r;
        }

        private static TMP_Text NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style, Vector2 box, Vector2 pos)
        {
            var t = NewChild(parent, name, box, pos).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size; t.color = color; t.fontStyle = style; t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            return t;
        }

        private static Button NewButton(Transform parent, string name, string label, TMP_FontAsset font, Color bg, Color fg, Vector2 pos)
        {
            var r = NewChild(parent, name, new Vector2(300f, 96f), pos);
            var img = r.gameObject.AddComponent<Image>(); img.color = bg;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var t = NewText(r, "Yazi", font, 38f, fg, FontStyles.Bold, new Vector2(300f, 96f), Vector2.zero);
            t.text = L.T(label);
            return b;
        }

        /// <summary>Kullanılan eşyanın yuvası kısa zıplar.</summary>
        /// <summary>Eşyanın simgesi (menüdeki Eşyalar sayfası için).</summary>
        public Sprite IconOf(ItemType t)
        {
            foreach (var s in slots) if (s != null && s.type == t && s.icon != null) return s.icon.sprite;
            return null;
        }

        public void Pulse(ItemType t)
        {
            foreach (var s in slots)
                if (s != null && s.type == t && s.button != null) StartCoroutine(PulseRoutine(s.button.transform));
        }

        private System.Collections.IEnumerator PulseRoutine(Transform tr)
        {
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.25f)
            {
                tr.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            tr.localScale = Vector3.one;
        }
    }
}
