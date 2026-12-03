// ============================================================================
// Muhtar Bey: Mahalle Kararları · Inventory.cs
// Mekanik: Eşya sistemi: Dedikodu (3 kart boyunca etkinin yönünü gösterir), Anket (5 kart boyunca
//          tam yüzdeler), Nazar Boncuğu (0'a düşünce bir kez kurtarır), Muhtar Mührü (son haftayı
//          geri alır).
// Neden:   Oyuncuya zor anda kullanabileceği küçük yardımlar vermek için. Denge simülasyonu
//          sınırsız geri almanın oyunu bozduğunu gösterdi; Nazar sadece oynayarak kazanılıyor.
// ============================================================================

using UnityEngine;

namespace MuhtarBey
{
    public enum ItemType { Dedikodu, Anket, Nazar, Muhur }

    /// <summary>Oyunlar arası kalıcı eşya sayıları (cihazda saklanır).</summary>
    public static class Inventory
    {
        private const string Prefix = "MuhtarBey.Esya.";
        public static event System.Action Changed;

        /// <summary>Oyun eşyasız başlar; eşyalar oynadıkça kazanılır (yıl sonu gazetesi, ileride reklam).</summary>
        public static void EnsureStarterPack() { }

        /// <summary>Eşyanın adı, ne işe yaradığı ve nasıl kazanıldığı (eşya penceresinde görünür).</summary>
        public static string Name(ItemType t) => t switch
        {
            ItemType.Dedikodu => "Rasim'in Dedikodusu",
            ItemType.Anket => "Mahalle Anketi",
            ItemType.Nazar => "Nazar Boncuğu",
            _ => "Muhtar Mührü",
        };

        public static string Description(ItemType t) => t switch
        {
            ItemType.Dedikodu => "Sonraki 3 kartta, kartı sürüklerken göstergenin artacağını (yeşil) ya da azalacağını (kırmızı) gösterir.",
            ItemType.Anket => "5 kart boyunca göstergelerin tam yüzdesini gösterir.",
            ItemType.Nazar => "Kendiliğinden çalışır: bir gösterge 0'a düşünce seni bir kez kurtarır, göstergeyi 15'e çıkarır.",
            _ => "Son haftayı geri alır. Oyun bittiğinde bile işe yarar.",
        };

        public const string HowToEarn = "Her yıl sonu gazetesiyle bir eşya kazanırsın.";

        /// <summary>Rastgele bir eşya ekler ve hangisi olduğunu döner.</summary>
        public static ItemType AddRandom()
        {
            var all = (ItemType[])System.Enum.GetValues(typeof(ItemType));
            var t = all[Random.Range(0, all.Length)];
            Add(t);
            return t;
        }

        /// <summary>
        /// Ödüllü reklamın vereceği eşya: Nazar ASLA reklamdan gelmez, sadece oynayarak (yıl sonu) kazanılır.
        /// Denge simülasyonu: reklam başına sınırsız can oyunu bozuyor; dönem başına 1 geri alma yeterli.
        /// </summary>
        public static ItemType AddAdReward()
        {
            var pool = new[] { ItemType.Dedikodu, ItemType.Anket, ItemType.Muhur };
            var t = pool[Random.Range(0, pool.Length)];
            Add(t);
            return t;
        }

        /// <summary>Test için: bütün eşyaları sıfırlar.</summary>
        public static void ResetAll()
        {
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType))) PlayerPrefs.DeleteKey(Prefix + t);
            PlayerPrefs.DeleteKey(Prefix + "Ilk");
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static int Count(ItemType t) => PlayerPrefs.GetInt(Prefix + t, 0);

        public static void Add(ItemType t, int n = 1) => Set(t, Count(t) + n);

        public static bool Use(ItemType t)
        {
            int c = Count(t);
            if (c <= 0) return false;
            Set(t, c - 1);
            return true;
        }

        private static void Set(ItemType t, int v)
        {
            PlayerPrefs.SetInt(Prefix + t, Mathf.Clamp(v, 0, 99));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
