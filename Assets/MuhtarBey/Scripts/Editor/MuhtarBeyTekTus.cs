// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyTekTus.cs
// Mekanik: Editör aracı: son eklenen tüm kurulum adımlarını sırayla çalıştıran tek tuş (Yenilikleri
//          Uygula).
// Neden:   Yeni dosyalar geldiğinde hangi menüye basılacağını düşünmeden projeyi güncel tutmak
//          için.
// ============================================================================

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Tek tuş: son eklenen her şeyi sırayla uygular. Ne zaman yeni dosya gelse bu menüye basmak yeter.
    /// Elle yaptığın kart ince ayarlarına dokunmaz (tasarım bir kez uygulandıysa).
    /// </summary>
    public static class MuhtarBeyTekTus
    {
        private const string ScenePath = "Assets/MuhtarBey/Scenes/Main.unity";

        [MenuItem("Muhtar Bey/Kurulum/Yenilikleri Uygula (tek tuş)", priority = 1)]
        public static void YenilikleriUygula()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Önce Play'i kapat", "Oyun çalışırken uygulanamaz. Play'i kapatıp tekrar dene.", "Tamam");
                return;
            }
            if (!EditorUtility.DisplayDialog("Yenilikleri uygula",
                    "Sırayla yapılacaklar:\n\n" +
                    "1. Kartlar CSV'den aktarılır (Data/Kartlar.csv)\n" +
                    "2. Karakter portreleri bağlanır (Art/Characters)\n" +
                    "3. Kart tasarımı, ikonlar ve kilim bordürü tamamlanır\n" +
                    "4. Mahalle Grubu, gazete, eşyalar, ana menü ve Reigns menüsü kurulur (yoksa)\n" +
                    "5. Sahne kaydedilir\n\n" +
                    "Kartta elle yaptığın konum ayarları korunur.",
                    "Uygula", "İptal"))
                return;

            // Ana sahne açık olsun
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                {
                    EditorUtility.DisplayDialog("Ana sahne yok", "Önce 'Hepsini Kur' ya da '4 - Ana Sahneyi Kur'u çalıştır.", "Tamam");
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath);
            }

            try
            {
                EditorUtility.DisplayProgressBar("Muhtar Bey", "Kartlar aktarılıyor...", 0.1f);
                MuhtarBeyIcerik.ImportCsv(MuhtarBeyIcerik.CsvPath, false);

                EditorUtility.DisplayProgressBar("Muhtar Bey", "Portreler bağlanıyor...", 0.5f);
                int portraits = MuhtarBeyPortre.Bagla(false);

                EditorUtility.DisplayProgressBar("Muhtar Bey", "Tasarım tamamlanıyor...", 0.8f);
                bool layout = MuhtarBeyTasarim.Uygula(false);

                EditorUtility.DisplayProgressBar("Muhtar Bey", "Mahalle Grubu kuruluyor...", 0.9f);
                bool haber = MuhtarBeyHaber.Kur(false);
                bool gazete = MuhtarBeyHaber.GazeteKur(false);
                bool serit = MuhtarBeyHaber.SeritleriUygula();
                bool sonlar = MuhtarBeyHaber.SonlariBagla();
                bool esya = MuhtarBeyHaber.EsyaKur(false);
                bool menu = MuhtarBeyMenu.MenuKur(false);
                bool reigns = MuhtarBeyReignsMenu.Kur(false);

                EditorSceneManager.SaveOpenScenes();
                AssetDatabase.SaveAssets();

                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("Hazır",
                    "Kartlar aktarıldı.\n" +
                    $"{portraits} karakterin portresi bağlandı.\n" +
                    (layout ? "Kart tasarımı uygulandı.\n" : "Kart tasarımı zaten vardı, ayarlarına dokunulmadı.\n") +
                    (haber ? "Mahalle Grubu mesaj balonu kuruldu.\n" : "") +
                    (gazete ? "Yıl sonu gazetesi kuruldu.\n" : "") +
                    (serit ? "Gösterge şeritleri yenilendi.\n" : "") +
                    (sonlar ? "Oyun sonu sahneleri bağlandı.\n" : "") +
                    (esya ? "Eşya çubuğu kuruldu.\n" : "") +
                    (menu ? "Ana menü kuruldu.\n" : "") +
                    (reigns ? "Reigns menüsü kuruldu (mahalle şeridi + hedef panosu).\n" : "") +
                    "\nPlay'e basabilirsin.", "Tamam");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
