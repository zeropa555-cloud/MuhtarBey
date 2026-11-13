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

    public class MainMenu : MonoBehaviour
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
            if (y > 0 && w > 0) return $"{y} yıl {w} hafta";
            if (y > 0) return $"{y} yıl";
            return $"{w} hafta";
        }

        private IReadOnlyList<CharacterData> characters;
        private bool galleryBuilt;
        private TMP_Text endingsLabel;

        private void Awake()
        {
            if (charactersButton != null) charactersButton.onClick.AddListener(OpenCharacters);
            if (endingsButton != null)
            {
                endingsButton.onClick.AddListener(() => { Sfx.Play("tik", 0.6f); Haptics.Light(); });
                endingsLabel = endingsButton.GetComponentInChildren<TMP_Text>(true);
                if (endingsLabel != null) endingsLabel.text = endingsSoon;
                var g = endingsButton.targetGraphic; if (g != null) g.color = new Color(g.color.r, g.color.g, g.color.b, 0.45f);
            }
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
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
                if (splashLine != null) splashLine.text = lines[i];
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
            if (infoText != null)
                infoText.text = Runs > 0 ? string.Format(infoFormat, Runs + 1, FormatWeeks(BestWeeks)) : firstInfo;
        }

        public void Hide()
        {
            IsOpen = false;
            if (menuRoot != null) menuRoot.SetActive(false);
            if (hideDuringMenu != null) foreach (var g in hideDuringMenu) if (g != null) g.SetActive(true);
            CloseSettings(); CloseCharacters();
        }

        // ───── Ayarlar ─────
        public void OpenSettings()
        {
            if (settingsPanel == null) return;
            Sfx.Play("tik", 0.6f);
            settingsPanel.SetActive(true);
            RefreshSettings();
        }

        public void CloseSettings() { if (settingsPanel != null && settingsPanel.activeSelf) settingsPanel.SetActive(false); }

        private void RefreshSettings()
        {
            if (soundLabel != null) soundLabel.text = Sfx.Enabled ? "Ses: Açık" : "Ses: Kapalı";
            if (vibrationLabel != null) vibrationLabel.text = Haptics.Enabled ? "Titreşim: Açık" : "Titreşim: Kapalı";
        }

        // ───── Karakterler ─────
        public void OpenCharacters()
        {
            if (charactersPanel == null) return;
            Sfx.Play("tik", 0.6f);
            BuildGallery(); // her açılışta: yeni tanışılanlar görünsün
            charactersPanel.SetActive(true);
        }

        public void CloseCharacters() { if (charactersPanel != null && charactersPanel.activeSelf) charactersPanel.SetActive(false); }

        private void BuildGallery()
        {
            galleryBuilt = true;
            if (charactersGrid == null || characters == null) return;
            for (int i = charactersGrid.childCount - 1; i >= 0; i--) Destroy(charactersGrid.GetChild(i).gameObject);
            int open = 0;
            foreach (var c in characters) if (c != null && Unlocks.IsUnlocked(c.displayName)) open++;
            if (charactersTitle != null) charactersTitle.text = string.Format(charactersTitleFormat, open, characters.Count);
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
    }
}
