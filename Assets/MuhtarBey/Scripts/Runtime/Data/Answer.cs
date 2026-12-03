// ============================================================================
// Muhtar Bey: Mahalle Kararları · Answer.cs
// Mekanik: Kartın bir tarafı (evet ya da hayır): bantta yazan cevap, göstergelere etkileri, birkaç
//          hafta sonra açtığı zincir kart, gecikmeli sonuç mesajı ve gazete başlığı.
// Neden:   Kararların hemen değil haftalar sonra geri dönmesi (zincir kartlar) Reigns tarzı
//          hikâyenin temeli; hepsini tek veri yapısında tutmak için.
// ============================================================================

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

        [TextArea(2, 3)]
        [Tooltip("Bu cevaptan hemen sonra çıkan kısa sonuç kartı. Boş bırakılırsa sonuç kartı çıkmaz.")]
        public string result;

        [Min(0)]
        [Tooltip("Mahalle Grubu mesajı kaç hafta sonra gelsin. 0 = hemen. Gecikince mesajın üstünde \"N hafta önce ... demiştin\" yazar.")]
        public int resultAfterWeeks;

        [Tooltip("İsteğe bağlı gazete manşeti (yıl sonu MAHALLE POSTASI). Örnek: \"Muhtarın hapşırığı viral oldu!\" Boşsa mesajın kendisi manşet olur.")]
        public string headline;

        /// <summary>Bu cevap verilirse değişecek göstergeler (yönü değil, sadece hangileri).</summary>
        public bool Affects(Stat stat)
        {
            foreach (var e in effects)
                if (e.stat == stat && e.amount != 0) return true;
            return false;
        }
    }
}
