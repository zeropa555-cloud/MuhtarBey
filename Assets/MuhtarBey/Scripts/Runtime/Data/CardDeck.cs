// ============================================================================
// Muhtar Bey: Mahalle Kararları · CardDeck.cs
// Mekanik: Oyundaki tüm kartların listesi (deste).
// Neden:   GameManager'ın kartlara tek bir referansla ulaşması ve desteyi editör aracıyla
//          güncellemek için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>Oyunda çıkabilecek bütün kartlar. Muhtar Bey > Kartlar > Desteyi Güncelle ile otomatik doldurulur.</summary>
    [CreateAssetMenu(menuName = "Muhtar Bey/Deste", fileName = "Deste")]
    public class CardDeck : ScriptableObject
    {
        public List<CardData> cards = new List<CardData>();
    }
}
