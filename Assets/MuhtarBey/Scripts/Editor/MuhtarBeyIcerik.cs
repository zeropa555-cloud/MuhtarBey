// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyIcerik.cs
// Mekanik: İçerik hattı: kartları ve karakterleri CSV tablosundan (Data/Kartlar.csv)
//          ScriptableObject olarak üretir, desteyi günceller.
// Neden:   Kart metinleri ve etkileri tabloda yazılıp dengelensin, oyuna tek tıkla aktarılsın diye.
//          Yeni kart = yeni veri satırı, kod değişmez.
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Kart içerikleri: GDD'deki örnek karakter ve kartları oluşturur, desteyi günceller.
    /// Var olan kart ve karakterlerin üzerine yazmaz; Inspector'da yaptığın değişiklikler korunur.
    /// </summary>
    public static class MuhtarBeyIcerik
    {
        public const string CharacterDir = "Assets/MuhtarBey/Data/Characters";
        public const string CardDir = "Assets/MuhtarBey/Data/Cards";
        public const string DeckPath = "Assets/MuhtarBey/Data/Deste_Muhtar.asset";
        public const string CsvPath = "Assets/MuhtarBey/Data/Kartlar.csv";
        public const string OldCardDir = "Assets/MuhtarBey/Data/Cards_Eski";

        // ================= CSV'den kart aktarma =================
        // Kaynak: yol haritası çalışma kitabındaki "Kartlar" sekmesi (CSV olarak indirilip Data/Kartlar.csv yapılır).

        [MenuItem("Muhtar Bey/Kartlar/Kartları CSV'den Aktar (Data/Kartlar.csv)", priority = 90)]
        public static void CsvdenAktar() => ImportCsv(CsvPath, true);

        [MenuItem("Muhtar Bey/Kartlar/Başka Bir CSV Dosyası Seç...", priority = 91)]
        public static void CsvSecVeAktar()
        {
            string path = EditorUtility.OpenFilePanel("Kartlar CSV dosyası", "", "csv");
            if (!string.IsNullOrEmpty(path)) ImportCsv(path, true);
        }

        /// <summary>Hepsini Kur için: CSV varsa onu, yoksa eski örnek kartları kullanır.</summary>
        public static void IcerikHazirla()
        {
            if (File.Exists(CsvPath)) ImportCsv(CsvPath, false);
            else OrnekKartlariOlustur();
        }

        public static void ImportCsv(string path, bool ask)
        {
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("CSV bulunamadı", path + " yok.", "Tamam");
                return;
            }
            if (ask && !EditorUtility.DisplayDialog("Kartları aktar",
                    "CSV'deki kartlar oyuna aktarılacak.\n\n" +
                    "• Aynı numaralı kartlar CSV'ye göre güncellenir (o kartlarda Inspector'da yaptığın değişiklikler gider).\n" +
                    "• CSV'de olmayan kartlar silinmez, Data/Cards_Eski klasörüne taşınır.",
                    "Aktar", "İptal"))
                return;

            List<List<string>> table = ParseCsv(File.ReadAllText(path, Encoding.UTF8));
            if (table.Count < 2)
            {
                Debug.LogError("[Muhtar Bey] CSV boş: " + path);
                return;
            }

            List<string> header = table[0];
            int cNum = Col(header, "#"), cChar = Col(header, "karakter"), cText = Col(header, "kart"),
                cYes = Col(header, "evet ("), cYesFx = Col(header, "evet etki"),
                cNo = Col(header, "hayır ("), cNoFx = Col(header, "hayır etki"), cChain = Col(header, "zincir"),
                cYesRes = Col(header, "evet sonu"), cNoRes = Col(header, "hayır sonu");
            if (cNum < 0 || cChar < 0 || cText < 0 || cYes < 0 || cYesFx < 0 || cNo < 0 || cNoFx < 0)
            {
                Debug.LogError("[Muhtar Bey] CSV başlıkları tanınmadı. Beklenen: #, Karakter, Kart, Evet (sağa), Evet etkisi, Hayır (sola), Hayır etkisi, Zincir");
                return;
            }

            EnsureFolder(CharacterDir);
            EnsureFolder(CardDir);

            var warnings = new List<string>();
            var cards = new Dictionary<int, CardData>();
            var chains = new List<(int src, bool yes, int dst, int weeks)>();
            var chainRegex = new Regex(@"(Evet|Hay[ıi]r)\s*(?:→|->)\s*#\s*(\d+)\s*\(\s*(\d+)", RegexOptions.IgnoreCase);

            for (int r = 1; r < table.Count; r++)
            {
                List<string> row = table[r];
                string numText = Cell(row, cNum);
                if (!int.TryParse(numText.Split('.')[0], out int num)) continue; // boş ya da açıklama satırı

                string cardPath = $"{CardDir}/Kart_{num:00}.asset";
                var card = AssetDatabase.LoadAssetAtPath<CardData>(cardPath);
                bool isNew = card == null;
                if (isNew) card = ScriptableObject.CreateInstance<CardData>();

                card.character = GetOrCreateCharacter(Cell(row, cChar));
                card.text = Cell(row, cText);
                card.yes = new Answer { text = Cell(row, cYes), effects = ParseEffects(Cell(row, cYesFx), num, warnings), result = Cell(row, cYesRes) };
                card.no = new Answer { text = Cell(row, cNo), effects = ParseEffects(Cell(row, cNoFx), num, warnings), result = Cell(row, cNoRes) };

                string chain = Cell(row, cChain);
                card.chainOnly = chain.IndexOf("zincir kart", StringComparison.OrdinalIgnoreCase) >= 0;
                card.oneTime = card.chainOnly;
                card.evre = Evre.Muhtar;

                Match m = chainRegex.Match(chain);
                if (m.Success)
                    chains.Add((num, m.Groups[1].Value.StartsWith("E", StringComparison.OrdinalIgnoreCase),
                        int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)));

                if (card.text.Length > 95) warnings.Add($"#{num}: kart metni uzun ({card.text.Length} karakter).");
                if (card.yes.text.Length > 20 || card.no.text.Length > 20) warnings.Add($"#{num}: cevap 20 karakterden uzun.");

                if (isNew) AssetDatabase.CreateAsset(card, cardPath);
                else EditorUtility.SetDirty(card);
                cards[num] = card;
            }

            foreach (var c in chains)
            {
                if (!cards.TryGetValue(c.src, out CardData from) || !cards.TryGetValue(c.dst, out CardData to))
                {
                    warnings.Add($"#{c.src}: zincirdeki #{c.dst} kartı bulunamadı.");
                    continue;
                }
                Answer a = from.GetAnswer(c.yes);
                a.unlocks = to;
                a.unlockAfterWeeks = Mathf.Max(1, c.weeks);
                EditorUtility.SetDirty(from);
            }

            // CSV'de olmayan eski kartları kenara taşı (silme)
            int moved = 0;
            var keep = new HashSet<string>();
            foreach (var c in cards.Values) keep.Add(AssetDatabase.GetAssetPath(c));
            foreach (string guid in AssetDatabase.FindAssets("t:CardData", new[] { CardDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (keep.Contains(p)) continue;
                EnsureFolder(OldCardDir);
                string target = AssetDatabase.GenerateUniqueAssetPath($"{OldCardDir}/{Path.GetFileName(p)}");
                if (string.IsNullOrEmpty(AssetDatabase.MoveAsset(p, target))) moved++;
            }

            AssetDatabase.SaveAssets();
            DesteyiGuncelle();

            foreach (string w in warnings) Debug.LogWarning("[Muhtar Bey] " + w);
            Debug.Log($"[Muhtar Bey] {cards.Count} kart aktarıldı, {chains.Count} zincir bağlandı" +
                      (moved > 0 ? $", {moved} eski kart Cards_Eski'ye taşındı." : ".") +
                      (warnings.Count > 0 ? $" {warnings.Count} uyarı var, sarı satırlara bak." : ""));
        }

        private static CharacterData GetOrCreateCharacter(string displayName)
        {
            displayName = displayName.Trim();
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterData", new[] { CharacterDir }))
            {
                var c = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null && string.Equals(c.displayName?.Trim(), displayName, StringComparison.OrdinalIgnoreCase)) return c;
            }
            return Character(Slug(displayName), displayName, "");
        }

        private static List<StatEffect> ParseEffects(string text, int num, List<string> warnings)
        {
            var list = new List<StatEffect>();
            if (string.IsNullOrWhiteSpace(text)) return list;
            foreach (string part in text.Replace('−', '-').Split(','))
            {
                string[] bits = part.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (bits.Length == 2 && Enum.TryParse(bits[0], true, out Stat stat) && int.TryParse(bits[1], out int amount))
                    list.Add(new StatEffect { stat = stat, amount = Mathf.Clamp(amount, -30, 30) });
                else if (part.Trim().Length > 0)
                    warnings.Add($"#{num}: etki okunamadı: \"{part.Trim()}\" (örnek: Halk +10)");
            }
            return list;
        }

        private static int Col(List<string> header, string startsWith)
        {
            for (int i = 0; i < header.Count; i++)
                if (header[i].Trim().ToLowerInvariant().StartsWith(startsWith.ToLowerInvariant())) return i;
            return -1;
        }

        private static string Cell(List<string> row, int i) => i >= 0 && i < row.Count ? row[i].Trim() : "";

        private static string Slug(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                char c = ch switch
                {
                    'ç' => 'c', 'Ç' => 'C', 'ğ' => 'g', 'Ğ' => 'G', 'ı' => 'i', 'İ' => 'I',
                    'ö' => 'o', 'Ö' => 'O', 'ş' => 's', 'Ş' => 'S', 'ü' => 'u', 'Ü' => 'U', _ => ch
                };
                if (char.IsLetterOrDigit(c) && c < 128) sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "Karakter";
        }

        /// <summary>Tırnaklı alanları ve satır içi virgülleri destekleyen basit CSV okuyucu.</summary>
        private static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(c);
                }
                else if (c == '"') inQuotes = true;
                else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); field.Clear(); rows.Add(row); row = new List<string>(); }
                else field.Append(c);
            }
            if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
            return rows;
        }

        // ================= Eski örnek içerik =================

        [MenuItem("Muhtar Bey/Kartlar/Eski Örnek Kartları Oluştur (11 kart)", priority = 100)]
        public static void OrnekKartlariOlustur()
        {
            EnsureFolder(CharacterDir);
            EnsureFolder(CardDir);

            var ayse = Character("AyseTeyze", "Ayşe Teyze", "Mahallenin bilgesi, dedikodu merkezi. \"Evladım\" der. Kediler ve komşu şikâyetleri.");
            var rasim = Character("KapiciRasim", "Kapıcı Rasim", "Apartman kapıcısı, her şeyi bilir. Bahşiş ve küçük kayırmalar ister.");
            var cemil = Character("BakkalCemil", "Bakkal Cemil", "Esnaf, veresiye defteri kalın. Kaldırım, park yeri, indirim derdinde.");
            var serkan = Character("SerkanBey", "Serkan Bey", "Belediyeden, hep acelesi var. \"Acil\" der, \"üstten emir\" der.");
            var ece = Character("Ece", "Ece", "Kirada oturan üniversiteli. Wi-Fi, kütüphane, gece gürültüsü.");
            var hasan = Character("HasanAbi", "Hasan Abi", "Mahalle kahvesinin sahibi. Turnuva, televizyon, maç.");
            var turgut = Character("MuteahhitTurgut", "Müteahhit Turgut", "Para kokusunu uzaktan alır. \"Bir kat daha çıkalım.\"");
            var imam = Character("ImamEfendi", "İmam Efendi", "Mahallenin saygın ismi. Cami bahçesi, yardım kampanyası. (GDD'de açık soru: kalsın mı?)");
            var veletler = Character("Veletler", "Veletler", "Sokakta top oynayan çocuk çetesi. Top sahası, kırılan camlar.");
            var es = Character("Es", "Eşin", "Evdeki muhtar. \"Biraz da eve vakit ayır.\"");

            var kediler = Card("01b_Kediler", ayse, "Evladım, kediler çoğaldı, şimdi de köpekler geldi...",
                "Barınak açalım", new[] { E(Stat.Halk, 5), E(Stat.Kasa, -15) },
                "Belediye ilgilensin", new[] { E(Stat.Belediye, -5), E(Stat.Halk, -5) },
                chainOnly: true, oneTime: true);

            var kart01 = Card("01_KediMamasi", ayse, "Evladım, sokak kedileri aç, kasadan mama alınsa?",
                "Tamam teyzem", new[] { E(Stat.Halk, 10), E(Stat.Kasa, -10) },
                "Olmaz teyzem", new[] { E(Stat.Halk, -10), E(Stat.Huzur, -5) });
            if (kart01.created && kediler.card != null)
            {
                kart01.card.yes.unlocks = kediler.card;
                kart01.card.yes.unlockAfterWeeks = 10;
                kart01.card.oneTime = true;
                EditorUtility.SetDirty(kart01.card);
            }

            Card("02_AcilEvrak", serkan, "Acil! Bu evrakı okumadan imzalaman lazım.",
                "İmzala gitsin", new[] { E(Stat.Belediye, 15), E(Stat.Huzur, -5) },
                "Önce okurum", new[] { E(Stat.Belediye, -15) });
            Card("03_ParkYasagi", cemil, "Muhtarım, dükkânın önüne park yasağı koyalım.",
                "Koyalım", new[] { E(Stat.Kasa, 5), E(Stat.Halk, -10) },
                "Olmaz Cemil", new[] { E(Stat.Kasa, -5) });
            Card("04_KirikCam", veletler, "Abi top camı kırdı, parasını sen öder misin?",
                "Öderim", new[] { E(Stat.Huzur, 10), E(Stat.Kasa, -10) },
                "Babanız ödesin", new[] { E(Stat.Huzur, -10), E(Stat.Halk, -5) });
            Card("05_ParkaSite", turgut, "Parka bir site dikelim, sana da bir daire.",
                "Anlaştık", new[] { E(Stat.Kasa, 20), E(Stat.Halk, -20) },
                "Park kalsın", new[] { E(Stat.Belediye, -10) });
            Card("06_DevEkran", hasan, "Maç var, kahvenin önüne dev ekran koyuyorum.",
                "Koy abi", new[] { E(Stat.Halk, 10), E(Stat.Huzur, -10) },
                "Gürültü olur", new[] { E(Stat.Halk, -5) });
            Card("07_CalismaSalonu", ece, "Muhtarlığı akşamları çalışma salonu yapsak?",
                "Olur", new[] { E(Stat.Halk, 5), E(Stat.Kasa, -5) },
                "Burası muhtarlık", new[] { E(Stat.Halk, -5) });
            Card("08_Iftar", imam, "Ramazan için mahalle iftarı düzenleyelim.",
                "Düzenleyelim", new[] { E(Stat.Halk, 15), E(Stat.Huzur, 5), E(Stat.Kasa, -15) },
                "Bütçe yok", new[] { E(Stat.Halk, -10) });
            Card("09_Aidat", rasim, "Muhtarım, 3 numara aidatı ödemiyor. Adını asansöre asalım mı?",
                "As", new[] { E(Stat.Kasa, 5), E(Stat.Huzur, -10) },
                "Ayıp olur", new[] { E(Stat.Kasa, -5) });
            Card("10_EveVakit", es, "Yine mi mahalle? Bu akşam evdesin.",
                "Tamam, evdeyim", new[] { E(Stat.Halk, -5), E(Stat.Huzur, -5) },
                "Mahalle beni bekler", new[] { E(Stat.Halk, 5) });

            AssetDatabase.SaveAssets();
            DesteyiGuncelle();
            Debug.Log("[Muhtar Bey] Örnek içerik hazır: 10 karakter, 11 kart (1 zincir kartı). Var olanlara dokunulmadı.");
        }

        [MenuItem("Muhtar Bey/Kartlar/Desteyi Güncelle", priority = 101)]
        public static CardDeck DesteyiGuncelle()
        {
            EnsureFolder(Path.GetDirectoryName(DeckPath)?.Replace('\\', '/'));
            var deck = AssetDatabase.LoadAssetAtPath<CardDeck>(DeckPath);
            if (deck == null)
            {
                deck = ScriptableObject.CreateInstance<CardDeck>();
                AssetDatabase.CreateAsset(deck, DeckPath);
            }

            var cards = new List<CardData>();
            if (AssetDatabase.IsValidFolder(CardDir))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:CardData", new[] { CardDir }))
                {
                    var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                    if (card != null) cards.Add(card);
                }
            }

            deck.cards = cards;
            EditorUtility.SetDirty(deck);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Muhtar Bey] Deste güncellendi: {cards.Count} kart ({DeckPath}).");
            return deck;
        }

        // ---------------- yardımcılar ----------------

        private static StatEffect E(Stat stat, int amount) => new StatEffect { stat = stat, amount = amount };

        private static CharacterData Character(string id, string displayName, string note)
        {
            string path = $"{CharacterDir}/Karakter_{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
            if (existing != null) return existing;

            var c = ScriptableObject.CreateInstance<CharacterData>();
            c.displayName = displayName;
            c.writerNote = note;
            AssetDatabase.CreateAsset(c, path);
            return c;
        }

        private static (CardData card, bool created) Card(string id, CharacterData character, string text,
            string yesText, StatEffect[] yesEffects, string noText, StatEffect[] noEffects,
            bool chainOnly = false, bool oneTime = false)
        {
            string path = $"{CardDir}/Kart_{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CardData>(path);
            if (existing != null) return (existing, false);

            var card = ScriptableObject.CreateInstance<CardData>();
            card.character = character;
            card.text = text;
            card.yes = new Answer { text = yesText, effects = new List<StatEffect>(yesEffects) };
            card.no = new Answer { text = noText, effects = new List<StatEffect>(noEffects) };
            card.chainOnly = chainOnly;
            card.oneTime = oneTime; // prototipte 10 kart var; tekrar çıkabilsinler
            card.evre = Evre.Muhtar;
            AssetDatabase.CreateAsset(card, path);
            return (card, true);
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
