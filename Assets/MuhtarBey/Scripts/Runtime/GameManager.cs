// ============================================================================
// Muhtar Bey: Mahalle Kararları · GameManager.cs
// Mekanik: Oyunun kalbi: 4 gösterge (Halk, Kasa, Belediye, Huzur), hafta sayacı, kart seçimi,
//          zincir kartlar, eşya kullanımı, geri alma ve oyun sonu.
// Neden:   Tüm kuralları tek yerde toplamak için. Kartlar veri dosyası olduğundan yeni içerik
//          eklerken bu dosyaya dokunmak gerekmiyor.
// ============================================================================

using System.Collections.Generic;
using MuhtarBey.UI;
using TMPro;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Oyunun kuralları: 4 gösterge, hafta sayacı, kart seçimi, zincir kartlar ve oyun sonu.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private CardDeck deck;
        [SerializeField] private SwipeController swipe;
        [SerializeField] private CardView cardView;
        [SerializeField] private StatView[] statViews;
        [SerializeField] private TMP_Text weekText;
        [SerializeField] private GameOverView gameOver;

        [Header("Denge")]
        [Range(10, 90)] [SerializeField] private int startValue = 50;
        [SerializeField] private int weeksPerYear = 52;
        [Tooltip("Açıkken her kart bir kez çıkar, deste bitince karılıp baştan başlar. Kapalıyken tamamen rastgele.")]
        [SerializeField] private bool drawFromDeck = true;

        [Header("Sonuç kartı")]
        [SerializeField] private string resultTitle = "Mahalleden haber";
        [SerializeField] private string resultContinueText = "Devam";
        [Tooltip("Karardan sonra sonuç kartının çıkma ihtimali. 1 = her seferinde.")]
        [Range(0f, 1f)] [SerializeField] private float resultChance = 0.5f;
        [Tooltip("Mahalle Grubu mesaj balonu. Varsa sonuç oyunu durdurmadan mesaj olarak iner; yoksa eski sonuç kartı çıkar.")]
        [SerializeField] private NewsToast newsToast;
        [Tooltip("Yıl sonu gazetesi. Varsa her yılın sonunda o yılın haberlerinden 3'ü manşet olur.")]
        [SerializeField] private YearNewspaper newspaper;
        [Tooltip("Göstergelerin altındaki eşya çubuğu.")]
        [SerializeField] private ItemBar itemBar;

        [Header("Ana menü")]
        [SerializeField] private MainMenu mainMenu;
        [SerializeField] private Sprite menuScene;
        [SerializeField] private Color menuCardColor = new Color(0.25f, 0.3f, 0.45f);
        [SerializeField] private string menuName = "Muhtarlık";
        [Tooltip("Menü kartında konuşan karakter (boşsa Menu Scene resmi gösterilir)")]
        [SerializeField] private string menuSpeaker = "Hanım";
        [SerializeField] private string menuText = "Mahalle seni bekliyor muhtarım. Çay demlendi, kapı açık.";
        [SerializeField] private string menuYes = "Göreve başla";
        [SerializeField] private string menuNo = "Ayarlar";

        [Header("İlk açılış (Reigns gibi: menüsüz, direkt oyuna girer)")]
        [SerializeField] private string introSpeaker = "Hanım";
        [SerializeField] private string[] introTexts =
        {
            "Seçimi kazandın ha? Muhtar Bey oldun yani. Hayırlı olsun bey.",
            "Bak, bu mahalleyi dört şey ayakta tutar: halk, kasa, belediye, huzur.",
            "Biri sıfıra düşerse muhtarlık biter. Ama biri tavana vurursa, o zaman bambaşka kapılar açılır bey.",
            "Kartı sağa ya da sola kaydır, karar senin. Yalnız akşam yemeğine geç kalma.",
        };
        [SerializeField] private string[] introYes = { "Sağ ol hanım", "Anladım", "Ne kapısı hanım?", "Söz hanım" };
        [SerializeField] private string[] introNo = { "Daha inanamadım", "Dördü de mi?", "Bana muhtarlık yeter", "Bakarız" };
        [SerializeField] private string introEndText = "Muhtarlığın kapısı açılıyor. Mahallede ilk gün başlıyor.";
        [SerializeField] private string introEndAnswer = "Göreve başla";
        [SerializeField] private string firstTip = "Yavaş kaydır bey. Üstteki noktalar hangi göstergenin değişeceğini gösterir.";

        [Header("Eşyalar")]
        [SerializeField] private int gossipCards = 3;
        [SerializeField] private int pollCards = 5;
        [SerializeField] private int nazarRestore = 15;
        [Tooltip("Bir dönemde en fazla kaç Nazar boncuğu devreye girer (eşyalar dönemler arası birikiyor)")]
        [SerializeField] private int nazarPerRun = 1;
        private int nazarUsedThisRun;

        [Header("Oyun sonu kartları (Reigns tarzı, yazı ekranı yerine)")]
        [Tooltip("Sıra: Halk, Kasa, Belediye, Huzur. Karakterin kartta görünen adı.")]
        [SerializeField] private string[] endingSpeakers = { "Hasan Abi", "Bakkal Cemil", "Serkan Bey", "Kapıcı Rasim" };
        [TextArea(2, 4)]
        [SerializeField] private string[] endingTexts =
        {
            "Abi sandıktan çıkmadın. Kahvede herkes yeni muhtara çay ısmarlıyor. Tavla masan hazır, gel.",
            "Muhtarım kasada tek kuruş kalmadı. Muhtarlığa kilit vurdular, anahtarı da bana bıraktılar.",
            "Üstten emir geldi, görevden alındınız. Yerinize belediyenin adamı geçiyor. Acil!",
            "Muhtarım aramızda kalsın, mahalle akşam haberlerinde. Kamera kapının önünde bekliyor."
        };
        [SerializeField] private string[] endingAnswers = { "Zar at", "Peki Cemil", "Peki efendim", "Çay koy Rasim" };
        [Tooltip("Her sonun sahne görseli (portre yerine). Sıra: Halk, Kasa, Belediye, Huzur. Boşsa karakterin kızgın portresi.")]
        [SerializeField] private Sprite[] endingScenes = new Sprite[4];
        [SerializeField] private Color[] endingColors =
        {
            new Color32(0x27, 0x51, 0x33, 255), new Color32(0xF1, 0xB2, 0x0D, 255),
            new Color32(0x18, 0x28, 0x51, 255), new Color32(0x42, 0x2C, 0x4C, 255)
        };
        [SerializeField] private string summarySpeaker = "Hanım";
        [Tooltip("{0} yerine görev süresi yazılır.")]
        [TextArea(2, 3)]
        [SerializeField] private string summaryText = "Eh, {0} muhtarlık yaptın. Yemek soğuyor, gel artık. Yarın yine seçim var, kim bilir.";
        [SerializeField] private string restartAnswer = "Yeniden başla";

        [Header("Gösterge 100: Abartma / Fırsat kartları")]
        [Tooltip("Bu evrede bu kadar hafta dolmadan 100'e ulaşılırsa Abartma, dolduysa Fırsat kartı gelir (78 = 1,5 yıl). Simülasyon: 104'te oyuncuların ~%11'i, 78'de ~%29'u Fırsat'ı görüyor.")]
        [SerializeField] private int weeksForOpportunity = 78;
        [SerializeField] private int afterExaggeration = 80;
        [SerializeField] private int afterRefusal = 70;
        [Tooltip("Sıra: Halk, Kasa, Belediye, Huzur.")]
        [SerializeField] private string[] specialSpeakers = { "Hasan Abi", "Bakkal Cemil", "Serkan Bey", "İmam Efendi" };
        [TextArea(2, 4)]
        [SerializeField] private string[] exaggerationTexts =
        {
            "Abi seni o kadar seviyorlar ki kahvede adına tavla turnuvası açıldı. Kimse işe gitmiyor, esnaf söyleniyor.",
            "Muhtarım kasa o kadar dolu ki millet 'bu para nereden' diye konuşuyor. Vergi müfettişi de sordu.",
            "Muhtar Bey, belediye sizi o kadar beğendi ki her toplantıya çağırıyor. Mahalleye vakit kalmadı, şikâyet var.",
            "Muhtar Bey, mahalle o kadar sakin ki gençler 'burada hiçbir şey olmuyor' deyip başka semte taşınıyor."
        };
        [SerializeField] private string[] exaggerationAnswers = { "Turnuvayı kapat", "Biraz harcayalım", "Toplantıyı azalt", "Biraz şenlendirelim" };
        [TextArea(2, 4)]
        [SerializeField] private string[] opportunityTexts =
        {
            "Abi mahalle senden başkasını istemiyor. Belediye başkanlığına aday ol, kahve arkanda!",
            "Muhtarım bu kasayla belediyeye bile yetersin. Aday ol, esnaf seni destekler!",
            "Muhtar Bey, üstten haber var: sizi başkan adayı görmek istiyorlar. Acil cevap lazım!",
            "Muhtar Bey, bu huzuru bütün ilçe istiyor. Hayırlısıyla, başkanlığa aday olsanız?"
        };
        [SerializeField] private string[] opportunityYes = { "Aday olurum", "Olurum Cemil", "Adayım", "Hayırlısı, olurum" };
        [SerializeField] private string[] opportunityNo = { "Muhtarlık yeter", "Kasada kalsın", "Mahallemde kalırım", "Burada huzurluyum" };
        [Tooltip("Sonraki evrenin kartları henüz yoksa (MVP) gösterilen kart.")]
        [SerializeField] private string comingSoonSpeaker = "Serkan Bey";
        [TextArea(2, 4)]
        [SerializeField] private string comingSoonText = "Tebrikler Başkanım! Belediye binası sizi bekliyor. Makam odası daha boyanıyor, yakında açılıyor.";
        [SerializeField] private string comingSoonAnswer = "Yakında görüşürüz";

        [Header("Kaydırma ipucu (alt köşeler)")]
        [Tooltip("Boş bırakılırsa sahnede HintLeft / HintRight adlı yazılar bulunur.")]
        [SerializeField] private TMP_Text hintLeft;
        [SerializeField] private TMP_Text hintRight;
        [SerializeField] private string hintLeftText = "← kaydır";
        [SerializeField] private string hintRightText = "kaydır →";
        [Tooltip("İpucu sadece oyunun ilk kartında görünür, ilk kaydırmadan sonra kaybolur.")]
        [SerializeField] private bool hideHintAfterFirstSwipe = true;

        private readonly int[] values = new int[4];
        private readonly List<(CardData card, int dueWeek)> pending = new List<(CardData, int)>();
        private readonly HashSet<CardData> used = new HashSet<CardData>();
        private readonly HashSet<CardData> seenThisRound = new HashSet<CardData>();
        private readonly List<YearNewspaper.Item> yearNews = new List<YearNewspaper.Item>();
        private readonly List<(string text, int dueWeek, string answer, int weeksAgo, string who, List<StatEffect> fx)> pendingNews =
            new List<(string, int, string, int, string, List<StatEffect>)>();
        private int week;
        private Evre evre = Evre.Muhtar;
        private CardData current;
        private bool showingResult;
        private int lastMoodDir;
        private bool inMenu;
        /// <summary>Ana menüde mi (dil değiştirmek sadece menüdeyken sahneyi yeniden açar).</summary>
        public bool InMenu => inMenu;
        private int introStep; // 0 yok, 1..n tanıtım kartları
        private bool giftCard; // eşyayı anlatan kart ekranda
        private bool showFirstTip;
        private const string IntroKey = "MuhtarBey.GirisTamam";
        private int endingStep; // 0 oyun sürüyor, 1 son kartı, 2 özet kartı
        private int specialStep; // 0 yok, 1 abartma, 2 fırsat, 3 "yakında" kartı
        private int specialStat;
        private int evreStartWeek;
        private int peekLeft, pollLeft;

        private class Snapshot
        {
            public int[] values; public int week; public CardData card; public bool wasUsed;
            public List<(CardData, int)> pending; public int peek, poll;
        }
        private Snapshot snap;

        public int GetValue(Stat stat) => values[(int)stat];
        public int Week => week;

        private void OnEnable()
        {
            if (swipe == null) return;
            swipe.PreviewChanged += OnPreview;
            swipe.Decided += OnDecided;
        }

        private void OnDisable()
        {
            if (swipe == null) return;
            swipe.PreviewChanged -= OnPreview;
            swipe.Decided -= OnDecided;
        }

        private void Start()
        {
            if (newsToast == null) newsToast = FindFirstObjectByType<NewsToast>(FindObjectsInactive.Include);
            if (newspaper == null) newspaper = FindFirstObjectByType<YearNewspaper>(FindObjectsInactive.Include);
            if (itemBar == null) itemBar = FindFirstObjectByType<ItemBar>(FindObjectsInactive.Include);
            if (itemBar != null) itemBar.Clicked += UseItem;
            if (mainMenu == null) mainMenu = FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (mainMenu != null)
            {
                mainMenu.SetCharacters(AllCharacters());
                // Reigns gibi: ilk dönem bitene kadar menü yok, oyun direkt açılır
                if (PlayerPrefs.GetInt(IntroKey, 0) == 0) { mainMenu.Hide(); StartIntro(); }
                else if (MainMenu.Runs == 0) { mainMenu.Hide(); NewGame(); }
                else ShowMenu();
                // Açılışta ses yok; oyuncu dokunup yükleme bitince kart dönerek gelir, karakter konuşur
                mainMenu.PlaySplash(() =>
                {
                    if (swipe != null) swipe.PlayEnter();
                    if (inMenu) Music.Menu(); else Music.Game(); // tema yükleme bitince başlar
                    if (introStep > 0 && introStep <= introTexts.Length)
                    {
                        var who = FindCharacter(introSpeaker);
                        if (who != null) Sfx.PlayVoice(who.displayName);
                    }
                    else if (!inMenu && current != null && current.character != null) Sfx.PlayVoice(current.character.displayName);
                    Sfx.Play("kart_gel", 0.5f, 0.1f);
                });
            }
            else NewGame();
        }

        public void NewGame()
        {
            if (mainMenu == null || mainMenu.SplashDone) Music.Game(); // açılış sürerken müzik başlamasın
            for (int i = 0; i < values.Length; i++) values[i] = startValue;
            week = 0;
            evre = Evre.Muhtar;
            pending.Clear();
            used.Clear();
            seenThisRound.Clear();
            pendingNews.Clear();
            yearNews.Clear();
            if (newsToast != null) newsToast.Clear();
            Progress.EnsureRun(); // bu dönemin muhtarına ad
            if (mainMenu != null && deck != null) mainMenu.SetCardTotal(deck.cards.Count);
            if (mainMenu != null) mainMenu.SetEndingScenes(endingScenes);
            lastEnding = -1;
            nazarUsedThisRun = 0;
            current = null;
            showingResult = false;
            endingStep = 0;
            specialStep = 0;
            evreStartWeek = 0;
            peekLeft = pollLeft = 0;
            snap = null;
            if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowPercent(false);

            SetupHint();
            if (gameOver != null) gameOver.Hide();
            if (swipe != null) swipe.InputEnabled = true;

            RefreshStats(false);
            OnPreview(0);
            ShowNext();
        }

        // Kart sürüklenirken: o yöndeki cevabın değiştireceği göstergelerde nokta yanar (yönü gösterilmez).
        private void OnPreview(int dir)
        {
            if (inMenu || introStep > 0 || giftCard) return;
            if (endingStep > 0 || specialStep > 0)
            {
                if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowChangeHint(false);
                return;
            }
            // Kart sürüklenirken mesaj saydamlaşsın, göstergeler görünsün (mesaj kaybolmaz)
            if (newsToast != null) newsToast.SetDimmed(dir != 0);

            // Karakterin tepki sesi: yön değişince bir kez (neşeli / kızgın)
            if (dir != lastMoodDir)
            {
                if (dir != 0 && !showingResult && current != null && current.character != null)
                    Sfx.PlayMood(current.character.displayName, dir);
                lastMoodDir = dir;
            }

            // Karakter tepkisi: sağa (evet) sürüklenince mutlu, sola (hayır) kızgın.
            if (cardView != null && !showingResult && current != null && current.character != null)
                cardView.SetMood(dir, current.character.GetPortrait(dir),
                    dir > 0 ? current.character.happyMouth : current.character.angryMouth,
                    dir < 0 ? current.character.angryBlink
                        : dir > 0 ? current.character.happyBlink : current.character.blink);

            if (statViews == null) return;
            foreach (var view in statViews)
            {
                if (view == null) continue;
                bool on = !showingResult && dir != 0 && current != null && current.Affects(view.Stat, dir > 0);
                int sign = on && peekLeft > 0 ? System.Math.Sign(EffectSum(current.GetAnswer(dir > 0), view.Stat)) : 0;
                view.ShowChangeHint(on, sign);
            }
        }

        private void OnDecided(bool yes)
        {
            if (introStep > 0) { AdvanceIntro(); return; }
            if (giftCard) { giftCard = false; ContinueAfterDecision(); return; }
            if (inMenu)
            {
                if (yes) { inMenu = false; mainMenu.Hide(); Sfx.Play("kapi", 0.9f, 0f); Haptics.Light(); NewGame(); }
                else { Sfx.Play("kart_at", 0.8f, 0.08f); ShowMenu(); mainMenu.OpenSettings(); }
                return;
            }
            if (specialStep > 0) { ResolveSpecial(yes); return; }
            if (endingStep == 1) { ShowSummaryCard(); return; }
            if (endingStep == 2)
            {
                endingStep = 0;
                MainMenu.RecordRun(week);
                Progress.EndRun(week, lastEnding);
                // Reigns gibi: ayrı bir ekran yok, menüdeki zaman çizgisi biten dönemi kayarak gösterir
                if (mainMenu != null) ShowMenu(); else NewGame();
                return;
            }
            if (current == null) return;

            // Sonuç kartı okundu: hangi yöne atılırsa atılsın sıradaki karta geç
            if (showingResult)
            {
                showingResult = false;
                ShowNext();
                return;
            }

            if (hideHintAfterFirstSwipe) SetHintVisible(false);

            snap = new Snapshot
            {
                values = (int[])values.Clone(), week = week, card = current, wasUsed = used.Contains(current),
                pending = new List<(CardData, int)>(pending), peek = peekLeft, poll = pollLeft
            };
            Answer answer = current.GetAnswer(yes);
            Sfx.Play("kart_at", 0.8f, 0.08f);
            Haptics.Light();
            bool anyUp = false, anyDown = false;
            foreach (var effect in answer.effects)
            {
                if (effect.amount > 0) anyUp = true; else if (effect.amount < 0) anyDown = true;
                int i = (int)effect.stat;
                values[i] = Mathf.Clamp(values[i] + effect.amount, 0, 100);
                // Not: 100'e ulaşınca fırsat / abartma kartları evre sisteminde eklenecek.
            }

            if (answer.unlocks != null) pending.Add((answer.unlocks, week + answer.unlockAfterWeeks));
            if (current.oneTime) used.Add(current);
            var goalFromCard = Progress.OnAnswer(Progress.CardNumber(current), yes);

            week++;
            if (peekLeft > 0) peekLeft--;
            if (pollLeft > 0 && --pollLeft == 0 && statViews != null)
                foreach (var v in statViews) if (v != null) v.ShowPercent(false);
            TryNazar();
            RefreshStats(true);
            if (showFirstTip && newsToast != null)
            {
                showFirstTip = false;
                var h = FindCharacter(introSpeaker);
                newsToast.Show(h != null ? h.displayName : introSpeaker, firstTip, h != null ? h.normal : null);
            }
            if (anyUp) Sfx.Play("artti", 0.55f);
            if (anyDown) Sfx.Play("azaldi", 0.55f);
            OnPreview(0);

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] <= 0)
                {
                    GameOver((Stat)i);
                    return;
                }
            }
            GoalDone(goalFromCard ?? Progress.OnState(values, week));

            if (!string.IsNullOrWhiteSpace(answer.result) && UnityEngine.Random.value < resultChance)
            {
                if (newsToast != null)
                {
                    // Mahalle Grubu: oyunu durdurmaz, yeni kart gelirken mesaj iner
                    if (answer.resultAfterWeeks > 0)
                        pendingNews.Add((answer.result, week + answer.resultAfterWeeks, answer.text, answer.resultAfterWeeks,
                            current.character != null ? current.character.displayName : null, answer.effects));
                    else
                        ShowNews(answer.result, null, answer.headline, answer.effects);
                }
                else
                {
                    ShowResult(answer.result);
                    return;
                }
            }

            // Yıl bitti: gazete
            if (newspaper != null && week % weeksPerYear == 0 && yearNews.Count > 0)
            {
                if (swipe != null) swipe.InputEnabled = false;
                Sfx.Play("gazete", 0.9f, 0f);
                var gift = Inventory.AddRandom(); // yıl ödülü: rastgele bir eşya
                Haptics.Medium();
                newspaper.Show(week / weeksPerYear, PickHeadlines(), () =>
                {
                    if (swipe != null) swipe.InputEnabled = true;
                    if (itemBar != null) itemBar.Pulse(gift);
                    if (ShowGiftCard(gift)) return; // ilk kez: veren karakter kartla anlatır
                    if (newsToast != null)
                    {
                        var g = FindCharacter(GiftGiver(gift));
                        newsToast.Show(g != null ? g.displayName : GiftGiver(gift),
                            $"Yine {Inventory.Name(gift)} getirdim! Alttaki çubukta duruyor.", g != null ? g.normal : null);
                    }
                    ContinueAfterDecision();
                });
                yearNews.Clear();
                return;
            }

            ContinueAfterDecision();
        }

        // ───── Gösterge 100: Abartma (erken) / Fırsat (1,5 yıl dolunca) ─────
        private void ContinueAfterDecision()
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] < 100) continue;
                bool early = week - evreStartWeek < weeksForOpportunity;
                if (ShowSpecial(early ? 1 : 2, i)) return;
            }
            ShowNext();
        }

        private bool ShowSpecial(int step, int stat)
        {
            CharacterData who = stat < specialSpeakers.Length ? FindCharacter(specialSpeakers[stat]) : null;
            if (who == null || cardView == null) return false;
            specialStep = step;
            specialStat = stat;
            if (step == 1)
                ShowEndingCard(who, Pick(exaggerationTexts, stat), Pick(exaggerationAnswers, stat), 1);
            else
            {
                ShowEndingCard(who, Pick(opportunityTexts, stat), Pick(opportunityNo, stat), 1);
                if (swipe != null) swipe.SetAnswers(Pick(opportunityYes, stat), Pick(opportunityNo, stat));
                Sfx.Play("gazete", 0.6f, 0f);
                Haptics.Medium();
            }
            if (weekText != null)
                weekText.text = L.T(WeekLine());
            return true;
        }

        private static string Pick(string[] arr, int i) => arr != null && i < arr.Length ? arr[i] : "";

        private void ResolveSpecial(bool yes)
        {
            int step = specialStep;
            specialStep = 0;
            if (step == 3) { ShowSummaryCard(); return; } // MVP sonu: Hanım'ın özet kartı, sonra yeni oyun

            if (step == 2 && yes)
            {
                GoalDone(Progress.OnOpportunity());
                lastEnding = 4; Progress.SeenEnding(4); // "Belediye başkanı oldu" sonu
                Evre next = evre + 1;
                bool hasCards = false;
                if (deck != null) foreach (var c in deck.cards) if (c != null && c.evre == next) { hasCards = true; break; }
                if (!hasCards)
                {
                    CharacterData who = FindCharacter(comingSoonSpeaker);
                    if (who != null)
                    {
                        specialStep = 3;
                        Sfx.Play("artti", 0.8f, 0f);
                        ShowEndingCard(who, comingSoonText, comingSoonAnswer, 1);
                        return;
                    }
                    ShowSummaryCard();
                    return;
                }
                evre = next;
                evreStartWeek = week;
                for (int i = 0; i < values.Length; i++) values[i] = startValue; // yeni evrede göstergeler baştan
                seenThisRound.Clear();
                RefreshStats(true);
                ShowNext();
                return;
            }

            // Abartma ya da fırsatı reddetme: gösterge aşağı iner, oyun sürer
            values[specialStat] = step == 1 ? afterExaggeration : afterRefusal;
            RefreshStats(true);
            Sfx.Play("azaldi", 0.55f);
            ContinueAfterDecision();
        }

        // Önce manşeti yazılmış haberler, sonra rastgele; en fazla 3
        private List<YearNewspaper.Item> PickHeadlines()
        {
            var withHead = new List<YearNewspaper.Item>();
            var rest = new List<YearNewspaper.Item>();
            foreach (var n in yearNews) (string.IsNullOrWhiteSpace(n.headline) ? rest : withHead).Add(n);
            Shuffle(withHead); Shuffle(rest);
            withHead.AddRange(rest);
            if (withHead.Count > 3) withHead.RemoveRange(3, withHead.Count - 3);
            return withHead;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void ShowResult(string text)
        {
            showingResult = true;
            if (cardView != null)
                cardView.ShowResult(resultTitle, text, null, null); // sonuç kartında karakter yok; ileride mahalle panosu / gazete tasarımı
            if (swipe != null) swipe.SetAnswers(resultContinueText, resultContinueText);
        }

        private void ShowNext()
        {
            current = PickNext();
            if (current == null)
            {
                Debug.LogError("[Muhtar Bey] Çıkacak kart yok. Muhtar Bey > Kartlar > Desteyi Güncelle'yi çalıştır.");
                return;
            }
            seenThisRound.Add(current);
            DisplayCurrent();

            // Zamanı gelen gecikmeli haberler
            for (int i = pendingNews.Count - 1; i >= 0; i--)
            {
                if (pendingNews[i].dueWeek > week) continue;
                var n = pendingNews[i];
                pendingNews.RemoveAt(i);
                string reminder;
                if (L.En)
                {
                    string ago = n.weeksAgo == 1 ? "1 week ago" : $"{n.weeksAgo} weeks ago";
                    reminder = string.IsNullOrEmpty(n.who) ? $"{ago} you said \"{L.T(n.answer)}\"" : $"{ago} you told {n.who} \"{L.T(n.answer)}\"";
                }
                else
                {
                    string to = string.IsNullOrEmpty(n.who) ? "" : $"{n.who}'{Datif(n.who)} ";
                    reminder = $"{n.weeksAgo} hafta önce: {to}\"{n.answer}\" dedin";
                }
                ShowNews(n.text, reminder, null, n.fx);
            }
        }

        private void DisplayCurrent()
        {
            lastMoodDir = 0;
            Sfx.Play("kart_gel", 0.5f, 0.1f);

            CharacterData character = current.character;
            if (character != null) Unlocks.Unlock(character.displayName); // galeride açılır
            if (cardView != null)
                cardView.Show(character != null ? character.displayName : "?", current.text,
                    character != null ? character.GetPortrait(0) : null,
                    character != null ? character.blink : null,
                    character != null ? character.idleGlance : null);
            if (cardView != null && character != null) cardView.SetCardColor(character.cardColor);
            if (character != null) Sfx.PlayVoice(character.displayName);
            if (swipe != null) swipe.SetAnswers(current.yes.text, current.no.text);

            if (weekText != null)
                weekText.text = L.T(WeekLine());
        }

        // ───── Eşyalar ─────
        private static int EffectSum(Answer a, Stat s)
        {
            int sum = 0;
            if (a?.effects == null) return 0;
            foreach (var e in a.effects) if (e.stat == s) sum += e.amount;
            return sum;
        }

        /// <summary>Nazar boncuğu: bir gösterge 0'a düşerse kendiliğinden bir kez kurtarır.</summary>
        private void TryNazar()
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] > 0 || Inventory.Count(ItemType.Nazar) <= 0 || nazarUsedThisRun >= nazarPerRun) continue;
                Inventory.Use(ItemType.Nazar);
                nazarUsedThisRun++;
                Debug.Log($"[Muhtar Bey] Nazar boncuğu {(Stat)i} göstergesini 0'dan kurtardı ({nazarRestore}). Oyun sonu bu yüzden gelmedi.");
                values[i] = nazarRestore;
                if (itemBar != null) itemBar.Pulse(ItemType.Nazar);
                Haptics.Medium();
                var ayse = FindCharacter("Ayşe Teyze");
                if (newsToast != null)
                    newsToast.Show(ayse != null ? ayse.displayName : "Ayşe Teyze",
                        "Evladım nazar boncuğun seni korudu! Bir daha bu kadar ileri gitme.", ayse != null ? ayse.normal : null);
            }
        }

        private void UseItem(ItemType t)
        {
            bool busy = specialStep > 0 || showingResult;
            bool ok = false;
            switch (t)
            {
                case ItemType.Dedikodu:
                    if (!busy && endingStep == 0 && Inventory.Count(t) > 0) { peekLeft += gossipCards; ok = true; }
                    break;
                case ItemType.Anket:
                    if (!busy && endingStep == 0 && Inventory.Count(t) > 0)
                    {
                        pollLeft += pollCards; ok = true;
                        if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowPercent(true);
                    }
                    break;
                case ItemType.Muhur:
                    // Bir hafta geri al: son kararı ve hatta oyun sonunu geri alır
                    if (!busy && endingStep <= 1 && snap != null && Inventory.Count(t) > 0) { Undo(); ok = true; }
                    break;
                case ItemType.Nazar:
                    if (newsToast != null)
                        newsToast.Show("Mahalle Grubu", "Nazar boncuğu kendiliğinden çalışır: bir gösterge sıfırlanınca seni bir kez kurtarır.", null);
                    break;
            }
            if (!ok) { Sfx.Play("tik", 0.4f); return; }
            Inventory.Use(t);
            if (itemBar != null) itemBar.Pulse(t);
            Sfx.Play("artti", 0.5f, 0f);
            Haptics.Light();
        }

        private void Undo()
        {
            var s = snap;
            snap = null;
            if (current != null && current != s.card) seenThisRound.Remove(current);
            System.Array.Copy(s.values, values, values.Length);
            week = s.week;
            pending.Clear(); pending.AddRange(s.pending);
            if (!s.wasUsed) used.Remove(s.card);
            peekLeft = s.peek; pollLeft = s.poll;
            if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowPercent(pollLeft > 0);
            endingStep = 0;
            if (newsToast != null) newsToast.Dismiss();
            if (swipe != null) swipe.InputEnabled = true;
            RefreshStats(true);
            current = s.card;
            DisplayCurrent();
        }

        // "Berk: \"Abi video patladı!\"" → konuşan Berk, yazı tırnaksız. Konuşan bir karakterse portresi avatar olur.
        // Türkçe yönelme eki: Berk'e, Selma'ya, Hanım'a, Ece'ye
        private static string Datif(string name)
        {
            string s = name.Trim().ToLowerInvariant();
            if (s.Length == 0) return "e";
            const string back = "aıou", front = "eiöü";
            char vowel = 'e';
            for (int i = s.Length - 1; i >= 0; i--)
            {
                if (back.IndexOf(s[i]) >= 0) { vowel = 'a'; break; }
                if (front.IndexOf(s[i]) >= 0) { vowel = 'e'; break; }
            }
            bool endsWithVowel = (back + front).IndexOf(s[s.Length - 1]) >= 0;
            return (endsWithVowel ? "y" : "") + vowel;
        }

        private static List<string> EffectLabels(List<StatEffect> fx)
        {
            var list = new List<string>();
            if (fx == null) return list;
            foreach (var e in fx)
                if (e.amount != 0)
                    list.Add($"{L.T(e.stat.ToString())} {(e.amount > 0 ? "+" : "−")}{Mathf.Abs(e.amount)}");
            return list;
        }

        private void ShowNews(string raw, string reminder, string headline, List<StatEffect> fx)
        {
            if (newsToast == null || string.IsNullOrWhiteSpace(raw)) return;
            raw = L.T(raw);
            headline = L.T(headline);
            string speaker = "Mahalleli";
            string body = raw.Trim();
            int colon = body.IndexOf(':');
            if (colon > 0 && colon <= 24)
            {
                speaker = body.Substring(0, colon).Trim();
                body = body.Substring(colon + 1).Trim();
            }
            body = body.Trim('"', '“', '”', ' ');

            CharacterData who = FindCharacter(speaker);
            string shownName = who != null ? who.displayName : speaker;
            Sprite face = who != null ? who.normal : null;
            newsToast.Show(shownName, body, face, reminder, EffectLabels(fx));
            yearNews.Add(new YearNewspaper.Item { name = shownName, quote = body, headline = headline, face = face });
        }

        private CharacterData FindCharacter(string speaker)
        {
            if (deck == null || string.IsNullOrEmpty(speaker)) return null;
            CharacterData partial = null;
            foreach (var c in deck.cards)
            {
                var ch = c != null ? c.character : null;
                if (ch == null || string.IsNullOrEmpty(ch.displayName)) continue;
                if (string.Equals(ch.displayName, speaker, System.StringComparison.OrdinalIgnoreCase)) return ch;
                if (partial == null && (ch.displayName.EndsWith(" " + speaker) || ch.displayName.StartsWith(speaker + " ")))
                    partial = ch; // "Rasim" → "Kapıcı Rasim", "Ayşe" → "Ayşe Teyze"
            }
            return partial;
        }

        private CardData PickNext()
        {
            // Önce zamanı gelen zincir kartı
            for (int i = 0; i < pending.Count; i++)
            {
                if (pending[i].dueWeek <= week)
                {
                    CardData chained = pending[i].card;
                    pending.RemoveAt(i);
                    return chained;
                }
            }

            CardData card = PickRandom(true);
            if (card == null)
            {
                seenThisRound.Clear(); // deste bitti: karıştır, baştan
                card = PickRandom(true);
            }
            if (card == null)
            {
                used.Clear(); // tek seferlik kartlar bittiyse baştan
                card = PickRandom(true);
            }
            return card ?? PickRandom(false);
        }

        private CardData PickRandom(bool avoidCurrent)
        {
            if (deck == null) return null;

            int total = 0;
            foreach (var c in deck.cards)
                if (CanAppear(c, avoidCurrent)) total += c.weight;
            if (total <= 0) return null;

            int roll = Random.Range(0, total);
            foreach (var c in deck.cards)
            {
                if (!CanAppear(c, avoidCurrent)) continue;
                roll -= c.weight;
                if (roll < 0) return c;
            }
            return null;
        }

        private bool CanAppear(CardData c, bool avoidCurrent) =>
            c != null && !c.chainOnly && c.evre == evre && c.minWeek <= week
            && !used.Contains(c) && (!avoidCurrent || c != current)
            && !(drawFromDeck && seenThisRound.Contains(c));

        // Alttaki ipucu: "Evet / Hayır" yerine sadece kaydırma yönü (cevaplar kartın üstünde zaten görünüyor).
        private void SetupHint()
        {
            if (hintLeft == null) hintLeft = FindText("HintLeft");
            if (hintRight == null) hintRight = FindText("HintRight");
            if (hintLeft != null) hintLeft.text = L.T(hintLeftText);
            if (hintRight != null) hintRight.text = L.T(hintRightText);
            SetHintVisible(true);
        }

        private void SetHintVisible(bool visible)
        {
            if (hintLeft != null) hintLeft.gameObject.SetActive(visible);
            if (hintRight != null) hintRight.gameObject.SetActive(visible);
        }

        private static TMP_Text FindText(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<TMP_Text>() : null;
        }

        private void RefreshStats(bool animate)
        {
            if (statViews == null) return;
            foreach (var view in statViews)
                if (view != null) view.SetValue(values[(int)view.Stat], animate);
        }

        private string Served()
        {
            int years = week / weeksPerYear;
            int weeks = week % weeksPerYear;
            return L.Weeks(years, weeks);
        }

        // ───── Eşya hediyesi: ilk kez gelince veren karakter ne işe yaradığını anlatır ─────
        private static string GiftGiver(ItemType t) => t switch
        {
            ItemType.Dedikodu => "Kapıcı Rasim",
            ItemType.Anket => "Ece",
            ItemType.Nazar => "Ayşe Teyze",
            _ => "Serkan Bey",
        };

        private static (string text, string yes, string no) GiftLines(ItemType t) => t switch
        {
            ItemType.Dedikodu => ("Yıl dönümün kutlu olsun muhtarım. Hediyem dedikodu: 3 kart boyunca neyin artıp azalacağını fısıldarım.", "Sağ ol Rasim", "Aramızda kalsın"),
            ItemType.Anket => ("Mahalleye anket yaptım, ciddiyim. Kullanırsan 5 kart boyunca göstergelerin tam yüzdesini görürsün.", "Bravo Ece", "Anket mi yaptın?"),
            ItemType.Nazar => ("Evladım, sana nazar boncuğu taktım. Bir gösterge sıfıra düşerse seni bir kere kurtarır, kendiliğinden.", "Sağ ol teyzem", "Maşallah de teyze"),
            _ => ("Belediyeden size yedek mühür çıktı. Kullanırsanız son haftayı geri alırsınız, oyun bitse bile.", "Teşekkürler", "Kimse duymasın"),
        };

        /// <summary>Eşya ilk kez geldiyse anlatan kartı gösterir (true döner). Kaydırınca oyun devam eder.</summary>
        private bool ShowGiftCard(ItemType t)
        {
            string key = "MuhtarBey.EsyaAnlatildi." + t;
            if (PlayerPrefs.GetInt(key, 0) == 1 || cardView == null) return false;
            PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save();
            var who = FindCharacter(GiftGiver(t));
            var (text, yes, no) = GiftLines(t);
            giftCard = true;
            current = null;
            cardView.Show(who != null ? who.displayName : GiftGiver(t), text,
                who != null ? who.GetPortrait(1) : null, who != null ? who.happyBlink : null, null);
            if (who != null) { cardView.SetCardColor(who.cardColor); Sfx.PlayVoice(who.displayName); }
            if (swipe != null) { swipe.SetAnswers(yes, no); swipe.PlayEnter(); }
            if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowChangeHint(false);
            return true;
        }

        // ───── İlk açılış: Hanım kuralları anlatır, sonra direkt oyun ─────
        private void StartIntro()
        {
            // Sahnede eski yazı kaldıysa yenisine çevir (100 = bela değil, yeni kapılar: bizim evre sistemi)
            if (introTexts != null && introTexts.Length > 2 && introTexts[2].Contains("belaya"))
            {
                introTexts[2] = "Biri sıfıra düşerse muhtarlık biter. Ama biri tavana vurursa, o zaman bambaşka kapılar açılır bey.";
                if (introYes != null && introYes.Length > 2) introYes[2] = "Ne kapısı hanım?";
                if (introNo != null && introNo.Length > 2) introNo[2] = "Bana muhtarlık yeter";
            }
            introStep = 1;
            for (int i = 0; i < values.Length; i++) values[i] = startValue;
            RefreshStats(false);
            if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowChangeHint(false);
            ShowIntroCard();
        }

        private void AdvanceIntro()
        {
            introStep++;
            if (introStep <= introTexts.Length + 1) { ShowIntroCard(); return; }
            introStep = 0;
            PlayerPrefs.SetInt(IntroKey, 1); PlayerPrefs.Save();
            Sfx.Play("kapi", 0.9f, 0f); // muhtarlığın kapısı açılıyor
            showFirstTip = true;
            NewGame();
        }

        private void ShowIntroCard()
        {
            int i = introStep - 1;
            if (weekText != null) weekText.text = "";
            if (i < introTexts.Length)
            {
                var who = FindCharacter(introSpeaker);
                if (cardView != null)
                {
                    int mood = i == 0 ? 1 : 0;
                    cardView.Show(who != null ? who.displayName : introSpeaker, introTexts[i],
                        who != null ? who.GetPortrait(mood) : null,
                        who != null ? (mood > 0 ? who.happyBlink : who.blink) : null, null);
                    if (who != null) cardView.SetCardColor(who.cardColor);
                }
                if (who != null) Sfx.PlayVoice(who.displayName);
                if (swipe != null)
                    swipe.SetAnswers(i < introYes.Length ? introYes[i] : "Tamam", i < introNo.Length ? introNo[i] : "Tamam");
            }
            else
            {
                // Anlatım kartı: muhtarlık sahnesi
                if (cardView != null)
                {
                    cardView.Show(menuName, introEndText, menuScene, null, null);
                    cardView.SetCardColor(menuCardColor);
                }
                if (swipe != null) swipe.SetAnswers(introEndAnswer, introEndAnswer);
            }
            if (i == 0) SetupHint();
        }

        // ───── Hedefler / lakap ─────
        private int lastEnding = -1;

        [Tooltip("Hedef tamamlanınca bildirimi kim söyler (Kart karakter adı)")]
        [SerializeField] private string goalSpeaker = "Hanım";

        private string WeekLine() => $"{Progress.DisplayName} · {week / weeksPerYear + 1}. yıl {week % weeksPerYear + 1}. hafta";

        /// <summary>Hedef bitti: lakap verilir, ödül eşya eklenir, Mahalle Grubu'na mesaj düşer.</summary>
        private void GoalDone(Progress.Goal g)
        {
            if (g == null) return;
            var item = Inventory.AddAdReward(); // hedef ödülü Nazar olmaz (Nazar sadece kartlardan/gazeteden)
            Sfx.Play("artti", 0.8f, 0f);
            Haptics.Medium();
            if (newsToast != null)
            {
                var who = FindCharacter(goalSpeaker);
                newsToast.Show(who != null ? who.displayName : goalSpeaker,
                    $"Mahalle sana artık \"{g.title}\" diyor bey! {g.text} hedefi tamam. Hediyen: {Inventory.Name(item)}.",
                    who != null ? who.happy : null);
            }
            if (weekText != null && current != null) weekText.text = L.T(WeekLine());
            Debug.Log($"[Muhtar Bey] Hedef tamam: {g.title} → {Progress.DisplayName}");
        }

        /// <summary>Menüdeki "Göreve başla" butonu.</summary>
        public void StartFromMenu()
        {
            if (!inMenu) return;
            inMenu = false;
            mainMenu.Hide();
            Sfx.Play("kapi", 0.9f, 0f); Haptics.Light();
            NewGame();
        }

        // ───── Ana menü ─────
        private void ShowMenu()
        {
            inMenu = true;
            current = null; showingResult = false; endingStep = 0; specialStep = 0;
            if (newsToast != null) newsToast.Clear();
            if (gameOver != null) gameOver.Hide();
            if (statViews != null) foreach (var v in statViews) if (v != null) v.ShowChangeHint(false);
            mainMenu.SetEndingScenes(endingScenes);
            if (deck != null) mainMenu.SetCardTotal(deck.cards.Count);
            if (cardView != null && cardView.isActiveAndEnabled)
            {
                // Menü kartı: üstte mahalle şeridi olduğu için sahne yerine bir karakter (Reigns gibi)
                var host = string.IsNullOrEmpty(menuSpeaker) ? null : FindCharacter(menuSpeaker);
                if (host != null)
                {
                    cardView.Show(host.displayName, menuText, host.normal, host.blink, null);
                    cardView.SetCardColor(host.cardColor);
                }
                else
                {
                    cardView.Show(menuName, menuText, menuScene, null, null);
                    cardView.SetCardColor(menuCardColor);
                }
            }
            if (swipe != null) { swipe.SetAnswers(menuYes, menuNo); swipe.InputEnabled = true; }
            if (weekText != null) weekText.text = "";
            SetupHint();
            mainMenu.Show(); // en sonda: kart ve ipuçları kurulduktan sonra menü onları gizler
        }

        /// <summary>Destedeki bütün karakterler (galeri için), tekrarsız.</summary>
        public List<CharacterData> AllCharacters()
        {
            var list = new List<CharacterData>();
            if (deck == null) return list;
            foreach (var c in deck.cards)
                if (c != null && c.character != null && !list.Contains(c.character)) list.Add(c.character);
            return list;
        }

        // Test: GameManager'a sağ tık (⋮) > Test: ... sonu. Play modunda çalışır, eşya harcamaz.
        [ContextMenu("Test: İlk açılışı sıfırla (tanıtım + galeri + rekor)")]
        private void TestResetFirstRun()
        {
            PlayerPrefs.DeleteKey(IntroKey);
            Inventory.ResetAll();
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType))) PlayerPrefs.DeleteKey("MuhtarBey.EsyaAnlatildi." + t);
            PlayerPrefs.DeleteKey("MuhtarBey.Donem"); PlayerPrefs.DeleteKey("MuhtarBey.EnUzun");
            Progress.ResetAll();
            foreach (var c in AllCharacters()) if (c != null) PlayerPrefs.DeleteKey("MuhtarBey.Tanisildi." + c.displayName);
            PlayerPrefs.Save();
            Debug.Log("[Muhtar Bey] İlk açılış sıfırlandı. Play'e basınca tanıtım kartları gelir.");
        }

        [ContextMenu("Test: Halk sonu")] private void TestHalk() => TestEnding(Stat.Halk);
        [ContextMenu("Test: Kasa sonu")] private void TestKasa() => TestEnding(Stat.Kasa);
        [ContextMenu("Test: Belediye sonu")] private void TestBelediye() => TestEnding(Stat.Belediye);
        [ContextMenu("Test: Huzur sonu")] private void TestHuzur() => TestEnding(Stat.Huzur);
        private void TestEnding(Stat s)
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Muhtar Bey] Önce Play'e bas."); return; }
            values[(int)s] = 0; RefreshStats(true); GameOver(s);
        }

        /// <summary>Denge için: her oyun sonu bir satır (tarih, hafta, biten gösterge, son değerler, ilk mi).</summary>
        private void LogRun(Stat stat)
        {
            try
            {
                string path = System.IO.Path.Combine(Application.persistentDataPath, "oyun_kayitlari.csv");
                if (!System.IO.File.Exists(path))
                    System.IO.File.WriteAllText(path, "Tarih,Hafta,Sure,Biten,Halk,Kasa,Belediye,Huzur\n");
                string line = $"{System.DateTime.Now:yyyy-MM-dd HH:mm},{week},{Served()},{stat},{values[0]},{values[1]},{values[2]},{values[3]}\n";
                System.IO.File.AppendAllText(path, line);
                Debug.Log($"[Muhtar Bey] Oyun bitti: {Served()} ({week} hafta), {stat} göstergesinden. Kayıt: {path}");
            }
            catch (System.Exception e) { Debug.LogWarning("[Muhtar Bey] Oyun kaydı yazılamadı: " + e.Message); }
        }

        private void GameOver(Stat stat)
        {
            LogRun(stat);
            lastEnding = (int)stat;
            Progress.SeenEnding(lastEnding);
            Sfx.Play("oyun_bitti", 0.8f, 0f);
            Haptics.Heavy();
            if (newsToast != null) newsToast.Dismiss();

            int i = (int)stat;
            CharacterData who = i < endingSpeakers.Length ? FindCharacter(endingSpeakers[i]) : null;
            if (cardView != null && who != null && i < endingTexts.Length)
            {
                // Reigns tarzı: son da bir kart, kızgın yüzle gelir; kaydırınca özet kartı
                endingStep = 1;
                Sprite scene = endingScenes != null && i < endingScenes.Length ? endingScenes[i] : null;
                Color? col = scene != null && endingColors != null && i < endingColors.Length ? endingColors[i] : (Color?)null;
                ShowEndingCard(who, endingTexts[i], i < endingAnswers.Length ? endingAnswers[i] : restartAnswer, -1, scene, col);
                return;
            }

            // Yedek: eski yazı ekranı (karakter bulunamazsa)
            if (swipe != null) swipe.InputEnabled = false;
            string body = L.T(i < endingTexts.Length ? endingTexts[i] : "Oyun bitti.") + (L.En ? $"\n\nYou served {Served()} as muhtar." : $"\n\n{Served()} muhtarlık yaptın.");
            if (gameOver != null) gameOver.Show("Oyun bitti", body, NewGame);
        }

        private void ShowSummaryCard()
        {
            endingStep = 2;
            CharacterData who = FindCharacter(summarySpeaker);
            string text = string.Format(summaryText, Served());
            if (who == null) { endingStep = 0; NewGame(); return; }
            ShowEndingCard(who, text, restartAnswer, 0);
        }

        private System.Collections.IEnumerator EnableInputAfter(float t)
        {
            yield return new WaitForSecondsRealtime(t);
            if (swipe != null) swipe.InputEnabled = true;
        }

        private void ShowEndingCard(CharacterData who, string text, string answer, int mood, Sprite scene = null, Color? color = null)
        {
            if (scene != null)
                cardView.Show(who.displayName, text, scene, null, null); // sahne: göz kırpma yok
            else
                cardView.Show(who.displayName, text, who.GetPortrait(mood),
                    mood < 0 ? who.angryBlink : mood > 0 ? who.happyBlink : who.blink, null);
            cardView.SetCardColor(color ?? who.cardColor);
            if (swipe != null)
            {
                swipe.SetAnswers(answer, answer);
                // Son kartı bir önceki kaydırmanın hızıyla yanlışlıkla atlanmasın
                swipe.InputEnabled = false;
                StartCoroutine(EnableInputAfter(0.7f));
            }
            Sfx.PlayVoice(who.displayName);
            if (weekText != null) weekText.text = L.T("Oyun bitti");
        }
    }
}
