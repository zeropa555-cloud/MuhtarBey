// ============================================================================
// Muhtar Bey: Mahalle Kararları · StatEffect.cs
// Mekanik: Bir cevabın tek bir göstergeye etkisi (hangi gösterge, ne kadar).
// Neden:   Etkileri kart verisinde liste olarak yazabilmek ve denge aracında toplayabilmek için.
// ============================================================================

using System;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>Bir cevabın tek bir göstergeye etkisi. Örnek: Halk +10.</summary>
    [Serializable]
    public struct StatEffect
    {
        public Stat stat;

        [Range(-30, 30)]
        [Tooltip("Göstergeye eklenecek değer. Çoğu kartta -20 ile +20 arası.")]
        public int amount;

        public override string ToString() => $"{stat} {(amount >= 0 ? "+" : "")}{amount}";
    }
}
