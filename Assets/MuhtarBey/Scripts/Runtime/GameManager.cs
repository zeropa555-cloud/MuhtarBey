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
        private int week;
        private Evre evre = Evre.Muhtar;
        private CardData current;
        private bool showingResult;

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

        private void Start() => NewGame();

        public void NewGame()
        {
            for (int i = 0; i < values.Length; i++) values[i] = startValue;
            week = 0;
            evre = Evre.Muhtar;
            pending.Clear();
            used.Clear();
            seenThisRound.Clear();
            current = null;
            showingResult = false;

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
                view.ShowChangeHint(!showingResult && dir != 0 && current != null && current.Affects(view.Stat, dir > 0));
            }
        }

        private void OnDecided(bool yes)
        {
            if (current == null) return;

            // Sonuç kartı okundu: hangi yöne atılırsa atılsın sıradaki karta geç
            if (showingResult)
            {
                showingResult = false;
                ShowNext();
                return;
            }

            if (hideHintAfterFirstSwipe) SetHintVisible(false);

            Answer answer = current.GetAnswer(yes);
            foreach (var effect in answer.effects)
            {
                int i = (int)effect.stat;
                values[i] = Mathf.Clamp(values[i] + effect.amount, 0, 100);
                // Not: 100'e ulaşınca fırsat / abartma kartları evre sisteminde eklenecek.
            }

            if (answer.unlocks != null) pending.Add((answer.unlocks, week + answer.unlockAfterWeeks));
            if (current.oneTime) used.Add(current);

            week++;
            RefreshStats(true);
            OnPreview(0);

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] <= 0)
                {
                    GameOver((Stat)i);
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(answer.result) && UnityEngine.Random.value < resultChance)
            {
                ShowResult(answer.result);
                return;
            }

            ShowNext();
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

            CharacterData character = current.character;
            if (cardView != null)
                cardView.Show(character != null ? character.displayName : "?", current.text,
                    character != null ? character.GetPortrait(0) : null,
                    character != null ? character.blink : null,
                    character != null ? character.idleGlance : null);
            if (swipe != null) swipe.SetAnswers(current.yes.text, current.no.text);

            if (weekText != null)
                weekText.text = $"{week / weeksPerYear + 1}. yıl · {week % weeksPerYear + 1}. hafta";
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
            if (hintLeft != null) hintLeft.text = hintLeftText;
            if (hintRight != null) hintRight.text = hintRightText;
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

        private void GameOver(Stat stat)
        {
            if (swipe != null) swipe.InputEnabled = false;

            string title, body;
            switch (stat)
            {
                case Stat.Halk:
                    title = "Seçimi kaybettin";
                    body = "Mahalle seni sevmedi. Artık kahvede tavla oynuyorsun.";
                    break;
                case Stat.Kasa:
                    title = "Kasa boşaldı";
                    body = "Muhtarlığın kapısına kilit vuruldu.";
                    break;
                case Stat.Belediye:
                    title = "Görevden alındın";
                    body = "Belediye yerine kendi adamını getirdi.";
                    break;
                default:
                    title = "Mahalle karıştı";
                    body = "Akşam haberlerindesin. Hem de iyi bir sebepten değil.";
                    break;
            }

            int years = week / weeksPerYear;
            int weeks = week % weeksPerYear;
            string served = years > 0 ? $"{years} yıl {weeks} hafta" : $"{weeks} hafta";
            body += $"\n\n{served} muhtarlık yaptın.";

            if (gameOver != null) gameOver.Show(title, body, NewGame);
            else Debug.Log($"[Muhtar Bey] Oyun bitti: {title}");
        }
    }
}
