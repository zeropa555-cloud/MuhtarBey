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
