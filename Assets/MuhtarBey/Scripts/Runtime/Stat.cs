// ============================================================================
// Muhtar Bey: Mahalle Kararları · Stat.cs
// Mekanik: 4 göstergenin adları (Halk, Kasa, Belediye, Huzur).
// Neden:   Göstergeleri metin yerine enum ile tutup kart verilerinde yazım hatasını önlemek için.
// ============================================================================

namespace MuhtarBey
{
    /// <summary>Muhtarın dengede tutması gereken 4 gösterge.</summary>
    public enum Stat
    {
        Halk,
        Kasa,
        Belediye,
        Huzur
    }
}
