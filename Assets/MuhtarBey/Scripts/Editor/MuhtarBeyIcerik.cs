using System.Collections.Generic;
using System.IO;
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

        [MenuItem("Muhtar Bey/Kartlar/Örnek Kartları Oluştur (GDD)", priority = 100)]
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
