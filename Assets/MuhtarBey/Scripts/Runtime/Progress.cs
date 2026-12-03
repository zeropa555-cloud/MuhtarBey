// ============================================================================
// Muhtar Bey: Mahalle Kararları · Progress.cs
// Mekanik: Kalıcı ilerleme: her dönemin muhtarına ad, 3 açık hedef (biten hedef lakap olur),
//          görülen sonlar, keşfedilen kartlar, rekorlar.
// Neden:   Reigns'teki hanedan ve başarı sistemi gibi oyuncuyu ölümden sonra tekrar oynamaya çekmek
//          için; PlayerPrefs'te JSON olarak saklanır.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Kalıcı ilerleme (Reigns'teki hanedan + başarılar gibi):
    /// her dönemin muhtarına ad, hedefler (bitince lakap olur), görülen sonlar, keşfedilen kartlar, rekorlar.
    /// Cihazda PlayerPrefs'te JSON olarak saklanır.
    /// </summary>
    public static class Progress
    {
        // ───── Muhtar adları ─────
        private static readonly string[] Names =
        {
            "Hayri", "Necati", "Şevket", "Rıza", "Hilmi", "Sabri", "Nihat", "Fehmi", "Tahsin", "Vahit",
            "Zeki", "İhsan", "Halit", "Cemal", "Kadir", "Ruhi", "Şükrü", "Lütfi", "Nazım", "Orhan",
        };

        // ───── Hedefler: aynı anda 3 tanesi açık, biten hedefin adı muhtarın lakabı olur ─────
        public enum GoalKind { Weeks, StatAbove, CardYes, Opportunity }

        public class Goal
        {
            public string id, title, text;
            public GoalKind kind;
            public int value;   // hafta / gösterge eşiği / kart numarası
            public int stat;    // StatAbove için 0 Halk, 1 Kasa, 2 Belediye, 3 Huzur
        }

        public static readonly Goal[] Goals =
        {
            new Goal { id = "yil1",    title = "Dayanıklı",    text = "1 yıl muhtarlık yap",                       kind = GoalKind.Weeks, value = 52 },
            new Goal { id = "kedi",    title = "Kedisever",    text = "Ayşe Teyze'nin kedilerine barınak kur",     kind = GoalKind.CardYes, value = 2 },
            new Goal { id = "halk90",  title = "Sevilen",      text = "Halkı 90'ın üstüne çıkar",                  kind = GoalKind.StatAbove, stat = 0, value = 90 },
            new Goal { id = "unlu",    title = "Ünlü",         text = "Berk'in dizisinde başrol oyna",             kind = GoalKind.CardYes, value = 86 },
            new Goal { id = "kasa90",  title = "Zengin",       text = "Kasayı 90'ın üstüne çıkar",                 kind = GoalKind.StatAbove, stat = 1, value = 90 },
            new Goal { id = "kitap",   title = "Kitapsever",   text = "Bağış kitaplarını okula ver",               kind = GoalKind.CardYes, value = 76 },
            new Goal { id = "hayir",   title = "Hayırsever",   text = "Caminin çatısına malzeme ver",              kind = GoalKind.CardYes, value = 80 },
            new Goal { id = "bel90",   title = "Belediyeci",   text = "Belediyeyle arayı 90'ın üstüne çıkar",      kind = GoalKind.StatAbove, stat = 2, value = 90 },
            new Goal { id = "aile",    title = "Aile Babası",  text = "Yıl dönümünü Hanım'a ayır",                 kind = GoalKind.CardYes, value = 90 },
            new Goal { id = "huzur90", title = "Huzurlu",      text = "Huzuru 90'ın üstüne çıkar",                 kind = GoalKind.StatAbove, stat = 3, value = 90 },
            new Goal { id = "yil2",    title = "Kıdemli",      text = "2 yıl muhtarlık yap",                       kind = GoalKind.Weeks, value = 104 },
            new Goal { id = "baskan",  title = "Başkan Adayı", text = "Belediye başkanlığı teklifi al",            kind = GoalKind.Opportunity },
        };

        public const int ActiveCount = 3;

        // ───── Sonlar ─────
        public static readonly string[] EndingNames =
        {
            "Halk ayaklandı", "Kasa boşaldı", "Belediye görevden aldı", "Huzur kalmadı", "Belediye başkanı oldu",
        };

        // ───── Kayıt ─────
        [Serializable] public class Run { public int no; public string name; public string title; public int weeks; public int ending = -1; }

        [Serializable]
        private class Save
        {
            public List<Run> runs = new List<Run>();
            public List<string> done = new List<string>();
            public List<int> endings = new List<int>();
            public List<int> cards = new List<int>();
            public string curName = "", curTitle = "", nextName = "";
            public List<string> doneThisRun = new List<string>();
        }

        private const string Key = "MuhtarBey.Ilerleme";
        private static Save s;

        private static Save Data
        {
            get
            {
                if (s != null) return s;
                try { s = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key, "")); } catch { s = null; }
                if (s == null) s = new Save();
                return s;
            }
        }

        private static void Store()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void ResetAll() { s = new Save(); PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }

        // ───── Dönem ─────
        public static string CurrentName => string.IsNullOrEmpty(Data.curName) ? "Muhtar" : Data.curName + " Bey";
        public static string CurrentTitle => Data.curTitle;
        public static string DisplayName => string.IsNullOrEmpty(Data.curTitle) ? CurrentName : L.T(Data.curTitle) + " " + CurrentName;
        public static int CurrentNo => Data.runs.Count + 1;
        public static IReadOnlyList<Run> Runs => Data.runs;
        public static IReadOnlyList<string> DoneThisRun => Data.doneThisRun;

        /// <summary>Dönem başlarken: ad yoksa yenisini seçer (bir önceki muhtarla aynı olmaz).</summary>
        public static void EnsureRun()
        {
            if (!string.IsNullOrEmpty(Data.curName)) return;
            Data.curName = !string.IsNullOrEmpty(Data.nextName) ? Data.nextName : PickName();
            Data.nextName = "";
            Data.curTitle = "";
            Data.doneThisRun.Clear();
            Store();
        }

        /// <summary>Menüde görünen ad: dönem sürüyorsa şimdiki muhtar, bittiyse sıradaki.</summary>
        public static string UpcomingName => string.IsNullOrEmpty(Data.curName) ? NextName : DisplayName;

        /// <summary>Sıradaki muhtarın adı (dönem sonu ekranında "yaşasın yeni muhtar" için).</summary>
        public static string NextName
        {
            get
            {
                if (string.IsNullOrEmpty(Data.nextName)) { Data.nextName = PickName(); Store(); }
                return Data.nextName + " Bey";
            }
        }

        private static string PickName()
        {
            string last = Data.runs.Count > 0 ? Data.runs[Data.runs.Count - 1].name : Data.curName;
            var pool = Names.Where(n => n + " Bey" != last && n != Data.curName).ToArray();
            return pool[UnityEngine.Random.Range(0, pool.Length)];
        }

        /// <summary>Dönem bitti: zaman çizgisine eklenir, sıradaki muhtarın adı seçilir.</summary>
        public static Run EndRun(int weeks, int ending)
        {
            EnsureRun();
            var run = new Run { no = Data.runs.Count + 1, name = CurrentName, title = Data.curTitle, weeks = weeks, ending = ending };
            Data.runs.Add(run);
            Data.curName = "";
            Data.curTitle = "";
            Data.nextName = PickName();
            Store();
            return run;
        }

        public static int TotalWeeks => Data.runs.Sum(r => r.weeks);
        public static Run LastRun => Data.runs.Count > 0 ? Data.runs[Data.runs.Count - 1] : null;

        public static IEnumerable<Run> Records(int count = 4) => Data.runs.OrderByDescending(r => r.weeks).Take(count);

        // ───── Hedefler ─────
        public static bool IsDone(string id) => Data.done.Contains(id);
        public static int DoneCount => Data.done.Count;
        public static IEnumerable<Goal> Active() => Goals.Where(g => !IsDone(g.id)).Take(ActiveCount);

        /// <summary>Kart cevabı verildi: o kartla bağlı açık hedef varsa tamamlanır.</summary>
        public static Goal OnAnswer(int cardNo, bool yes)
        {
            if (cardNo > 0) SeenCard(cardNo);
            if (!yes) return null;
            return Complete(Active().FirstOrDefault(g => g.kind == GoalKind.CardYes && g.value == cardNo));
        }

        /// <summary>Her karardan sonra göstergeler ve hafta kontrol edilir.</summary>
        public static Goal OnState(int[] values, int week)
        {
            foreach (var g in Active().ToList())
            {
                bool ok = g.kind == GoalKind.Weeks ? week >= g.value
                        : g.kind == GoalKind.StatAbove && values != null && g.stat < values.Length && values[g.stat] >= g.value;
                if (ok) return Complete(g);
            }
            return null;
        }

        public static Goal OnOpportunity() => Complete(Active().FirstOrDefault(g => g.kind == GoalKind.Opportunity));

        private static Goal Complete(Goal g)
        {
            if (g == null || IsDone(g.id)) return null;
            EnsureRun();
            Data.done.Add(g.id);
            Data.doneThisRun.Add(g.id);
            Data.curTitle = g.title;
            Store();
            return g;
        }

        public static Goal Find(string id) => Goals.FirstOrDefault(g => g.id == id);

        // ───── Sonlar ve kartlar ─────
        public static void SeenEnding(int i) { if (i >= 0 && !Data.endings.Contains(i)) { Data.endings.Add(i); Store(); } }
        public static bool EndingSeen(int i) => Data.endings.Contains(i);
        public static int EndingCount => Data.endings.Count;

        public static void SeenCard(int no) { if (no > 0 && !Data.cards.Contains(no)) { Data.cards.Add(no); Store(); } }
        public static int CardCount => Data.cards.Count;

        /// <summary>"Kart_07" → 7</summary>
        public static int CardNumber(UnityEngine.Object card)
        {
            if (card == null) return 0;
            string digits = new string(card.name.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, out int n) ? n : 0;
        }

        public static string Weeks(int week, int perYear = 52)
        {
            int y = week / perYear, w = week % perYear;
            return L.Weeks(y, w);
        }
    }
}
