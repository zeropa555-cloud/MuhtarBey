using UnityEngine;

namespace MuhtarBey
{
    public enum ItemType { Dedikodu, Anket, Nazar, Muhur }

    /// <summary>Oyunlar arası kalıcı eşya sayıları (cihazda saklanır).</summary>
    public static class Inventory
    {
        private const string Prefix = "MuhtarBey.Esya.";
        public static event System.Action Changed;

        /// <summary>İlk açılışta herkese birer tane.</summary>
        public static void EnsureStarterPack()
        {
            if (PlayerPrefs.GetInt(Prefix + "Ilk", 0) == 1) return;
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType))) Set(t, Count(t) + 1);
            PlayerPrefs.SetInt(Prefix + "Ilk", 1);
            PlayerPrefs.Save();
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
