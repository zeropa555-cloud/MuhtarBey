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

        private readonly int[] values = new int[4];
        private readonly List<(CardData card, int dueWeek)> pending = new List<(CardData, int)>();
        private readonly HashSet<CardData> used = new HashSet<CardData>();
        private int week;
        private Evre evre = Evre.Muhtar;
        private CardData current;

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
            current = null;

            if (gameOver != null) gameOver.Hide();
            if (swipe != null) swipe.InputEnabled = true;

            RefreshStats();
            OnPreview(0);
            ShowNext();
        }

        // Kart sürüklenirken: o yöndeki cevabın değiştireceği göstergelerde nokta yanar (yönü gösterilmez).
        private void OnPreview(int dir)
        {
            if (statViews == null) return;
            foreach (var view in statViews)
            {
                if (view == null) continue;
                view.ShowChangeHint(dir != 0 && current != null && current.Affects(view.Stat, dir > 0));
            }
        }

        private void OnDecided(bool yes)
        {
            if (current == null) return;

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
            RefreshStats();
            OnPreview(0);

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] <= 0)
                {
                    GameOver((Stat)i);
                    return;
                }
            }

            ShowNext();
        }

        private void ShowNext()
        {
            current = PickNext();
            if (current == null)
            {
                Debug.LogError("[Muhtar Bey] Çıkacak kart yok. Muhtar Bey > Kartlar > Desteyi Güncelle'yi çalıştır.");
                return;
            }

            CharacterData character = current.character;
            if (cardView != null)
                cardView.Show(character != null ? character.displayName : "?", current.text,
                    character != null ? character.GetPortrait(0) : null);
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
            && !used.Contains(c) && (!avoidCurrent || c != current);

        private void RefreshStats()
        {
            if (statViews == null) return;
            foreach (var view in statViews)
                if (view != null) view.SetValue(values[(int)view.Stat]);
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
