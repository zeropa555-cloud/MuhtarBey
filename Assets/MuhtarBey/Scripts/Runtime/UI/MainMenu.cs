// ============================================================================
// Muhtar Bey: Mahalle Kararları · MainMenu.cs
// Mekanik: Ana menü: açılış logosu, mahalle yükleme yazıları, muhtarlık sahnesi, zaman çizgisi ve
//          hedefler. Sağa kaydır = göreve başla.
// Neden:   Menüyü de bir kart gibi kaydırarak kullanmak; oyunun tek el hareketiyle oynanma fikrini
//          menüye taşımak için.
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Ana menü (Reigns tarzı ama kartlı): açılışta logo + mahalle yükleme yazıları,
    /// sonra kartın yerinde muhtarlık sahnesi. Sağa kaydır = göreve başla, sola = ayarlar.
    /// Kartın kendisini GameManager yönetir; bu sınıf sadece üstündeki/altındaki parçaları açıp kapar.
    /// </summary>
    /// <summary>Karakter galerisinde açılan kartlar: karakterin ilk kartı gelince açılır (cihazda saklanır).</summary>
    public static class Unlocks
    {
        private const string Prefix = "MuhtarBey.Tanisildi.";
        public static bool IsUnlocked(string name) => !string.IsNullOrEmpty(name) && PlayerPrefs.GetInt(Prefix + name, 0) == 1;
        public static void Unlock(string name)
        {
            if (string.IsNullOrEmpty(name) || IsUnlocked(name)) return;
            PlayerPrefs.SetInt(Prefix + name, 1);
            PlayerPrefs.Save();
        }
    }

    public partial class MainMenu : MonoBehaviour
    {
        [Header("Açılış")]
        [SerializeField] private CanvasGroup splash;
        [SerializeField] private TMP_Text splashLine;
        [SerializeField] private float splashLineTime = 0.8f;
        [Tooltip("Logo (parıltı bunun içinde kayar).")]
        [SerializeField] private Image splashLogo;
        [SerializeField] private RectTransform splashShine;
        [SerializeField] private TMP_Text tapText;
        [SerializeField] private RectTransform spinner;
        [SerializeField] private float shineEvery = 2.6f;
        [Tooltip("Logonun saydamdan renkliye geçiş süresi (müzik de bu sürede yükselir).")]
        [SerializeField] private float logoFadeTime = 1.6f;
        [SerializeField] private string[] loadingLines =
        {
            "Çay demleniyor…",
            "Rasim dedikodu topluyor…",
            "Mühür aranıyor…",
            "Ayşe Teyze kedileri sayıyor…",
            "Hasan Abi tavlayı kuruyor…",
            "Serkan Bey evrak hazırlıyor…",
        };

        [Header("Menü parçaları")]
        [Tooltip("Menüde görünen her şey (logo, bilgi yazısı, butonlar).")]
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Button charactersButton;
        [SerializeField] private Button endingsButton;
        [SerializeField] private Button settingsButton;
        [Tooltip("Menüdeyken gizlenecek oyun parçaları (göstergeler, eşya çubuğu, hafta yazısı).")]
        [SerializeField] private GameObject[] hideDuringMenu;

        [Header("Ayarlar")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button soundButton;
        [SerializeField] private TMP_Text soundLabel;
        [SerializeField] private Button vibrationButton;
        [SerializeField] private TMP_Text vibrationLabel;
        [SerializeField] private Button settingsClose;

        [Header("Karakterler")]
        [SerializeField] private GameObject charactersPanel;
        [SerializeField] private RectTransform charactersGrid;
        [SerializeField] private Button charactersClose;
        [SerializeField] private TMP_Text charactersTitle;
        [Tooltip("Kilitli karakterlerde görünen kart arkası.")]
        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private string charactersTitleFormat = "Mahallenin sakinleri  {0}/{1}";

        [Header("Yazılar")]
        [SerializeField] private string infoFormat = "{0}. dönem · En uzun muhtarlık: {1}\n<size=80%>Hedef: 1 yıl muhtarlık yap</size>";
        [SerializeField] private string firstInfo = "İlk dönemin, hayırlı olsun muhtarım.\n<size=80%>Hedef: 1 yıl muhtarlık yap</size>";
        [SerializeField] private string endingsSoon = "Sonlar · yakında";

        private const string RunsKey = "MuhtarBey.Donem";
        private const string BestKey = "MuhtarBey.EnUzun";

        [Header("Reigns menüsü (Muhtar Bey > Kurulum > Reigns Menüsünü Kur bağlar)")]
        [SerializeField] private TMP_Text weekText;
        [SerializeField] private TMP_Text weekShadow;
        [SerializeField] private RectTransform weekMarker;
        [Tooltip("İşaretin yoldaki en sol ve en sağ yeri (şeridin genişliğine oranla)")]
        [SerializeField] private Vector2 markerRange = new Vector2(0.30f, 0.80f);
        [Tooltip("Kaç haftada işaret yolun sonuna (çınara) varır")]
        [SerializeField] private int markerFullWeeks = 78;
        [SerializeField] private TMP_Text muhtarName;
        [SerializeField] private TMP_Text[] goalTexts;
        [Tooltip("Menüde kartın yerine: oyunu başlatan buton")]
        [SerializeField] private Button startButton;
        [SerializeField] private Image[] goalTicks;

        [Header("Defter penceresi (resimli; Yenilikleri Uygula kurar)")]
        [SerializeField] private GameObject defterPanel;
        [SerializeField] private TMP_Text[] defterRowTexts;
        [SerializeField] private RectTransform[] defterRowFills;
        [SerializeField] private Button[] defterRowButtons;
        [SerializeField] private Button defterClose;
        [SerializeField] private TMP_Text defterRecordsTitle;
        [SerializeField] private TMP_Text[] defterRecords;
        [SerializeField] private TMP_Text defterCardsText;
        [SerializeField] private RectTransform defterCardsFill;

        public bool IsOpen { get; private set; }
        public bool SplashDone { get; private set; }

        public static int Runs => PlayerPrefs.GetInt(RunsKey, 0);
        public static int BestWeeks => PlayerPrefs.GetInt(BestKey, 0);

        /// <summary>Bir dönem bitince çağrılır: dönem sayısı ve rekor kaydedilir.</summary>
        public static void RecordRun(int weeks)
        {
            PlayerPrefs.SetInt(RunsKey, Runs + 1);
            if (weeks > BestWeeks) PlayerPrefs.SetInt(BestKey, weeks);
            PlayerPrefs.Save();
        }

        public static string FormatWeeks(int week, int perYear = 52)
        {
            int y = week / perYear, w = week % perYear;
            return L.Weeks(y, w);
        }

        private IReadOnlyList<CharacterData> characters;
        private bool galleryBuilt;
        private TMP_Text endingsLabel;

        private void Awake()
        {
            // Reigns gibi üç sekme: Defter (hedefler, sonlar, sakinler, rekorlar) · Eşyalar · Ayarlar
            if (charactersButton != null) { charactersButton.onClick.AddListener(OpenDefter); SetLabel(charactersButton, "Defter"); }
            if (endingsButton != null)
            {
                endingsButton.onClick.AddListener(OpenItems);
                endingsLabel = endingsButton.GetComponentInChildren<TMP_Text>(true);
                SetLabel(endingsButton, "Eşyalar");
            }
            if (settingsButton != null) { settingsButton.onClick.AddListener(OpenSettings); SetLabel(settingsButton, "Ayarlar"); }
            if (startButton != null) startButton.onClick.AddListener(() =>
            {
                var gm = FindFirstObjectByType<GameManager>();
                if (gm != null) gm.StartFromMenu();
            });
            if (settingsClose != null) settingsClose.onClick.AddListener(CloseSettings);
            if (soundButton != null) soundButton.onClick.AddListener(() => { Sfx.Enabled = !Sfx.Enabled; Music.Refresh(); RefreshSettings(); Sfx.Play("tik", 0.6f); });
            if (vibrationButton != null) vibrationButton.onClick.AddListener(() => { Haptics.Enabled = !Haptics.Enabled; RefreshSettings(); Haptics.Medium(); });
            if (charactersClose != null) charactersClose.onClick.AddListener(CloseCharacters);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (charactersPanel != null) charactersPanel.SetActive(false);
            if (splash != null) { splash.gameObject.SetActive(true); splash.alpha = 1f; Sfx.Hold = true; }
            if (splashLogo != null) { var c = splashLogo.color; splashLogo.color = new Color(c.r, c.g, c.b, 0f); } // ilk karede logo görünmesin // ilk kartın sesi de beklesin
        }

        public void SetCharacters(IReadOnlyList<CharacterData> list) => characters = list;

        /// <summary>Açılış ekranı (sadece uygulama ilk açıldığında). Bitince onDone çağrılır.</summary>
        public void PlaySplash(System.Action onDone)
        {
            if (splash == null) { Sfx.Hold = false; SplashDone = true; onDone?.Invoke(); return; }
            StartCoroutine(SplashRoutine(onDone));
        }

        private IEnumerator SplashRoutine(System.Action onDone)
        {
            Sfx.Hold = true; // dokunana kadar efekt/karakter sesi yok; sadece açılış müziği
            // Logo renklenirken kısa saz + def jingle'ı (karakter/efekt sesleri yine dokununca açılır)
            Sfx.Hold = false; Sfx.Play("logo_muzik", 0.9f, 0f); Sfx.Hold = true;
            splash.gameObject.SetActive(true);
            splash.alpha = 1f; splash.blocksRaycasts = true;
            if (splashLine != null) splashLine.gameObject.SetActive(false);
            if (spinner != null) spinner.gameObject.SetActive(false);
            if (tapText != null) tapText.gameObject.SetActive(true);

            // 1) Logo belirir
            if (splashLogo != null)
            {
                var c = splashLogo.color;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / logoFadeTime)
                {
                    float e = t * t * (3f - 2f * t); // yumuşak başlar, yumuşak biter
                    splashLogo.color = new Color(c.r, c.g, c.b, e);
                    splashLogo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
                    yield return null;
                }
                splashLogo.color = new Color(c.r, c.g, c.b, 1f);
                splashLogo.rectTransform.localScale = Vector3.one;
            }

            // 2) Dokunana kadar bekle: logo parlar, "dokun" yazısı nefes alır
            float shineT = 0.4f, clock = 0f;
            float logoW = splashLogo != null ? splashLogo.rectTransform.rect.width : 900f;
            while (!Pressed())
            {
                float dt = Time.unscaledDeltaTime;
                clock += dt; shineT -= dt;
                if (tapText != null) tapText.alpha = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(clock * 3f));
                if (splashShine != null)
                {
                    if (shineT <= 0f) shineT = shineEvery;
                    float p = 1f - Mathf.Clamp01((shineT - (shineEvery - 0.7f)) / 0.7f); // ilk 0.7 sn kayar
                    splashShine.gameObject.SetActive(shineT > shineEvery - 0.7f);
                    splashShine.anchoredPosition = new Vector2(Mathf.Lerp(-logoW, logoW, p), 0f);
                }
                yield return null;
            }
            if (splashShine != null) splashShine.gameObject.SetActive(false);
            if (tapText != null) tapText.gameObject.SetActive(false);
            Sfx.Hold = false;
            Sfx.Play("tik", 0.7f, 0f);
            Haptics.Light();

            // 3) Yükleme: mahalle yazıları + dönen simge
            if (splashLine != null) splashLine.gameObject.SetActive(true);
            if (spinner != null) spinner.gameObject.SetActive(true);
            var lines = new List<string>(loadingLines);
            for (int i = lines.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (lines[i], lines[j]) = (lines[j], lines[i]); }
            int count = Mathf.Min(2, lines.Count);
            float step = 0f;
            for (int i = 0; i < count; i++)
            {
                if (splashLine != null) splashLine.text = L.T(lines[i]);
                for (float t = 0f; t < splashLineTime; t += Time.unscaledDeltaTime)
                {
                    step += Time.unscaledDeltaTime;
                    if (spinner != null && step >= 0.18f) { step = 0f; spinner.Rotate(0f, 0f, -90f); } // tık tık döner
                    yield return null;
                }
            }

            SplashDone = true;
            onDone?.Invoke(); // kart arkada dönerek gelirken açılış soluyor
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                splash.alpha = 1f - t / 0.35f;
                yield return null;
            }
            splash.alpha = 0f; splash.blocksRaycasts = false;
            splash.gameObject.SetActive(false);
        }

        private static bool Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Pointer.current;
            return p != null && p.press.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        /// <summary>Menünün üst/alt parçalarını gösterir (kart GameManager'da).</summary>
        public void Show()
        {
            IsOpen = true;
            if (SplashDone) Music.Menu();
            if (menuRoot != null) menuRoot.SetActive(true);
            if (hideDuringMenu != null) foreach (var g in hideDuringMenu) if (g != null) g.SetActive(false);
            RefreshReigns();
            if (infoText != null)
            {
                var goal = System.Linq.Enumerable.FirstOrDefault(Progress.Active());
                string hedef = goal != null ? $"Hedef: {goal.text}" : "Bütün hedefler tamam!";
                infoText.text = L.T($"{Progress.CurrentNo}. dönem · {Progress.UpcomingName}\n<size=80%>{hedef}</size>");
            }
        }

        public void Hide()
        {
            IsOpen = false;
            if (menuRoot != null) menuRoot.SetActive(false);
            if (hideDuringMenu != null) foreach (var g in hideDuringMenu) if (g != null) g.SetActive(true);
            CloseSettings(); CloseCharacters(); CloseModal(); CloseWindow();
            if (defterPanel != null) defterPanel.SetActive(false);
        }

        // ───── Zaman çizgisi (Reigns gibi): yolda her muhtarın dönemi bir şerit, parmakla sürükleyip geçmişe bakılır ─────
        [Tooltip("Zaman çizgisinin yoldaki yüksekliği (şeride oranla) ve kalınlığı")]
        [SerializeField] private float timelineY = 0.15f;
        [SerializeField] private float timelineThickness = 14f;
        [Tooltip("Menü açılınca muhtarın yürüme süresi (sn)")]
        [SerializeField] private float introWalkTime = 3f;
        private static readonly Color SegOld = new Color(0.851f, 0.627f, 0.180f, 0.85f);   // hardal: eski muhtarlar
        private static readonly Color SegAlt = new Color(0.93f, 0.80f, 0.52f, 0.95f);      // açık hardal (sırayla)
        private static readonly Color SegSel = new Color(0.78f, 0.16f, 0.16f, 1f);         // kırmızı: seçili muhtar
        private RectTransform timelineRoot;
        private readonly List<UnityEngine.UI.Image> segments = new List<UnityEngine.UI.Image>();
        private readonly List<GameObject> separators = new List<GameObject>();
        [Tooltip("Dönemler arasındaki ayraç boyu (Resources/UI/donem_ayrac.png varsa o resim, yoksa elmas)")]
        [SerializeField] private float separatorSize = 30f;
        private Coroutine timelineAnim;
        private int timelineTotal;

        /// <summary>Şerit: çizgi yeniden kurulur, işaret son muhtarın başından bugüne kayarak gelir, sayı artar.</summary>
        private void RefreshReigns()
        {
            BuildTimeline();
            if (timelineAnim != null) StopCoroutine(timelineAnim);
            if (weekMarker != null && isActiveAndEnabled) timelineAnim = StartCoroutine(AnimateTimeline());
            else ShowTimelineAt(timelineTotal, true);
            RefreshGoals();
        }

        private void BuildTimeline()
        {
            var runs = Progress.Runs;
            timelineTotal = Progress.TotalWeeks;
            if (weekMarker == null) return;
            SetupWalker();
            var strip = weekMarker.parent as RectTransform;
            if (timelineRoot == null)
            {
                timelineRoot = UiKit.Rect(strip, "ZamanCizgisi");
                timelineRoot.SetSiblingIndex(weekMarker.GetSiblingIndex()); // işaretin altında
                var bg = timelineRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
                bg.color = new Color(0.133f, 0.212f, 0.400f, 0.55f); bg.raycastTarget = false;
                var img = strip.GetComponent<UnityEngine.UI.Image>(); if (img != null) img.raycastTarget = true;
                var scrub = strip.gameObject.GetComponent<TimelineScrub>() ?? strip.gameObject.AddComponent<TimelineScrub>();
                scrub.onScrubDelta = du =>
                {
                    if (timelineAnim != null) { StopCoroutine(timelineAnim); timelineAnim = null; }
                    if (scrubTarget < 0f) scrubTarget = scrubCur;
                    float span = Mathf.Max(0.05f, markerRange.y - markerRange.x);
                    scrubTarget = Mathf.Clamp(scrubTarget + du / span * Mathf.Max(1, timelineTotal) * dragStrength, 0f, timelineTotal);
                };
                scrub.onRelease = () => { };
            }
            timelineRoot.anchorMin = new Vector2(markerRange.x, timelineY);
            timelineRoot.anchorMax = new Vector2(markerRange.y, timelineY);
            timelineRoot.pivot = new Vector2(0.5f, 0.5f);
            timelineRoot.sizeDelta = new Vector2(0f, timelineThickness);
            timelineRoot.anchoredPosition = Vector2.zero;

            foreach (var sg in segments) if (sg != null) Destroy(sg.gameObject);
            segments.Clear();
            foreach (var sp in separators) if (sp != null) Destroy(sp);
            separators.Clear();
            float T = Mathf.Max(1, timelineTotal);
            int start = 0;
            for (int i = 0; i < runs.Count; i++)
            {
                var seg = UiKit.Img(timelineRoot, "Donem" + runs[i].no, i % 2 == 0 ? SegOld : SegAlt);
                var r = seg.rectTransform;
                r.anchorMin = new Vector2(start / T, 0f);
                r.anchorMax = new Vector2((start + runs[i].weeks) / T, 1f);
                r.offsetMin = new Vector2(1f, 0f); r.offsetMax = new Vector2(-1f, 0f);
                seg.raycastTarget = false;
                segments.Add(seg);
                start += runs[i].weeks;
                AddSeparator(start / T); // her dönemin bittiği yer: küçük ayraç (Reigns'teki gibi)
            }
        }

        private void AddSeparator(float x)
        {
            var go = new GameObject("Ayrac", typeof(RectTransform));
            go.layer = timelineRoot.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(timelineRoot, false);
            r.anchorMin = r.anchorMax = new Vector2(x, 0.5f);
            separators.Add(go);
            var custom = Resources.Load<Texture2D>("UI/donem_ayrac");
            if (custom != null)
            {
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = Sprite.Create(custom, new Rect(0, 0, custom.width, custom.height), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
                img.preserveAspect = true; img.raycastTarget = false;
                r.pivot = new Vector2(0.5f, 0f);
                r.sizeDelta = new Vector2(separatorSize * 1.4f, separatorSize * 1.4f);
                r.anchoredPosition = new Vector2(0f, timelineThickness * 0.3f);
                return;
            }
            // Yedek: lacivert çerçeveli küçük hardal elmas
            var navy = go.AddComponent<UnityEngine.UI.Image>();
            navy.color = new Color(0.133f, 0.212f, 0.400f); navy.raycastTarget = false;
            r.sizeDelta = Vector2.one * separatorSize;
            r.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var inner = UiKit.Img(r, "Ic", new Color(0.851f, 0.627f, 0.180f));
            UiKit.Stretch(inner.rectTransform, 5f, 5f, 5f, 5f);
            inner.raycastTarget = false;
        }

        private System.Collections.IEnumerator AnimateTimeline()
        {
            var last = Progress.LastRun;
            int from = last != null ? timelineTotal - last.weeks : 0;
            scrubTarget = -1f; scrubCur = from;
            ShowTimelineAt(from, false);
            yield return new WaitForSecondsRealtime(0.35f);
            for (float x = 0f; x < 1f; x += Time.unscaledDeltaTime / introWalkTime)
            {
                float e = x * x * (3f - 2f * x); // yavaş başla, yavaş dur
                scrubCur = Mathf.Lerp(from, timelineTotal, e);
                ShowTimelineAt(scrubCur, false);
                yield return null;
            }
            scrubCur = timelineTotal; ShowTimelineAt(timelineTotal, true);
            Wave(); // yeni muhtar el sallar
            timelineAnim = null;
        }

        /// <summary>Çizginin w. haftası: işaret oraya gider, sayı o hafta, etikette o haftanın muhtarı.</summary>
        /// <summary>pos: işaretin yeri (küsuratlı, muhtar akıcı yürüsün); sayı ve ad en yakın haftaya göre.</summary>
        private void ShowTimelineAt(float pos, bool upcoming)
        {
            var runs = Progress.Runs;
            pos = Mathf.Clamp(pos, 0f, timelineTotal);
            int w = Mathf.RoundToInt(pos);
            string big = $"{w}<size=35%>\nhafta</size>";
            if (weekText != null) weekText.text = L.T(big);
            if (weekShadow != null) weekShadow.text = L.T(big);

            if (weekMarker != null)
            {
                float t = timelineTotal > 0 ? pos / timelineTotal : 0f;
                float x = Mathf.Lerp(markerRange.x, markerRange.y, t);
                weekMarker.anchorMin = new Vector2(x, weekMarker.anchorMin.y);
                weekMarker.anchorMax = new Vector2(x, weekMarker.anchorMax.y);
            }

            // Hangi muhtarın dönemi?
            int idx = -1, start = 0;
            if (!upcoming)
                for (int i = 0; i < runs.Count; i++)
                {
                    if (w <= start + runs[i].weeks && (w > start || runs[i].weeks == 0 || i == 0)) { idx = i; break; }
                    start += runs[i].weeks;
                }
            for (int i = 0; i < segments.Count; i++)
                if (segments[i] != null) segments[i].color = i == idx ? SegSel : (i % 2 == 0 ? SegOld : SegAlt);

            if (muhtarName == null) return;
            if (idx >= 0)
            {
                var r = runs[idx];
                string who = string.IsNullOrEmpty(r.title) ? r.name : L.T(r.title) + " " + r.name;
                string end = r.ending >= 0 && r.ending < Progress.EndingNames.Length ? " · " + Progress.EndingNames[r.ending] : "";
                muhtarName.text = L.T($"{who}\n<size=60%>{r.no}. dönem · {Progress.Weeks(r.weeks)}{end}</size>");
            }
            else muhtarName.text = L.T($"{Progress.UpcomingName}\n<size=60%>{Progress.CurrentNo}. dönem · göreve hazır</size>");
        }

        private static int goalsCelebratedRun = -1;
        private Coroutine goalSwap;

        /// <summary>
        /// Hedef panosu: bu dönem biten hedefler önce tikli görünür, biraz sonra yerlerine yenileri gelir (Reigns gibi).
        /// Bir dönemin kutlaması bir kez gösterilir; sonraki açılışlarda direkt yeni hedefler.
        /// </summary>
        private void RefreshGoals()
        {
            if (goalTexts == null) return;
            if (goalSwap != null) { StopCoroutine(goalSwap); goalSwap = null; }
            int runNo = Progress.Runs.Count;
            if (Progress.DoneThisRun.Count > 0 && goalsCelebratedRun != runNo && isActiveAndEnabled)
            {
                goalsCelebratedRun = runNo;
                var done = new List<(Progress.Goal, bool)>();
                foreach (var id in Progress.DoneThisRun) { var g = Progress.Find(id); if (g != null && done.Count < 3) done.Add((g, true)); }
                foreach (var g in Progress.Active()) if (done.Count < 3) done.Add((g, false));
                ShowGoals(done);
                goalSwap = StartCoroutine(SwapGoals());
            }
            else ShowGoals(ActiveGoals());
        }

        private static List<(Progress.Goal, bool)> ActiveGoals()
        {
            var l = new List<(Progress.Goal, bool)>();
            foreach (var g in Progress.Active()) l.Add((g, false));
            return l;
        }

        private System.Collections.IEnumerator SwapGoals()
        {
            yield return new WaitForSecondsRealtime(introWalkTime + 1.2f); // muhtar yürüyüp el salladıktan sonra
            // biten satırlar silinir, yenileri belirir
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.3f) { SetGoalsAlpha(t); yield return null; }
            ShowGoals(ActiveGoals());
            Sfx.Play("tik", 0.7f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f) { SetGoalsAlpha(t); yield return null; }
            SetGoalsAlpha(1f);
            goalSwap = null;
        }

        private void SetGoalsAlpha(float a)
        {
            foreach (var t in goalTexts) if (t != null) t.alpha = a;
            if (goalTicks != null) foreach (var k in goalTicks) if (k != null) { var c = k.color; c.a = a; k.color = c; }
        }

        private void ShowGoals(List<(Progress.Goal g, bool done)> list)
        {
            var tick = Spr("tik");
            for (int i = 0; i < goalTexts.Length; i++)
            {
                bool has = i < list.Count;
                if (goalTexts[i] != null)
                    goalTexts[i].text = L.T(has ? (list[i].done ? $"<s>{list[i].g.text}</s>  <b>{list[i].g.title}</b>" : list[i].g.text) : "");
                if (goalTicks != null && i < goalTicks.Length && goalTicks[i] != null)
                {
                    var k = goalTicks[i];
                    if (tick != null && k.sprite != tick)
                    {
                        // hardal kare yerine tik işareti
                        k.sprite = tick; k.color = Color.white; k.preserveAspect = true;
                        k.rectTransform.sizeDelta = new Vector2(58f, 58f);
                    }
                    k.enabled = has && list[i].done;
                }
            }
        }

        // ───── Ayarlar ─────
        public void OpenSettings()
        {
            if (useWindow) { OpenWindow(Page.Ayarlar); return; }
            CloseModal();
            Sfx.Play("tik", 0.6f);
            var c = UiKit.Modal(CanvasRoot, "Ayarlar", "Ayarlar", Font, out modal, null);
            BuildSettings(c);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null && settingsPanel.activeSelf) settingsPanel.SetActive(false);
            if (modal != null && modal.name == "Ayarlar") CloseModal();
        }

        private void RefreshSettings()
        {
            if (soundLabel != null) soundLabel.text = L.T(Sfx.Enabled ? "Ses: Açık" : "Ses: Kapalı");
            if (vibrationLabel != null) vibrationLabel.text = L.T(Haptics.Enabled ? "Titreşim: Açık" : "Titreşim: Kapalı");
        }

        // ───── Karakterler ─────
        public void OpenCharacters()
        {
            if (charactersPanel == null) return;
            Sfx.Play("tik", 0.6f);
            BuildGallery(); // her açılışta: yeni tanışılanlar görünsün
            charactersPanel.SetActive(true);
            charactersPanel.transform.SetAsLastSibling(); // Defter'in üstünde açılsın
        }

        public void CloseCharacters() { if (charactersPanel != null && charactersPanel.activeSelf) charactersPanel.SetActive(false); }

        private void BuildGallery()
        {
            galleryBuilt = true;
            if (charactersGrid == null || characters == null) return;
            for (int i = charactersGrid.childCount - 1; i >= 0; i--) Destroy(charactersGrid.GetChild(i).gameObject);
            int open = 0;
            foreach (var c in characters) if (c != null && Unlocks.IsUnlocked(c.displayName)) open++;
            if (charactersTitle != null) charactersTitle.text = L.T(string.Format(charactersTitleFormat, open, characters.Count));
            var font = infoText != null ? infoText.font : null;
            foreach (var c in characters)
            {
                if (c == null) continue;
                bool unlocked = Unlocks.IsUnlocked(c.displayName);
                var cell = new GameObject(c.displayName, typeof(RectTransform), typeof(Image), typeof(Button));
                cell.transform.SetParent(charactersGrid, false);
                var bg = cell.GetComponent<Image>();
                bg.color = !unlocked ? new Color(0.13f, 0.21f, 0.4f) : c.cardColor.a > 0f ? c.cardColor : new Color(0.85f, 0.8f, 0.7f);
                if (!unlocked && lockedSprite != null) { bg.sprite = lockedSprite; bg.color = Color.white; }

                var pic = new GameObject("Portre", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                pic.transform.SetParent(cell.transform, false);
                pic.sprite = c.normal; pic.preserveAspect = true; pic.raycastTarget = false;
                pic.enabled = unlocked && c.normal != null;
                var prt = pic.rectTransform; prt.anchorMin = new Vector2(0f, 0.2f); prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;

                var plate = new GameObject("Tabela", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                plate.transform.SetParent(cell.transform, false);
                plate.color = new Color(0.13f, 0.21f, 0.4f); plate.raycastTarget = false;
                var lrt = plate.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = new Vector2(1f, 0.2f); lrt.offsetMin = lrt.offsetMax = Vector2.zero;

                var label = new GameObject("Ad", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(plate.transform, false);
                if (font != null) label.font = font;
                label.text = unlocked ? c.displayName : "???"; label.color = Color.white; label.fontStyle = FontStyles.Bold;
                label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = 30;
                label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
                label.overflowMode = TextOverflowModes.Truncate;
                var trt = label.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(6, 2); trt.offsetMax = new Vector2(-6, -2);

                var ch = c; // dokununca karakter mırıldanır
                if (unlocked) cell.GetComponent<Button>().onClick.AddListener(() => { Sfx.PlayVoice(ch.displayName); Haptics.Light(); });
                else cell.GetComponent<Button>().onClick.AddListener(() => Sfx.Play("tik", 0.5f));
            }
        }
    
        // ════════ Defter · Eşyalar · Ayarlar · Dönem sonu (kodla kurulur, sahneye bir şey eklemeye gerek yok) ════════
        private GameObject modal;
        private int cardTotal = 90;
        private TMP_FontAsset Font => infoText != null ? infoText.font : null;

        public void SetCardTotal(int n) { if (n > 0) cardTotal = n; }

        private Transform CanvasRoot
        {
            get
            {
                var from = menuRoot != null ? menuRoot.transform : transform;
                var c = from.GetComponentInParent<Canvas>(true);
                return c != null ? c.rootCanvas.transform : from;
            }
        }

        private void CloseModal() { if (modal != null) Destroy(modal); modal = null; }

        private static void SetLabel(Button b, string text)
        {
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t != null) t.text = L.T(text);
            var g = b.targetGraphic; if (g != null) { var c = g.color; g.color = new Color(c.r, c.g, c.b, 1f); }
        }

        private int UnlockedCount()
        {
            int n = 0;
            if (characters != null) foreach (var c in characters) if (c != null && Unlocks.IsUnlocked(c.displayName)) n++;
            return n;
        }

        // ───── Defter ─────
        public void OpenDefter()
        {
            if (useWindow) { OpenWindow(Page.Defter); return; }
            if (defterPanel != null) { OpenDefterPanel(); return; }
            CloseModal();
            Sfx.Play("tik", 0.6f); Haptics.Light();
            var f = Font;
            var c = UiKit.Modal(CanvasRoot, "Defter", "Muhtarlık Defteri", f, out modal, null);

            // Hedefler
            int total = Progress.Goals.Length;
            UiKit.Line(c, $"Hedefler  {Progress.DoneCount}/{total}", f, 40, UiKit.Navy, FontStyles.Bold);
            UiKit.Bar(c, (float)Progress.DoneCount / total);
            foreach (var g in Progress.Active())
                UiKit.Line(c, $"<b>{g.title}</b>\n<size=85%>{g.text}</size>", f, 32, UiKit.Ink);
            var done = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(Progress.Goals, x => Progress.IsDone(x.id)));
            if (done.Count > 0)
            {
                var names = string.Join(", ", System.Linq.Enumerable.Select(done, x => x.title));
                UiKit.Line(c, $"<size=85%>Kazanılan lakaplar: {names}</size>", f, 30, UiKit.Faded);
            }
            UiKit.Space(c, 14);

            // Sonlar
            UiKit.Line(c, $"Sonlar  {Progress.EndingCount}/{Progress.EndingNames.Length}", f, 40, UiKit.Navy, FontStyles.Bold);
            UiKit.Bar(c, (float)Progress.EndingCount / Progress.EndingNames.Length);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Progress.EndingNames.Length; i++)
                sb.Append(i > 0 ? "\n" : "").Append(Progress.EndingSeen(i) ? Progress.EndingNames[i] : "???");
            UiKit.Line(c, sb.ToString(), f, 30, UiKit.Ink);
            UiKit.Space(c, 14);

            // Sakinler
            int all = characters != null ? characters.Count : 0;
            UiKit.Line(c, $"Sakinler  {UnlockedCount()}/{all}", f, 40, UiKit.Navy, FontStyles.Bold);
            UiKit.Bar(c, all > 0 ? (float)UnlockedCount() / all : 0f);
            UiKit.Btn(c, "Sakinleri gör", f, UiKit.Navy, Color.white, new Vector2(0f, 84f), OpenCharacters, 30f);
            UiKit.Space(c, 14);

            // Kartlar
            UiKit.Line(c, $"Keşfedilen kartlar  {Mathf.Min(Progress.CardCount, cardTotal)}/{cardTotal}", f, 40, UiKit.Navy, FontStyles.Bold);
            UiKit.Bar(c, (float)Progress.CardCount / cardTotal);
            UiKit.Space(c, 14);

            // Rekorlar
            UiKit.Line(c, "Rekorlar", f, 40, UiKit.Navy, FontStyles.Bold);
            int k = 0;
            foreach (var run in Progress.Records(4))
            {
                k++;
                string who = string.IsNullOrEmpty(run.title) ? run.name : L.T(run.title) + " " + run.name;
                UiKit.Line(c, $"{k}. {who}  <color=#00000080>{Progress.Weeks(run.weeks)}</color>", f, 30, UiKit.Ink);
            }
            if (k == 0) UiKit.Line(c, "Henüz biten dönem yok.", f, 30, UiKit.Faded);
        }

        private bool defterWired;

        private void OpenDefterPanel()
        {
            CloseModal();
            Sfx.Play("tik", 0.6f); Haptics.Light();
            if (!defterWired)
            {
                defterWired = true;
                if (defterClose != null) defterClose.onClick.AddListener(CloseDefter);
                if (defterRowButtons != null)
                {
                    if (defterRowButtons.Length > 0 && defterRowButtons[0] != null) defterRowButtons[0].onClick.AddListener(OpenGoalsList);
                    if (defterRowButtons.Length > 1 && defterRowButtons[1] != null) defterRowButtons[1].onClick.AddListener(OpenEndingsList);
                    if (defterRowButtons.Length > 2 && defterRowButtons[2] != null) defterRowButtons[2].onClick.AddListener(OpenCharacters);
                }
            }
            int goals = Progress.Goals.Length, ends = Progress.EndingNames.Length, all = characters != null ? characters.Count : 0;
            SetRow(0, $"Hedefler  <size=80%>{Progress.DoneCount}/{goals}</size>", (float)Progress.DoneCount / goals);
            SetRow(1, $"Sonlar  <size=80%>{Progress.EndingCount}/{ends}</size>", (float)Progress.EndingCount / ends);
            SetRow(2, $"Sakinler  <size=80%>{UnlockedCount()}/{all}</size>", all > 0 ? (float)UnlockedCount() / all : 0f);

            if (defterRecordsTitle != null) defterRecordsTitle.text = L.T("Rekorlar");
            var recs = new List<Progress.Run>(Progress.Records(4));
            if (defterRecords != null)
                for (int i = 0; i < defterRecords.Length; i++)
                {
                    if (defterRecords[i] == null) continue;
                    if (i < recs.Count)
                    {
                        var r = recs[i];
                        string who = string.IsNullOrEmpty(r.title) ? r.name : L.T(r.title) + " " + r.name;
                        defterRecords[i].text = L.T($"{who}  <size=80%><color=#22366699>{Progress.Weeks(r.weeks)}</color></size>");
                    }
                    else defterRecords[i].text = L.T("<color=#22366655>. . . . . . . . . . . .</color>");
                }
            int cards = Mathf.Min(Progress.CardCount, cardTotal);
            if (defterCardsText != null) defterCardsText.text = L.T($"{cards}/{cardTotal} kart keşfedildi");
            SetFill(defterCardsFill, (float)cards / cardTotal);

            defterPanel.SetActive(true);
            defterPanel.transform.SetAsLastSibling();
        }

        private void SetRow(int i, string text, float f)
        {
            if (defterRowTexts != null && i < defterRowTexts.Length && defterRowTexts[i] != null) defterRowTexts[i].text = L.T(text);
            if (defterRowFills != null && i < defterRowFills.Length) SetFill(defterRowFills[i], f);
        }

        private static void SetFill(RectTransform fill, float f)
        {
            if (fill == null) return;
            f = Mathf.Clamp01(f);
            fill.gameObject.SetActive(f > 0.001f);
            fill.anchorMax = new Vector2(f, fill.anchorMax.y);
        }

        public void CloseDefter() { if (defterPanel != null && defterPanel.activeSelf) { Sfx.Play("tik", 0.6f); defterPanel.SetActive(false); } }

        private void OpenGoalsList()
        {
            CloseModal();
            Sfx.Play("tik", 0.6f);
            var f = Font;
            var c = UiKit.Modal(CanvasRoot, "Hedefler", "Hedefler", f, out modal, null);
            foreach (var g in Progress.Goals)
            {
                bool done = Progress.IsDone(g.id);
                bool active = !done && System.Linq.Enumerable.Contains(Progress.Active(), g);
                string state = done ? "<color=#D9A02E>Tamam</color>" : active ? "Şu an açık" : "Kilitli";
                UiKit.Line(c, $"<b>{g.title}</b>  <size=75%>{state}</size>\n<size=85%>{(done || active ? g.text : "???")}</size>", f, 32, done || active ? UiKit.Ink : UiKit.Faded);
                UiKit.Space(c, 4);
            }
        }

        private void OpenEndingsList()
        {
            CloseModal();
            Sfx.Play("tik", 0.6f);
            var f = Font;
            var c = UiKit.Modal(CanvasRoot, "Sonlar", "Sonlar", f, out modal, null);
            for (int i = 0; i < Progress.EndingNames.Length; i++)
                UiKit.Line(c, Progress.EndingSeen(i) ? $"<b>{Progress.EndingNames[i]}</b>" : "???", f, 36, Progress.EndingSeen(i) ? UiKit.Ink : UiKit.Faded);
        }

        // ───── Eşyalar ─────
        public void OpenItems()
        {
            if (useWindow) { OpenWindow(Page.Esyalar); return; }
            CloseModal();
            Sfx.Play("tik", 0.6f); Haptics.Light();
            var f = Font;
            var c = UiKit.Modal(CanvasRoot, "Esyalar", "Eşyalar", f, out modal, null);
            UiKit.Line(c, "<size=85%>Eşyalar hedef bitirince ve yıllık gazetede gelir. Oyunda kartın altındaki simgeye dokunup kullanırsın.</size>", f, 30, UiKit.Faded);
            UiKit.Space(c, 8);
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType)))
            {
                int n = Inventory.Count(t);
                UiKit.Line(c, $"<b>{Inventory.Name(t)}</b>  <color=#D9A02E>x{n}</color>\n<size=85%>{Inventory.Description(t)}</size>", f, 32, n > 0 ? UiKit.Ink : UiKit.Faded);
                UiKit.Space(c, 6);
            }
        }

        // ───── Ayarlar ─────
        private void BuildSettings(Transform c)
        {
            var f = Font;
            foreach (Transform ch in c) Destroy(ch.gameObject);

            VolumeRow(c, "Efekt sesi", () => Sfx.MasterVolume, v => { Sfx.MasterVolume = v; Sfx.Play("tik", 0.8f); });
            VolumeRow(c, "Müzik", () => Music.UserVolume, v => Music.UserVolume = v);
            ToggleRow(c, "Bütün sesler", () => Sfx.Enabled, v => { Sfx.Enabled = v; Music.Refresh(); });
            ToggleRow(c, "Karakter sesleri", () => Sfx.VoiceEnabled, v => Sfx.VoiceEnabled = v);
            ToggleRow(c, "Titreşim", () => Haptics.Enabled, v => { Haptics.Enabled = v; if (v) Haptics.Medium(); });
            var lang = UiKit.HRow(c, 96);
            var l = UiKit.Txt(lang, "Dil", f, 36, UiKit.Ink, FontStyles.Bold);
            UiKit.Width(l, 280);
            UiKit.Btn(lang, L.LanguageName, f, UiKit.Navy, Color.white, new Vector2(300f, 84f), () => { var gm = FindFirstObjectByType<GameManager>(); if (gm == null || gm.InMenu) L.Switch(!L.En); }, 30f);
            UiKit.Space(c, 20);
            UiKit.Line(c, "<size=80%>Muhtar Bey: Mahalle Kararları · v" + Application.version + "</size>", f, 26, UiKit.Faded);
        }

        private void VolumeRow(Transform c, string label, System.Func<float> get, System.Action<float> set)
        {
            var f = Font;
            var row = UiKit.HRow(c, 96);
            var l = UiKit.Txt(row, label, f, 36, UiKit.Ink, FontStyles.Bold);
            UiKit.Width(l, 280);
            TextMeshProUGUI val = null;
            UiKit.Btn(row, "-", f, UiKit.Mustard, UiKit.Navy, new Vector2(84f, 84f), () => { set(Mathf.Round(get() * 10f - 1f) / 10f); val.text = Pct(get()); }, 44f);
            val = UiKit.Txt(row, Pct(get()), f, 36, UiKit.Navy, FontStyles.Bold, TextAlignmentOptions.Center);
            UiKit.Width(val, 120);
            UiKit.Btn(row, "+", f, UiKit.Mustard, UiKit.Navy, new Vector2(84f, 84f), () => { set(Mathf.Round(get() * 10f + 1f) / 10f); val.text = Pct(get()); }, 44f);
        }

        private void ToggleRow(Transform c, string label, System.Func<bool> get, System.Action<bool> set)
        {
            var f = Font;
            var row = UiKit.HRow(c, 96);
            var l = UiKit.Txt(row, label, f, 36, UiKit.Ink, FontStyles.Bold);
            UiKit.Width(l, 280);
            Button b = null;
            b = UiKit.Btn(row, get() ? "Açık" : "Kapalı", f, get() ? UiKit.Navy : UiKit.Faded, Color.white, new Vector2(300f, 84f), () =>
            {
                set(!get());
                b.GetComponentInChildren<TMP_Text>().text = get() ? "Açık" : "Kapalı";
                b.targetGraphic.color = get() ? UiKit.Navy : UiKit.Faded;
            }, 30f);
        }

        private static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";

        // ───── Dönem sonu: muhtarlar zaman çizgisi (Reigns'teki hanedan ekranı) ─────
        [Header("Dönem sonu ekranı")]
        [Tooltip("Arkada soluk duran resim (boşsa düz lacivert). Ör: menu_sahne")]
        [SerializeField] private Sprite runEndBackground;
        [SerializeField, Range(0f, 1f)] private float runEndBackgroundAlpha = 0.22f;
        [SerializeField] private int runEndShowLast = 3;

        public void ShowRunEnd(Progress.Run run, System.Action onDone)
        {
            CloseModal();
            var f = Font;
            float S = UiKit.S;
            var bg = UiKit.Img(CanvasRoot, "DonemSonu", UiKit.Navy);
            UiKit.Stretch(bg.rectTransform);
            modal = bg.gameObject;
            var group = bg.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f;
            if (runEndBackground != null)
            {
                var art = UiKit.Img(bg.transform, "Sahne", new Color(1f, 1f, 1f, runEndBackgroundAlpha));
                art.sprite = runEndBackground; art.preserveAspect = false; art.raycastTarget = false;
                UiKit.Stretch(art.rectTransform);
            }

            var col = UiKit.Rect(bg.transform, "Icerik");
            UiKit.Stretch(col, 70f, 120f + 160f * S, 70f, 120f);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 0f; v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;

            // Başlık + nasıl bitti
            var title = UiKit.Line(col, "Muhtarlık bitti", f, 76, UiKit.Mustard, FontStyles.Bold);
            title.alignment = TextAlignmentOptions.Center;
            if (run != null)
            {
                string end = run.ending >= 0 && run.ending < Progress.EndingNames.Length ? Progress.EndingNames[run.ending] : "";
                var sub = UiKit.Line(col, $"{end}{(end != "" ? " · " : "")}{Progress.Weeks(run.weeks)}", f, 34, new Color(1f, 1f, 1f, 0.8f));
                sub.alignment = TextAlignmentOptions.Center;
            }
            UiKit.Space(col, 50);

            // Zaman çizgisi: eski muhtarlar soluk, biten dönem krem kartta, en altta yeni muhtar
            var runs = Progress.Runs;
            int from = Mathf.Max(0, runs.Count - runEndShowLast);
            for (int i = from; i < runs.Count; i++)
            {
                var r = runs[i];
                bool cur = i == runs.Count - 1;
                string who = string.IsNullOrEmpty(r.title) ? r.name : L.T(r.title) + " " + r.name;
                string end = r.ending >= 0 && r.ending < Progress.EndingNames.Length ? Progress.EndingNames[r.ending] : "";
                string extra = null;
                if (cur && Progress.DoneThisRun.Count > 0)
                    extra = "Kazandığı lakaplar: " + string.Join(", ", System.Linq.Enumerable.Select(Progress.DoneThisRun, id => Progress.Find(id)?.title));
                TimelineEntry(col, $"{r.no}. dönem · {Progress.Weeks(r.weeks)}", who, cur ? null : end, extra, cur ? 2 : 1, i == from, false);
            }
            TimelineEntry(col, $"{Progress.CurrentNo}. dönem", Progress.NextName, null, "Mazbatasını bekliyor", 0, runs.Count == 0, true);

            var btn = UiKit.Btn(bg.transform, "Yeni dönem", f, UiKit.Mustard, UiKit.Navy, new Vector2(460f, 104f), () =>
            {
                Haptics.Light();
                CloseModal();
                onDone?.Invoke();
            }, 40f);
            var br = (RectTransform)btn.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f); br.anchoredPosition = new Vector2(0f, 120f + 60f * S);

            bg.transform.SetAsLastSibling();
            Sfx.Play("gazete", 0.6f, 0f);
            StartCoroutine(UiKit.FadeIn(group, 0.5f));
        }

        /// <summary>Zaman çizgisinde bir satır. kind: 0 sıradaki muhtar, 1 eski muhtar, 2 biten dönem (vurgulu).</summary>
        private void TimelineEntry(Transform parent, string top, string name, string bottom, string extra, int kind, bool first, bool last)
        {
            var f = Font;
            float S = UiKit.S;
            bool cur = kind == 2;
            var row = UiKit.Rect(parent, "Donem");
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 22f * S; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;

            // Sol: dikey çizgi + elmas nokta
            var rail = UiKit.Rect(row, "Ray");
            UiKit.Width(rail, 44);
            var line = UiKit.Img(rail, "Cizgi", new Color(UiKit.Mustard.r, UiKit.Mustard.g, UiKit.Mustard.b, 0.55f));
            var lr = line.rectTransform;
            lr.anchorMin = new Vector2(0.5f, last ? 0.5f : 0f); lr.anchorMax = new Vector2(0.5f, first ? 0.5f : 1f);
            lr.sizeDelta = new Vector2(5f * S, 0f); lr.anchoredPosition = Vector2.zero;
            if (first && last) line.enabled = false;
            var dot = UiKit.Img(rail, "Nokta", kind == 1 ? new Color(1f, 1f, 1f, 0.5f) : UiKit.Mustard);
            var dr = dot.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f);
            dr.sizeDelta = Vector2.one * (cur ? 30f : 20f) * S; dr.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // Sağ: yazılar (biten dönem krem kartta)
            var box = UiKit.Img(row, "Kutu", cur ? UiKit.Cream : new Color(0f, 0f, 0f, 0f));
            box.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var bv = box.gameObject.AddComponent<VerticalLayoutGroup>();
            int pad = Mathf.RoundToInt((cur ? 22f : 12f) * S);
            bv.padding = new RectOffset(cur ? pad : 0, pad, pad, pad); bv.spacing = 4f * S;
            bv.childControlWidth = true; bv.childControlHeight = true; bv.childForceExpandWidth = true; bv.childForceExpandHeight = false;
            if (cur) { var o = box.gameObject.AddComponent<Outline>(); o.effectColor = UiKit.Mustard; o.effectDistance = new Vector2(5f, -5f); }

            Color main = cur ? UiKit.Navy : kind == 0 ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            Color soft = cur ? UiKit.Faded : new Color(1f, 1f, 1f, kind == 0 ? 0.7f : 0.4f);
            UiKit.Line(box.transform, top, f, 26, soft);
            UiKit.Line(box.transform, name, f, cur ? 46 : 38, main, FontStyles.Bold);
            if (!string.IsNullOrEmpty(bottom)) UiKit.Line(box.transform, bottom, f, 26, soft);
            if (!string.IsNullOrEmpty(extra)) UiKit.Line(box.transform, extra, f, 28, cur ? new Color(0.72f, 0.48f, 0.08f) : UiKit.Mustard, FontStyles.Bold);
        }
}
}
