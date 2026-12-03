// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyDenge.cs
// Mekanik: Denge simülasyonu: destedeki gerçek kartlarla binlerce oyunu farklı oyuncu tipleriyle
//          (hep evet, hep hayır, rastgele, düşünen, usta) oynatır.
// Neden:   Kart etkilerini elle tahmin etmek yerine ölçmek için: oyun ortalama kaç hafta sürüyor,
//          hangi gösterge en çok bitiriyor, kaç oyun 1-2 yılı geçiyor.
// ============================================================================

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Denge simülasyonu: destedeki gerçek kartlarla binlerce oyunu farklı oyuncu tipleriyle oynatır.
    /// Kaç hafta sürdüğünü, kaçının 1-2 yılı geçtiğini ve hangi göstergeden bittiğini gösterir.
    /// Muhtar Bey > Test > Denge Simülasyonu
    /// </summary>
    public class MuhtarBeyDenge : EditorWindow
    {
        private CardDeck deck;
        private int games = 2000;
        private int startValue = 50;
        private bool withNazar;
        private bool exaggeration = true;
        private Vector2 scroll;
        private List<Result> results = new List<Result>();
        private string realLog;
        private int firsatWeek = 78;

        private enum Player { HepEvet, HepHayir, Rastgele, Dusunen, Usta }
        private static readonly string[] PlayerNames =
        {
            "Hep evet (hep sağa)", "Hep hayır (hep sola)", "Rastgele", "Düşünen oyuncu (%70 doğru seçer)", "Usta (her seferinde en iyisi)"
        };

        private class Result
        {
            public string name;
            public float mean; public int median;
            public float year1, year2, firsat;
            public int[] deaths = new int[4]; public int survived;
        }

        [MenuItem("Muhtar Bey/Test/Denge Simülasyonu", priority = 3)]
        public static void Open() => GetWindow<MuhtarBeyDenge>("Denge Simülasyonu");

        private void OnEnable()
        {
            if (deck != null) return;
            var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gm != null)
            {
                var so = new SerializedObject(gm);
                deck = so.FindProperty("deck").objectReferenceValue as CardDeck;
                var fw = so.FindProperty("weeksForOpportunity"); if (fw != null) firsatWeek = fw.intValue;
                var sv = so.FindProperty("startValue"); if (sv != null) startValue = sv.intValue;
            }
            if (deck == null)
            {
                var g = AssetDatabase.FindAssets("t:CardDeck").FirstOrDefault();
                if (g != null) deck = AssetDatabase.LoadAssetAtPath<CardDeck>(AssetDatabase.GUIDToAssetPath(g));
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Destedeki gerçek kartlarla oyunlar oynatılır. Hedef: düşünen oyuncu ortalama 40-60 hafta, hep evet / hep hayır çabuk ölsün.", MessageType.Info);
            deck = (CardDeck)EditorGUILayout.ObjectField("Deste", deck, typeof(CardDeck), false);
            games = EditorGUILayout.IntSlider("Oyun sayısı (her tip)", games, 100, 10000);
            startValue = EditorGUILayout.IntSlider("Başlangıç değeri", startValue, 10, 90);
            withNazar = EditorGUILayout.Toggle("Nazar boncuğu var", withNazar);
            exaggeration = EditorGUILayout.Toggle("100'de Abartma (80'e iner)", exaggeration);
            firsatWeek = EditorGUILayout.IntField("Fırsat haftası (GameManager)", firsatWeek);

            using (new EditorGUI.DisabledScope(deck == null))
                if (GUILayout.Button("Simülasyonu Çalıştır", GUILayout.Height(32))) Run();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (results.Count > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Sonuçlar", EditorStyles.boldLabel);
                foreach (var r in results)
                {
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.LabelField(r.name, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField($"Ortalama {r.mean:0} hafta · ortanca {r.median} hafta");
                    EditorGUILayout.LabelField($"1 yılı geçen %{r.year1 * 100:0} · Fırsat'a ulaşan ({firsatWeek}. hafta) %{r.firsat * 100:0} · 2 yılı geçen %{r.year2 * 100:0}");
                    int total = r.deaths.Sum() + r.survived;
                    string d = string.Join(" · ", new[] { "Halk", "Kasa", "Belediye", "Huzur" }
                        .Select((n, i) => $"{n} %{100f * r.deaths[i] / Mathf.Max(1, total):0}"));
                    EditorGUILayout.LabelField("Nereden bitti: " + d);
                    DrawBars(r, total);
                    EditorGUILayout.EndVertical();
                }
                if (GUILayout.Button("Sonuçları panoya kopyala (Claude'a yapıştır)")) EditorGUIUtility.systemCopyBuffer = Summary();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Gerçek oyunların (oyun_kayitlari.csv)", EditorStyles.boldLabel);
            if (GUILayout.Button("Kayıtları oku")) realLog = ReadRealLog();
            if (!string.IsNullOrEmpty(realLog)) EditorGUILayout.HelpBox(realLog, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        private static void DrawBars(Result r, int total)
        {
            var colors = new[] { new Color(0.2f, 0.3f, 0.6f), new Color(0.85f, 0.63f, 0.18f), new Color(0.15f, 0.25f, 0.45f), new Color(0.4f, 0.7f, 0.9f) };
            var rect = GUILayoutUtility.GetRect(10, 14, GUILayout.ExpandWidth(true));
            float x = rect.x;
            for (int i = 0; i < 4; i++)
            {
                float w = rect.width * r.deaths[i] / Mathf.Max(1, total);
                EditorGUI.DrawRect(new Rect(x, rect.y, w, rect.height), colors[i]);
                x += w;
            }
        }

        private void Run()
        {
            var all = deck.cards.Where(c => c != null && c.evre == Evre.Muhtar).ToList();
            results.Clear();
            var rng = new System.Random(1234);
            for (int p = 0; p < PlayerNames.Length; p++)
            {
                var weeks = new List<int>();
                var res = new Result { name = PlayerNames[p] };
                for (int g = 0; g < games; g++)
                {
                    int w = Play(all, (Player)p, rng, out int died);
                    weeks.Add(w);
                    if (died >= 0) res.deaths[died]++; else res.survived++;
                }
                weeks.Sort();
                res.mean = (float)weeks.Average();
                res.median = weeks[weeks.Count / 2];
                res.year1 = weeks.Count(x => x >= 52) / (float)weeks.Count;
                res.year2 = weeks.Count(x => x >= 104) / (float)weeks.Count;
                res.firsat = weeks.Count(x => x >= firsatWeek) / (float)weeks.Count;
                results.Add(res);
            }
        }

        private int Play(List<CardData> all, Player player, System.Random rng, out int died)
        {
            var v = new int[] { startValue, startValue, startValue, startValue };
            var used = new HashSet<CardData>();
            var pending = new List<(CardData card, int week)>();
            var bag = new List<CardData>();
            bool nazar = withNazar;
            const int maxWeeks = 520;
            for (int week = 0; week < maxWeeks; week++)
            {
                CardData card = null;
                int pi = pending.FindIndex(x => x.week <= week);
                if (pi >= 0) { card = pending[pi].card; pending.RemoveAt(pi); }
                else
                {
                    if (bag.Count == 0)
                    {
                        bag = all.Where(c => !c.chainOnly && !used.Contains(c)).ToList();
                        if (bag.Count == 0) { used.Clear(); bag = all.Where(c => !c.chainOnly).ToList(); }
                        for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
                    }
                    int k = bag.FindIndex(c => c.minWeek <= week);
                    if (k < 0) k = 0;
                    card = bag[k]; bag.RemoveAt(k);
                }

                bool yes = Choose(card, v, player, rng);
                var a = card.GetAnswer(yes);
                if (a.effects != null)
                    foreach (var e in a.effects) v[(int)e.stat] = Mathf.Clamp(v[(int)e.stat] + e.amount, 0, 100);
                if (a.unlocks != null) pending.Add((a.unlocks, week + 1 + a.unlockAfterWeeks));
                if (card.oneTime) used.Add(card);

                if (exaggeration) for (int i = 0; i < 4; i++) if (v[i] >= 100) v[i] = 80;
                for (int i = 0; i < 4; i++)
                {
                    if (v[i] > 0) continue;
                    if (nazar) { nazar = false; v[i] = 15; continue; }
                    died = i; return week + 1;
                }
            }
            died = -1; return maxWeeks;
        }

        private static bool Choose(CardData c, int[] v, Player p, System.Random rng)
        {
            switch (p)
            {
                case Player.HepEvet: return true;
                case Player.HepHayir: return false;
                case Player.Rastgele: return rng.NextDouble() < 0.5;
            }
            float sy = Score(c.yes, v), sn = Score(c.no, v);
            bool best = sy >= sn;
            if (p == Player.Usta) return best;
            return rng.NextDouble() < 0.7 ? best : !best;
        }

        /// <summary>Kararın ardından en düşük göstergeye bakar (ölümden uzak durmak), 100'e yaklaşmayı da az cezalandırır.</summary>
        private static float Score(Answer a, int[] v)
        {
            var t = (int[])v.Clone();
            if (a.effects != null) foreach (var e in a.effects) t[(int)e.stat] = Mathf.Clamp(t[(int)e.stat] + e.amount, 0, 100);
            float min = t.Min(), max = t.Max();
            return min - Mathf.Max(0, max - 90) * 0.3f;
        }

        private string Summary()
        {
            var s = new System.Text.StringBuilder($"Denge simülasyonu ({games} oyun/tip, başlangıç {startValue}, nazar {(withNazar ? "var" : "yok")})\n");
            foreach (var r in results)
            {
                int total = r.deaths.Sum() + r.survived;
                s.AppendLine($"{r.name}: ort {r.mean:0} hf, ortanca {r.median}, 1 yıl %{r.year1 * 100:0}, Fırsat({firsatWeek}) %{r.firsat * 100:0}, 2 yıl %{r.year2 * 100:0} | " +
                             $"Halk %{100f * r.deaths[0] / total:0} Kasa %{100f * r.deaths[1] / total:0} Belediye %{100f * r.deaths[2] / total:0} Huzur %{100f * r.deaths[3] / total:0}");
            }
            return s.ToString();
        }

        private static string ReadRealLog()
        {
            string path = Path.Combine(Application.persistentDataPath, "oyun_kayitlari.csv");
            if (!File.Exists(path)) return "Henüz kayıt yok. Bir oyun bitince yazılır.";
            var rows = File.ReadAllLines(path).Skip(1).Select(l => l.Split(',')).Where(x => x.Length >= 4).ToList();
            if (rows.Count == 0) return "Kayıt dosyası boş.";
            var w = rows.Select(x => int.TryParse(x[1], out int n) ? n : 0).ToList();
            var by = rows.GroupBy(x => x[3]).Select(g => $"{g.Key} {g.Count()}");
            return $"{rows.Count} oyun · ortalama {w.Average():0} hafta · en uzun {w.Max()} · en kısa {w.Min()}\nNereden bitti: {string.Join(", ", by)}";
        }
    }
}
