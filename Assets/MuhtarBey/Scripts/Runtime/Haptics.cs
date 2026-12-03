// ============================================================================
// Muhtar Bey: Mahalle Kararları · Haptics.cs
// Mekanik: Karar verirken ve gösterge değişirken kısa, milisaniye ayarlı titreşim.
// Neden:   Android'in hazır titreşimi çok uzun ve sert; mobilde kaydırma hissini güçlendirmek için
//          kısa ve hafif bir titreşim gerekiyordu.
// ============================================================================

using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Kısa titreşim. Android'de milisaniye ayarlı (Handheld.Vibrate çok uzun ve sert),
    /// editörde ve iOS'ta sessizce geçer / varsayılan titreşimi kullanır.
    /// </summary>
    public static class Haptics
    {
        private const string PrefKey = "MuhtarBey.Titresim";
        private static bool neverTrue; // Unity'nin VIBRATE iznini eklemesi için Handheld.Vibrate referansı

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Hafif dokunuş: kart atma (15-25 ms).</summary>
        public static void Light() => Vibrate(18, 90);

        /// <summary>Orta: önemli an (gazete, büyük değişim).</summary>
        public static void Medium() => Vibrate(35, 160);

        /// <summary>Güçlü: oyun sonu.</summary>
        public static void Heavy() => Vibrate(120, 255);

        public static void Vibrate(long ms, int amplitude)
        {
            if (neverTrue) Handheld.Vibrate();
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                        {
                            using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, Mathf.Clamp(amplitude, 1, 255)))
                                vibrator.Call("vibrate", oneShot);
                        }
                        else vibrator.Call("vibrate", ms);
                    }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Muhtar Bey] Titreşim çalışmadı: " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            if (ms >= 60) Handheld.Vibrate();
#endif
        }
    }
}
