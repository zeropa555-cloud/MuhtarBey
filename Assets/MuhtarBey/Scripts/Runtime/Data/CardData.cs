// ============================================================================
// Muhtar Bey: Mahalle Kararları · CardData.cs
// Mekanik: Tek bir kart: bir karakter, bir istek, iki cevap ve görünme koşulları
//          (ScriptableObject).
// Neden:   Kartları kodda değil veri dosyasında tutmak için: yeni kart = yeni dosya, kod değişmez.
// ============================================================================

using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Tek bir kart: bir karakter, bir istek, iki cevap.
    /// Yeni kart = yeni veri dosyası, kod değil.
    /// Oluşturmak için: Project penceresinde sağ tık > Create > Muhtar Bey > Kart
    /// </summary>
    [CreateAssetMenu(menuName = "Muhtar Bey/Kart", fileName = "Kart_")]
    public class CardData : ScriptableObject
    {
        [Tooltip("Kartı getiren karakter.")]
        public CharacterData character;

        [TextArea(3, 6)]
        [Tooltip("Karakterin isteği. En fazla 2 satır olsun.")]
        public string text;

        [Header("Sağa kaydır")]
        public Answer yes = new Answer { text = "Tamam" };

        [Header("Sola kaydır")]
        public Answer no = new Answer { text = "Olmaz" };

        [Header("Ne zaman çıkar")]
        [Tooltip("Kart hangi kariyer evresinde çıkar.")]
        public Evre evre = Evre.Muhtar;

        [Tooltip("İşaretliyse kart sadece başka bir kartın cevabıyla açılır (zincir kartı).")]
        public bool chainOnly;

        [Tooltip("İşaretliyse bir oyunda en fazla bir kez çıkar.")]
        public bool oneTime = true;

        [Min(0)]
        [Tooltip("Kartın en erken çıkabileceği hafta. 0 = her zaman.")]
        public int minWeek;

        [Range(1, 10)]
        [Tooltip("Çıkma sıklığı. 1 = nadir, 10 = çok sık.")]
        public int weight = 5;

        public Answer GetAnswer(bool isYes) => isYes ? yes : no;

        /// <summary>Kart sürüklenirken nokta yanacak mı: o yöndeki cevap bu göstergeyi değiştiriyor mu.</summary>
        public bool Affects(Stat stat, bool isYes) => GetAnswer(isYes).Affects(stat);

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (yes != null && yes.unlocks == this) yes.unlocks = null;
            if (no != null && no.unlocks == this) no.unlocks = null;
        }
#endif
    }
}
