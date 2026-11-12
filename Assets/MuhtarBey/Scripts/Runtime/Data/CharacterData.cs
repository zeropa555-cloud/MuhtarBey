using UnityEngine;

namespace MuhtarBey
{
    /// <summary>Mahalle karakteri. Bir kez tanımlanır, bütün kartlarında kullanılır.</summary>
    [CreateAssetMenu(menuName = "Muhtar Bey/Karakter", fileName = "Karakter_")]
    public class CharacterData : ScriptableObject
    {
        [Tooltip("Kartta görünen ad. Örnek: Ayşe Teyze")]
        public string displayName;

        [Header("Portreler (çizimler gelince doldurulacak)")]
        public Sprite normal;
        public Sprite happy;
        public Sprite angry;

        [TextArea(2, 4)]
        [Tooltip("Yazarken akılda tutmak için: kim, nasıl konuşur. Oyunda görünmez.")]
        public string writerNote;

        /// <summary>Kartın gidişatına göre ifade seçer; çizim yoksa normal portreye düşer.</summary>
        public Sprite GetPortrait(int mood)
        {
            if (mood > 0 && happy != null) return happy;
            if (mood < 0 && angry != null) return angry;
            return normal;
        }
    }
}
