// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyBuild.cs
// Mekanik: Editör aracı: tek tıkla Android test APK'sı üretir, istenirse USB ile telefona yükler.
// Neden:   Oyunu her seferinde Build Settings'e girmeden gerçek telefonda denemek ve performansı
//          (FPS) cihazda ölçmek için.
// ============================================================================

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Telefonda denemek için tek tıkla Android test APK'sı.
    /// Çıktılar proje klasöründeki Builds/Android içine gider (Git'e gitmez).
    /// </summary>
    public static class MuhtarBeyBuild
    {
        private const string OutDir = "Builds/Android";

        [MenuItem("Muhtar Bey/Build/Test APK Oluştur", priority = 200)]
        public static void TestApk() => Build(false, true);

        [MenuItem("Muhtar Bey/Build/Test APK Oluştur ve Telefona Yükle (USB)", priority = 201)]
        public static void TestApkAndRun() => Build(true, true);

        /// <summary>Development'sız: köşede "Development Build" yazısı yok, profiler yok, gerçek hız.
        /// Oyuncu ne görecekse onu görmek ve performansı ölçmek için.</summary>
        [MenuItem("Muhtar Bey/Build/Gerçek Hız APK (Development'sız)", priority = 210)]
        public static void ReleaseApk() => Build(false, false);

        [MenuItem("Muhtar Bey/Build/Gerçek Hız APK ve Telefona Yükle (USB)", priority = 211)]
        public static void ReleaseApkAndRun() => Build(true, false);

        [MenuItem("Muhtar Bey/Build/Build Klasörünü Aç", priority = 220)]
        public static void OpenFolder()
        {
            Directory.CreateDirectory(OutDir);
            EditorUtility.RevealInFinder(Path.GetFullPath(OutDir));
        }

        private static void Build(bool installToPhone, bool development)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUtility.DisplayDialog("Platform Android değil",
                        "Build için Android platformuna geçmek gerekiyor. Geçiş birkaç dakika sürebilir.",
                        "Android'e geç", "İptal"))
                    return;
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError("[Muhtar Bey] Android'e geçilemedi. Unity Hub'dan Android Build Support modülü kurulu mu kontrol et.");
                    return;
                }
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("Build'de sahne yok",
                    "Önce Muhtar Bey > Kurulum > 4 - Ana Sahneyi Kur'u çalıştır.", "Tamam");
                return;
            }
            if (!scenes[0].EndsWith("Main.unity"))
                Debug.LogWarning("[Muhtar Bey] Build'deki ilk sahne Main.unity değil: " + scenes[0] + ". Oyun bu sahneyle açılacak.");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            PrepareAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false; // test için APK; Play Store'a AAB ayrıca çıkarılacak

            Directory.CreateDirectory(OutDir);
            string path = Path.Combine(OutDir, $"MuhtarBey_{(development ? "test" : "gercek")}_{DateTime.Now:yyyyMMdd_HHmm}.apk");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = (development ? BuildOptions.Development : BuildOptions.None)
                          | (installToPhone ? BuildOptions.AutoRunPlayer : BuildOptions.None)
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Muhtar Bey] {(development ? "Test" : "Gerçek hız")} APK hazır: {path} " +
                          $"({summary.totalSize / 1048576f:0.0} MB, {summary.totalTime.TotalSeconds:0} sn)" +
                          (installToPhone ? " — telefona yükleniyor." : ""));
                if (!installToPhone) EditorUtility.RevealInFinder(Path.GetFullPath(path));
            }
            else
            {
                Debug.LogError($"[Muhtar Bey] Build başarısız ({summary.result}), {summary.totalErrors} hata. " +
                               "Konsoldaki kırmızı satırları Claude'a yapıştır.");
            }
        }

        /// <summary>Google Play'in istediği ayarlar: IL2CPP ve 64 bit (ARM64).</summary>
        private static void PrepareAndroidSettings()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;

            if (PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
                Debug.Log("[Muhtar Bey] Scripting Backend IL2CPP yapıldı (Google Play 64 bit istiyor).");
            }

            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            {
                PlayerSettings.Android.targetArchitectures |= AndroidArchitecture.ARM64;
                Debug.Log("[Muhtar Bey] ARM64 mimarisi eklendi.");
            }
        }
    }
}
