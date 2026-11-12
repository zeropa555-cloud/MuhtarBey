using System;
using System.Collections.Generic;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>Kartın bir tarafı (evet ya da hayır): ekranda yazan cevap ve sonuçları.</summary>
    [Serializable]
    public class Answer
    {
        [Tooltip("Kart bu tarafa kaydırılırken bantta yazan cevap. Örnek: \"Tamam teyzem\"")]
        public string text;

        [Tooltip("Bu cevabın göstergelere etkisi. Genelde 1-3 gösterge.")]
        public List<StatEffect> effects = new List<StatEffect>();

        [Tooltip("Bu cevap verilirse ileride çıkacak zincir kart (boş bırakılabilir).")]
        public CardData unlocks;

        [Min(1)]
        [Tooltip("Zincir kart kaç hafta sonra çıksın.")]
        public int unlockAfterWeeks = 10;

        /// <summary>Bu cevap verilirse değişecek göstergeler (yönü değil, sadece hangileri).</summary>
        public bool Affects(Stat stat)
        {
            foreach (var e in effects)
                if (e.stat == stat && e.amount != 0) return true;
            return false;
        }
    }
}
