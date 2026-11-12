using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Oyun açılırken bir kez çalışır; sahneye eklemeye gerek yok.
    /// Android varsayılan olarak 30 FPS'e kilitler, kart kaydırması bu yüzden hantal hissettirir.
    /// </summary>
    public static class AppSettings
    {
        public const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
