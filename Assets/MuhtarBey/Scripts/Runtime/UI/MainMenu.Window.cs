// ============================================================================
// Muhtar Bey: Mahalle Kararları · MainMenu.Window.cs
// Mekanik: Menünün tek penceresi: Defter (hedefler, sonlar, sakinler, rekorlar), Eşyalar ve Ayarlar
//          sekmeleri; yolda yürüyen minik muhtar.
// Neden:   Reigns gibi tüm menü sayfalarını aynı kâğıt zeminde, aynı düzende göstermek için.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Reigns gibi tek pencere: kartın olduğu yeri tamamen kapatır, üstte 3 sekme ikonu (Defter / Eşyalar / Ayarlar),
    /// hepsi aynı kâğıt zemin, aynı çerçeve ve aynı yazı düzeninde. Resimler Resources/UI klasöründen yüklenir.
    /// </summary>
    public partial class MainMenu
    {
        public enum Page { Defter, Hedefler, Sonlar, Esyalar, Ayarlar }

        [Header("Pencere (Reigns tarzı tek pencere)")]
        [SerializeField] private bool useWindow = true;
        [Tooltip("Pencerenin ekran kenarlarından boşluğu")]
        [SerializeField] private float windowMargin = 30f;
        [Tooltip("Muhtarın yolda yürüme hızı (hafta/sn). Reigns gibi yavaş: 4")]
        [SerializeField] private float muhtarWalkSpeed = 4f;
        [Tooltip("Parmak çok ilerideyse ne kadar hızlanır (0 = hep aynı hızda)")]
        [SerializeField] private float muhtarCatchUp = 0.1f;
        [Tooltip("Sürükleme gücü: parmağın şerit boyu kaymasının kaç şerit boyu ilerleteceği (küçük = daha az gider)")]
        [SerializeField] private float dragStrength = 0.5f;

        private static readonly Color WNavy = new Color(0.133f, 0.212f, 0.400f);
        private static readonly Color WMustard = new Color(0.851f, 0.627f, 0.180f);
        private static readonly Color WInk = new Color(0.17f, 0.16f, 0.15f);
        private static readonly Color WFaded = new Color(0.17f, 0.16f, 0.15f, 0.38f);
        private static readonly Color WPaper = new Color(0.976f, 0.902f, 0.796f);

        private GameObject window;
        private RectTransform windowContent;
        private ScrollRect windowScroll;
        private Image[] windowTabs;
        private Page windowPage;
        private Sprite[] endingScenes;
        private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        private float scrubCur, scrubTarget = -1f;

        // ───── Yoldaki minik muhtar (kırmızı direğin yerine): yürür, durur, el sallar ─────
        [Header("Yoldaki muhtar figürü (Resources/UI/muhtar_0..3)")]
        [SerializeField] private Vector2 walkerSize = new Vector2(96f, 140f);
        [Tooltip("Yürüme döngüsünün hızı (kare/sn). Küçük = daha ağır adım")]
        [SerializeField] private float strideFps = 6f;
        [Tooltip("Yürürken hafif zıplama (piksel)")]
        [SerializeField] private float walkBob = 4f;
        private Sprite[] walkerFrames;
        private Image walkerImg;
        private float walkerLastX = -1f, walkerWalk, waveUntil;

        private void SetupWalker()
        {
            if (weekMarker == null || walkerImg != null) return;
            var f = new Sprite[4];
            for (int i = 0; i < 4; i++) { f[i] = Spr("muhtar_" + i); if (f[i] == null) return; }
            walkerFrames = f;
            walkerImg = weekMarker.GetComponent<Image>();
            if (walkerImg == null) walkerImg = weekMarker.gameObject.AddComponent<Image>();
            walkerImg.sprite = f[0]; walkerImg.color = Color.white; walkerImg.preserveAspect = true; walkerImg.raycastTarget = false;
            foreach (Transform ch in weekMarker) ch.gameObject.SetActive(false); // eski bayrak ve taban
            weekMarker.pivot = new Vector2(0.5f, 0f);
            weekMarker.sizeDelta = walkerSize;
        }

        public void Wave(float seconds = 1.6f) => waveUntil = Time.unscaledTime + seconds;

        private void LateUpdate()
        {
            if (walkerImg == null || walkerFrames == null) return;
            float x = weekMarker.anchorMin.x;
            float dx = walkerLastX < 0f ? 0f : x - walkerLastX;
            walkerLastX = x;
            int frame;
            float bob = 0f;
            if (Mathf.Abs(dx) > 0.00005f)
            {
                walkerWalk += Time.unscaledDeltaTime;
                // Adım döngüsü: sol adım - duruş - sağ adım - duruş (iki kare arasında zıplamasın)
                int step = (int)(walkerWalk * strideFps) % 4;
                frame = step == 0 ? 1 : step == 2 ? 2 : 0;
                bob = Mathf.Abs(Mathf.Sin(walkerWalk * strideFps * Mathf.PI * 0.5f)) * walkBob; // hafif aşağı yukarı
                var sc = weekMarker.localScale; sc.x = dx < 0f ? -1f : 1f; weekMarker.localScale = sc; // geri giderken arkasını döner
            }
            else
            {
                walkerWalk = 0f;
                frame = Time.unscaledTime < waveUntil ? 3 : 0;
            }
            weekMarker.anchoredPosition = new Vector2(weekMarker.anchoredPosition.x, bob);
            if (walkerImg.sprite != walkerFrames[frame]) walkerImg.sprite = walkerFrames[frame];
        }

        public void SetEndingScenes(Sprite[] scenes) => endingScenes = scenes;

        [Tooltip("Oyunda üstteki gösterge çubuğuna dokununca açılacak sayfa")]
        [SerializeField] private Page statBarOpens = Page.Esyalar;
        private bool statBarWired;

        /// <summary>Oyundayken üstteki Halk/Kasa/Belediye/Huzur çubuğuna dokununca pencere açılır (Reigns gibi).</summary>
        private void WireStatBar()
        {
            if (statBarWired || !useWindow) return;
            Transform bar = null;
            foreach (var t in CanvasRoot.GetComponentsInChildren<Transform>(true))
                if (t.name == "TopBar") { bar = t; break; }
            if (bar == null) return;
            statBarWired = true;
            var img = bar.GetComponent<Image>();
            if (img == null) { img = bar.gameObject.AddComponent<Image>(); img.color = new Color(1f, 1f, 1f, 0f); }
            img.raycastTarget = true;
            var btn = bar.GetComponent<Button>() ?? bar.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (!IsOpen) OpenWindow(statBarOpens); });
        }

        private void Start() => WireStatBar();

        private void Update()
        {
            if (scrubTarget < 0f) return;
            float diff = Mathf.Abs(scrubTarget - scrubCur);
            if (diff < 0.01f) return;
            scrubCur = Mathf.MoveTowards(scrubCur, scrubTarget, Mathf.Max(muhtarWalkSpeed, diff * muhtarCatchUp) * Time.unscaledDeltaTime);
            ShowTimelineAt(scrubCur, false);
        }

        private Sprite Spr(string name)
        {
            if (spriteCache.TryGetValue(name, out var s)) return s;
            // Dokudan tam dikdörtgen sprite: Unity'nin "Tight" kesimi küçük resimleri (madalya) bozmasın
            var t = Resources.Load<Texture2D>("UI/" + name);
            if (t != null) s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            else s = Resources.Load<Sprite>("UI/" + name);
            spriteCache[name] = s;
            return s;
        }

        // ───── Pencere ─────
        public void OpenWindow(Page page)
        {
            CloseModal();
            Sfx.Play("tik", 0.6f); Haptics.Light();
            if (window == null) BuildWindow();
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            ShowPage(page);
        }

        public void CloseWindow()
        {
            if (window != null && window.activeSelf) window.SetActive(false);
        }

        private void BuildWindow()
        {
            var dim = UiKit.Img(CanvasRoot, "Pencere", new Color(0.09f, 0.13f, 0.24f, 1f));
            UiKit.Stretch(dim.rectTransform);
            window = dim.gameObject;

            var panel = UiKit.Img(dim.transform, "Kagit", Color.white);
            panel.sprite = Spr("pen_kagit");
            if (panel.sprite == null) panel.color = WPaper;
            var pr = panel.rectTransform;
            UiKit.Stretch(pr, windowMargin, windowMargin, windowMargin, windowMargin + 20f);
            var o1 = panel.gameObject.AddComponent<Outline>(); o1.effectColor = WMustard; o1.effectDistance = new Vector2(3f, -3f);
            var o2 = panel.gameObject.AddComponent<Outline>(); o2.effectColor = WNavy; o2.effectDistance = new Vector2(10f, -10f);

            // Köşe kilim motifleri
            var kose = Spr("pen_kose");
            if (kose != null)
                for (int i = 0; i < 4; i++)
                {
                    var c = UiKit.Img(pr, "Kose" + i, Color.white); c.sprite = kose; c.raycastTarget = false;
                    var r = c.rectTransform;
                    var a = new Vector2(i % 2, i / 2 == 0 ? 1 : 0);
                    const float w = 76f, h = 68f, inset = 16f;
                    // Ortadan döndür: aynalanınca panelin dışına taşmasın
                    r.anchorMin = r.anchorMax = a; r.pivot = new Vector2(0.5f, 0.5f);
                    r.anchoredPosition = new Vector2(a.x == 0 ? inset + w / 2f : -inset - w / 2f, a.y == 1 ? -inset - h / 2f : inset + h / 2f);
                    r.sizeDelta = new Vector2(w, h);
                    r.localScale = new Vector3(a.x == 0 ? 1f : -1f, a.y == 1 ? 1f : -1f, 1f);
                }

            // Sekmeler
            string[] on = { "sekme_defter", "sekme_esya", "sekme_ayar" };
            Page[] pages = { Page.Defter, Page.Esyalar, Page.Ayarlar };
            windowTabs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var t = UiKit.Img(pr, "Sekme" + i, Color.white);
                t.sprite = Spr(on[i]); t.preserveAspect = true;
                var r = t.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f); r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2((i - 1) * 210f, -34f); r.sizeDelta = new Vector2(140f, 140f);
                var b = t.gameObject.AddComponent<Button>(); b.targetGraphic = t; b.transition = Selectable.Transition.None;
                var pg = pages[i];
                b.onClick.AddListener(() => { if (windowPage != pg) { Sfx.Play("tik", 0.6f); Haptics.Light(); ShowPage(pg); } });
                windowTabs[i] = t;
            }

            // Kapat
            var x = UiKit.Img(pr, "Kapat", WNavy);
            var xr = x.rectTransform;
            xr.anchorMin = xr.anchorMax = new Vector2(1f, 1f); xr.pivot = new Vector2(1f, 1f);
            xr.anchoredPosition = new Vector2(-34f, -40f); xr.sizeDelta = new Vector2(88f, 88f);
            var xt = Txt(xr, "X", 52f, WPaper, FontStyles.Bold, TextAlignmentOptions.Center); UiKit.Stretch(xt.rectTransform);
            var xb = x.gameObject.AddComponent<Button>(); xb.targetGraphic = x;
            xb.onClick.AddListener(() => { Sfx.Play("tik", 0.6f); CloseWindow(); });

            // Kaydırılabilir içerik
            var sv = UiKit.Rect(pr, "Liste");
            UiKit.Stretch(sv, 46f, 40f, 46f, 200f);
            windowScroll = sv.gameObject.AddComponent<ScrollRect>();
            windowScroll.horizontal = false; windowScroll.movementType = ScrollRect.MovementType.Elastic; windowScroll.scrollSensitivity = 40f;
            var vp = UiKit.Img(sv, "Viewport", new Color(1f, 1f, 1f, 0.003f));
            UiKit.Stretch(vp.rectTransform);
            vp.gameObject.AddComponent<RectMask2D>();
            windowContent = UiKit.Rect(vp.transform, "Icerik");
            windowContent.anchorMin = new Vector2(0f, 1f); windowContent.anchorMax = new Vector2(1f, 1f); windowContent.pivot = new Vector2(0.5f, 1f);
            windowContent.sizeDelta = Vector2.zero;
            var v = windowContent.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 18f; v.padding = new RectOffset(8, 8, 10, 40);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            windowContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            windowScroll.viewport = vp.rectTransform; windowScroll.content = windowContent;
        }

        private void ShowPage(Page page)
        {
            windowPage = page;
            int tab = page == Page.Esyalar ? 1 : page == Page.Ayarlar ? 2 : 0;
            string[] on = { "sekme_defter", "sekme_esya", "sekme_ayar" };
            for (int i = 0; i < 3; i++)
                if (windowTabs[i] != null)
                {
                    var sp = Spr(i == tab ? on[i] : on[i] + "_pasif");
                    if (sp != null) windowTabs[i].sprite = sp;
                    windowTabs[i].rectTransform.localScale = Vector3.one * (i == tab ? 1.08f : 0.9f);
                }

            foreach (Transform ch in windowContent) Destroy(ch.gameObject);
            switch (page)
            {
                case Page.Defter: PageDefter(); break;
                case Page.Hedefler: PageHedefler(); break;
                case Page.Sonlar: PageSonlar(); break;
                case Page.Esyalar: PageEsyalar(); break;
                case Page.Ayarlar: PageAyarlar(); break;
            }
            windowScroll.verticalNormalizedPosition = 1f;
        }

        // ───── Sayfalar ─────
        private void PageDefter()
        {
            var logo = Spr("defter_logo");
            if (logo != null)
            {
                var l = UiKit.Img(windowContent, "Logo", Color.white); l.sprite = logo; l.preserveAspect = true; l.raycastTarget = false;
                Le(l, 0f, 200f);
            }
            else Title("Muhtarlık Defteri");

            int goals = Progress.Goals.Length, ends = Progress.EndingNames.Length, all = characters != null ? characters.Count : 0;
            BigRow("ikon_hedef", "Hedefler", $"{Progress.DoneCount}/{goals} hedef tamam", (float)Progress.DoneCount / goals, () => ShowPage(Page.Hedefler));
            Separator();
            BigRow("ikon_son", "Sonlar", $"{Progress.EndingCount}/{ends} son görüldü", (float)Progress.EndingCount / ends, () => ShowPage(Page.Sonlar));
            Separator();
            BigRow("ikon_sakin", "Sakinler", $"{UnlockedCount()}/{all} komşuyla tanıştın", all > 0 ? (float)UnlockedCount() / all : 0f, OpenCharacters);
            Separator();

            // Rekorlar
            var head = Row(110f);
            Icon(head, "ikon_rekor", 110f);
            var ht = Txt(head, "Rekorlar", 54f, WNavy, FontStyles.Bold, TextAlignmentOptions.Left); Flex(ht);
            var recs = new List<Progress.Run>(Progress.Records(4));
            for (int i = 0; i < 4; i++)
            {
                var row = Row(100f);
                var m = Icon(row, "madalya_" + (i + 1), 90f); m.preserveAspect = true;
                string text;
                if (i < recs.Count)
                {
                    var r = recs[i];
                    string who = string.IsNullOrEmpty(r.title) ? r.name : L.T(r.title) + " " + r.name;
                    text = $"<b>{who}</b>\n<size=78%><color=#223666DD>{Progress.Weeks(r.weeks)} muhtarlık</color></size>";
                }
                else text = "<color=#22366644>. . . . . . . . . . . . . .</color>";
                Flex(Txt(row, text, 38f, WInk, FontStyles.Normal, TextAlignmentOptions.Left));
            }
            Space(16f);
            int cards = Mathf.Min(Progress.CardCount, cardTotal);
            Bar((float)cards / cardTotal, $"{cards}/{cardTotal} kart keşfedildi", 58f);
        }

        private void PageHedefler()
        {
            Back();
            Title("Hedefler");
            var active = new List<Progress.Goal>(Progress.Active());
            foreach (var g in Progress.Goals)
            {
                bool done = Progress.IsDone(g.id), open = !done && active.Contains(g);
                var row = Row(120f);
                var star = UiKit.Rect(row, "Yildiz"); Fixed(star, 56f, 56f);
                if (open) { var si = UiKit.Img(star, "Rozet", Color.white); si.sprite = Spr("ikon_hedef"); si.preserveAspect = true; UiKit.Stretch(si.rectTransform); si.raycastTarget = false; }
                CheckBox(row, done);
                string title = $"<b>{g.title}</b>";
                string desc = done || open ? g.text : "???";
                var t = Txt(row, $"{title}\n<size=72%>{desc}</size>", 44f, done || open ? WInk : WFaded, FontStyles.Normal, TextAlignmentOptions.Left);
                Flex(t);
            }
        }

        private void PageSonlar()
        {
            Back();
            Title("Sonlar");
            var gridGo = UiKit.Rect(windowContent, "Kartlar");
            var grid = gridGo.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(400f, 480f); grid.spacing = new Vector2(40f, 30f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            int n = Progress.EndingNames.Length;
            Le(gridGo, 0f, Mathf.Ceil(n / 2f) * 510f);
            for (int i = 0; i < n; i++)
            {
                bool seen = Progress.EndingSeen(i);
                var cell = UiKit.Rect(gridGo, "Son" + i);
                var card = UiKit.Img(cell, "Kart", Color.white);
                var cr = card.rectTransform;
                cr.anchorMin = new Vector2(0f, 1f); cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(0.5f, 1f);
                cr.anchoredPosition = Vector2.zero; cr.sizeDelta = new Vector2(0f, 400f);
                Sprite sp = seen && endingScenes != null && i < endingScenes.Length ? endingScenes[i] : null;
                card.sprite = sp != null ? sp : lockedSprite;
                card.preserveAspect = false;
                if (card.sprite == null) card.color = seen ? WMustard : WNavy;
                if (!seen) card.color = new Color(1f, 1f, 1f, 0.9f);
                var o = card.gameObject.AddComponent<Outline>(); o.effectColor = WNavy; o.effectDistance = new Vector2(5f, -5f);
                var t = Txt(cell, seen ? Progress.EndingNames[i] : "? ? ?", 34f, seen ? WNavy : WFaded, FontStyles.Bold, TextAlignmentOptions.Center);
                var tr = t.rectTransform;
                tr.anchorMin = new Vector2(0f, 0f); tr.anchorMax = new Vector2(1f, 0f); tr.pivot = new Vector2(0.5f, 0f);
                tr.anchoredPosition = Vector2.zero; tr.sizeDelta = new Vector2(0f, 70f);
            }
        }

        private void PageEsyalar()
        {
            Title("Eşyalar");
            var bar = FindFirstObjectByType<ItemBar>(FindObjectsInactive.Include);
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType)))
            {
                int n = Inventory.Count(t);
                var row = Row(150f);
                var ic = UiKit.Img(row, "Ikon", Color.white);
                ic.sprite = bar != null ? bar.IconOf(t) : null; ic.preserveAspect = true; ic.raycastTarget = false;
                if (n == 0) ic.color = new Color(1f, 1f, 1f, 0.35f);
                Fixed(ic.rectTransform, 120f, 120f);
                var txt = Txt(row, $"<b>{Inventory.Name(t)}</b>  <color=#D9A02E>x{n}</color>\n<size=72%>{Inventory.Description(t)}</size>",
                    42f, n > 0 ? WInk : WFaded, FontStyles.Normal, TextAlignmentOptions.Left);
                Flex(txt);
            }
            Space(10f);
            Flex(Txt(windowContent, "<size=85%>Eşyalar hedef bitirince ve yıl sonu gazetesiyle gelir. Oyunda kartın altındaki simgeye dokunup kullanırsın.</size>",
                34f, WFaded, FontStyles.Italic, TextAlignmentOptions.Center));
        }

        private void PageAyarlar()
        {
            Title("Ayarlar");
            SliderRow("Efekt sesi", Sfx.MasterVolume, v => Sfx.MasterVolume = v, () => Sfx.Play("tik", 0.8f));
            CheckRow("Karakter sesleri", () => Sfx.VoiceEnabled, v => Sfx.VoiceEnabled = v);
            Space(10f);
            SliderRow("Müzik", Music.UserVolume, v => Music.UserVolume = v, null);
            Space(10f);
            CheckRow("Bütün sesler", () => Sfx.Enabled, v => { Sfx.Enabled = v; Music.Refresh(); });
            CheckRow("Titreşim", () => Haptics.Enabled, v => { Haptics.Enabled = v; if (v) Haptics.Medium(); });
            Space(16f);
            var l = Txt(windowContent, "Dil", 46f, WNavy, FontStyles.Bold, TextAlignmentOptions.Left); Le(l, 0f, 64f);
            var box = UiKit.Img(windowContent, "Dil", WPaper);
            Le(box, 0f, 84f);
            var bo = box.gameObject.AddComponent<Outline>(); bo.effectColor = WNavy; bo.effectDistance = new Vector2(4f, -4f);
            var gm = FindFirstObjectByType<GameManager>();
            bool canSwitch = gm == null || gm.InMenu;
            var bt = Txt(box.rectTransform, L.LanguageName + (canSwitch ? "   <size=70%>›  " + (L.En ? "Türkçe" : "English") + "</size>" : ""), 40f, WNavy, FontStyles.Bold, TextAlignmentOptions.Left);
            UiKit.Stretch(bt.rectTransform, 26f, 0f, 20f, 0f);
            if (canSwitch)
            {
                box.raycastTarget = true;
                var lb = box.gameObject.AddComponent<Button>(); lb.targetGraphic = box; lb.transition = Selectable.Transition.None;
                lb.onClick.AddListener(() => { Sfx.Play("tik", 0.6f); Haptics.Light(); L.Switch(!L.En); });
            }
            else
                Flex(Txt(windowContent, "<size=80%>Dili ana menüden değiştirebilirsin.</size>", 34f, WFaded, FontStyles.Normal, TextAlignmentOptions.Left));
            Space(30f);
            Flex(Txt(windowContent, "Muhtar Bey: Mahalle Kararları · v" + Application.version, 30f, WFaded, FontStyles.Normal, TextAlignmentOptions.Center));
        }

        // ───── Parçalar ─────
        private TextMeshProUGUI Txt(Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align)
        {
            var t = UiKit.Rect(parent, "Yazi").gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) t.font = Font;
            t.text = L.T(text); t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = align;
            t.raycastTarget = false; t.richText = true;
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        private void Title(string text)
        {
            var t = Txt(windowContent, text, 72f, WNavy, FontStyles.Bold, TextAlignmentOptions.Left);
            Le(t, 0f, 110f);
        }

        private void Back()
        {
            var row = Row(70f);
            var b = Txt(row, "< Defter", 38f, WNavy, FontStyles.Bold, TextAlignmentOptions.Left);
            b.raycastTarget = true;
            Flex(b);
            var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = b; btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { Sfx.Play("tik", 0.6f); ShowPage(Page.Defter); });
        }

        private RectTransform Row(float h)
        {
            var row = UiKit.Rect(windowContent, "Satir");
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 24f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            Le(row, 0f, h);
            return row;
        }

        private Image Icon(Transform parent, string sprite, float size)
        {
            var i = UiKit.Img(parent, "Ikon", Color.white);
            i.sprite = Spr(sprite); i.preserveAspect = true; i.raycastTarget = false;
            Fixed(i.rectTransform, size, size);
            return i;
        }

        /// <summary>Defter'in büyük satırı: yuvarlak ikon, başlık, alt yazı, dolum çubuğu, ok. Dokununca açılır.</summary>
        private void BigRow(string icon, string title, string sub, float fill, System.Action onClick)
        {
            var row = Row(170f);
            var bg = row.gameObject.AddComponent<Image>(); bg.color = new Color(1f, 1f, 1f, 0.001f);
            var btn = row.gameObject.AddComponent<Button>(); btn.targetGraphic = bg;
            btn.onClick.AddListener(() => { Sfx.Play("tik", 0.6f); Haptics.Light(); onClick?.Invoke(); });
            Icon(row, icon, 150f);
            var col = UiKit.Rect(row, "Yazilar"); Flex(col);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 8f; v.childAlignment = TextAnchor.MiddleLeft;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            Le(Txt(col, $"<b>{title}</b>", 52f, WNavy, FontStyles.Normal, TextAlignmentOptions.Left), 0f, 62f);
            Le(Txt(col, sub, 32f, WInk, FontStyles.Normal, TextAlignmentOptions.Left), 0f, 40f);
            BarIn(col, fill, null, 30f);
            var arrow = Txt(row, ">", 80f, WNavy, FontStyles.Bold, TextAlignmentOptions.Center);
            Fixed(arrow.rectTransform, 50f, 120f);
        }

        private void Separator()
        {
            var s = UiKit.Img(windowContent, "Cizgi", WMustard); s.raycastTarget = false;
            Le(s, 0f, 4f);
        }

        private void Bar(float f, string label, float h) => BarIn(windowContent, f, label, h);

        private void BarIn(Transform parent, float f, string label, float h)
        {
            var bg = UiKit.Img(parent, "Cubuk", WPaper);
            Le(bg, 0f, h);
            var o = bg.gameObject.AddComponent<Outline>(); o.effectColor = WNavy; o.effectDistance = new Vector2(4f, -4f);
            var fill = UiKit.Img(bg.transform, "Dolu", WMustard);
            var r = fill.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
            r.offsetMin = new Vector2(5f, 5f); r.offsetMax = new Vector2(-5f, -5f);
            fill.raycastTarget = false;
            if (f <= 0.001f) fill.enabled = false;
            if (!string.IsNullOrEmpty(label))
            {
                var t = Txt(bg.transform, label, h * 0.5f, WNavy, FontStyles.Bold, TextAlignmentOptions.Center);
                UiKit.Stretch(t.rectTransform);
            }
        }

        private void CheckBox(Transform parent, bool on)
        {
            var box = UiKit.Img(parent, "Kutu", WPaper);
            Fixed(box.rectTransform, 64f, 64f);
            var o = box.gameObject.AddComponent<Outline>(); o.effectColor = WNavy; o.effectDistance = new Vector2(4f, -4f);
            box.raycastTarget = false;
            Tick(box.rectTransform, on);
        }

        /// <summary>Kutunun içine tik işareti (Resources/UI/tik.png; yoksa iki çubuk).</summary>
        private void Tick(RectTransform box, bool on)
        {
            var sp = Spr("tik");
            if (sp != null)
            {
                var img = UiKit.Img(box, "Tik", Color.white);
                img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
                var r = img.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.55f, 0.6f); r.sizeDelta = new Vector2(78f, 78f);
                img.gameObject.SetActive(on);
                return;
            }
            var root = UiKit.Rect(box, "Tik"); UiKit.Stretch(root);
            var a = UiKit.Img(root, "Kisa", WMustard); var ar = a.rectTransform;
            ar.anchorMin = ar.anchorMax = new Vector2(0.36f, 0.42f); ar.sizeDelta = new Vector2(12f, 30f); ar.localRotation = Quaternion.Euler(0, 0, 45f);
            var b = UiKit.Img(root, "Uzun", WMustard); var br = b.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.6f, 0.52f); br.sizeDelta = new Vector2(12f, 52f); br.localRotation = Quaternion.Euler(0, 0, -38f);
            a.raycastTarget = b.raycastTarget = false;
            root.gameObject.SetActive(on);
        }

        private void CheckRow(string label, System.Func<bool> get, System.Action<bool> set)
        {
            var row = Row(96f);
            var box = UiKit.Img(row, "Kutu", WPaper);
            Fixed(box.rectTransform, 64f, 64f);
            var o = box.gameObject.AddComponent<Outline>(); o.effectColor = WNavy; o.effectDistance = new Vector2(4f, -4f);
            Tick(box.rectTransform, get());
            var tick = box.transform.Find("Tik").gameObject;
            var t = Txt(row, label, 44f, WInk, FontStyles.Normal, TextAlignmentOptions.Left);
            t.raycastTarget = true; Flex(t);
            System.Action toggle = () => { set(!get()); tick.SetActive(get()); Sfx.Play("tik", 0.6f); };
            var b1 = box.gameObject.AddComponent<Button>(); b1.targetGraphic = box; b1.onClick.AddListener(() => toggle());
            var b2 = t.gameObject.AddComponent<Button>(); b2.targetGraphic = t; b2.transition = Selectable.Transition.None; b2.onClick.AddListener(() => toggle());
        }

        private void SliderRow(string label, float value, System.Action<float> set, System.Action onRelease)
        {
            Le(Txt(windowContent, label, 46f, WNavy, FontStyles.Bold, TextAlignmentOptions.Left), 0f, 64f);
            var holder = UiKit.Rect(windowContent, "Kaydirici");
            Le(holder, 0f, 70f);
            var slider = holder.gameObject.AddComponent<Slider>();
            var bg = UiKit.Img(holder, "Zemin", WPaper);
            var bgr = bg.rectTransform; bgr.anchorMin = new Vector2(0f, 0.5f); bgr.anchorMax = new Vector2(1f, 0.5f);
            bgr.sizeDelta = new Vector2(0f, 26f); bgr.anchoredPosition = Vector2.zero;
            var bo = bg.gameObject.AddComponent<Outline>(); bo.effectColor = WNavy; bo.effectDistance = new Vector2(3f, -3f);
            var fillArea = UiKit.Rect(holder, "DoluAlan");
            fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-8f, 18f); fillArea.anchoredPosition = Vector2.zero;
            var fill = UiKit.Img(fillArea, "Dolu", WMustard); fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = UiKit.Rect(holder, "TutamacAlan");
            UiKit.Stretch(handleArea, 24f, 0f, 24f, 0f);
            // Slider tutamacı boyunu kendisi ayarlar (bütün yükseklik); elmas onun içinde sabit boyda durur
            var handle = UiKit.Rect(handleArea, "Tutamac");
            handle.sizeDelta = new Vector2(48f, 0f);
            var diamond = UiKit.Img(handle, "Elmas", WMustard);
            var dr = diamond.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f); dr.sizeDelta = new Vector2(38f, 38f);
            dr.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var ho = diamond.gameObject.AddComponent<Outline>(); ho.effectColor = WNavy; ho.effectDistance = new Vector2(4f, -4f);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle; slider.targetGraphic = diamond;
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0f; slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(v => set(v));
            if (onRelease != null)
            {
                var trig = holder.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var e = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
                e.callback.AddListener(_ => onRelease());
                trig.triggers.Add(e);
            }
        }

        private void Space(float h) { var r = UiKit.Rect(windowContent, "Bosluk"); Le(r, 0f, h); }

        private static void Le(Component c, float w, float h)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (w > 0f) { le.preferredWidth = w; le.minWidth = w; }
            if (h > 0f) { le.preferredHeight = h; le.minHeight = h; }
        }

        private static void Fixed(RectTransform r, float w, float h)
        {
            var le = r.GetComponent<LayoutElement>() ?? r.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = w; le.preferredHeight = le.minHeight = h;
            r.sizeDelta = new Vector2(w, h);
        }

        private static void Flex(Component c)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
        }
    }
}
