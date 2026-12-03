// ============================================================================
// Muhtar Bey: Mahalle Kararları · Evre.cs
// Mekanik: Kariyer evreleri: Muhtar → Belediye Başkanı → Milletvekili → Bakan → gizli evre.
// Neden:   Kartların hangi evrede çıkacağını veriyle belirlemek için.
// ============================================================================

namespace MuhtarBey
{
    /// <summary>Kariyer basamakları. Bir kart sadece kendi evresinde çıkar.</summary>
    public enum Evre
    {
        Muhtar,
        BelediyeBaskani,
        Milletvekili,
        Bakan,
        Gizli
    }
}
