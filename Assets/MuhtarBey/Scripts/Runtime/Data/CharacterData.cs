// ============================================================================
// Muhtar Bey: Mahalle Kararları · CharacterData.cs
// Mekanik: Karakter verisi: ad, renk, ifade portreleri (normal, mutlu, kızgın, göz kırpma, ağız) ve
//          ses tonu.
// Neden:   Aynı karakteri onlarca kartta tekrar kullanmak ve çizimlerini tek yerden değiştirmek
//          için.
// ============================================================================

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
        [Tooltip("Göz kırpma katmanı: portreyle aynı boyutta, sadece göz kapakları çizili şeffaf PNG. Boşsa göz kırpmaz.")]
        public Sprite blink;
        [Tooltip("Gülme katmanı: mutlu portrenin üstüne konan kapalı ağız (şeffaf PNG). Mutluyken ağız açılıp kapanır. Boşsa ağız sabit kalır.")]
        public Sprite happyMouth;
        [Tooltip("Söylenme katmanı: kızgın portrenin üstüne konan kapalı ağız (şeffaf PNG). Kızgınken ağız açılıp kapanır.")]
        public Sprite angryMouth;
        [Tooltip("Kızgın yüzün göz kırpma katmanı (kısık gözlere uyan kapaklar). Boşsa kızgınken göz kırpmaz.")]
        public Sprite angryBlink;
        [Tooltip("Mutlu yüzün göz kırpma katmanı (mutluyken gözleri açık kalan karakterler için). Boşsa mutluyken göz kırpmaz.")]
        public Sprite happyBlink;
        [Tooltip("Boştayken ara sıra görünen katman (örn. gözleri yana kaydırma). Boşsa yok.")]
        public Sprite idleGlance;

        [Header("Kart rengi")]
        [Tooltip("Kartın zemin rengi (portrenin etrafındaki kenar). Açıksa 'Portreleri Bağla' bunu portrenin arka planından otomatik alır.")]
        public bool autoCardColor = true;
        [Tooltip("Alfa 0 ise varsayılan kart rengi (kökboya kırmızısı) kullanılır.")]
        public Color cardColor = new Color(0f, 0f, 0f, 0f);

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
