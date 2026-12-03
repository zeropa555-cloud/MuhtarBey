// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyPortre.cs
// Mekanik: Editör aracı: Art/Characters klasöründeki ifade çizimlerini (normal, mutlu, kızgın, göz
//          kırpma, ağız) karakter verilerine bağlar.
// Neden:   Her karakterin 9 ifade sprite'ını tek tek sürüklemek yerine klasör adına göre otomatik
//          eşleştirmek için.
// ============================================================================

using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Art/Characters/{KarakterAdı}/ klasöründeki normal/happy/angry/blink/happy_mouth/angry_mouth/angry_blink/happy_blink/glance PNG'lerini
    /// karakter verilerine bağlar. Klasör adı: Türkçe harfsiz, boşluksuz ad (Ayşe Teyze → AyseTeyze).
    /// </summary>
    public static class MuhtarBeyPortre
    {
        private const string ArtDir = "Assets/MuhtarBey/Art/Characters";
        private const string CharDir = "Assets/MuhtarBey/Data/Characters";

        [MenuItem("Muhtar Bey/Kartlar/Portreleri Bağla (Art/Characters)", priority = 95)]
        public static void PortreleriBagla() => Bagla(true);

        /// <summary>Tek tuş kurulum için: pencere açmadan bağlar, bağlanan karakter sayısını döner.</summary>
        public static int Bagla(bool showDialog)
        {
            int linked = 0;
            var log = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterData", new[] { CharDir }))
            {
                var c = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid));
                if (c == null || string.IsNullOrEmpty(c.displayName)) continue;
                string dir = $"{ArtDir}/{Slug(c.displayName)}";
                if (!AssetDatabase.IsValidFolder(dir)) continue;

                Undo.RecordObject(c, "Portreleri Bağla");
                c.normal = Load(dir, "normal") ?? c.normal;
                c.happy = Load(dir, "happy") ?? c.happy;
                c.angry = Load(dir, "angry") ?? c.angry;
                c.blink = Load(dir, "blink") ?? c.blink;
                c.happyMouth = Load(dir, "happy_mouth") ?? c.happyMouth;
                c.angryMouth = Load(dir, "angry_mouth") ?? c.angryMouth;
                c.angryBlink = Load(dir, "angry_blink") ?? c.angryBlink;
                c.happyBlink = Load(dir, "happy_blink") ?? c.happyBlink;
                c.idleGlance = Load(dir, "glance") ?? c.idleGlance;
                if (c.autoCardColor && File.Exists($"{dir}/normal.png"))
                    c.cardColor = EdgeColor($"{dir}/normal.png");
                EditorUtility.SetDirty(c);
                linked++;
                log.AppendLine($"• {c.displayName}: {dir}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Muhtar Bey] {linked} karakterin portresi bağlandı.\n{log}");
            if (!showDialog) return linked;
            EditorUtility.DisplayDialog("Portreler", linked > 0
                ? $"{linked} karakter bağlandı:\n\n{log}"
                : $"Bağlanacak klasör bulunamadı.\nBeklenen: {ArtDir}/AyseTeyze/normal.png gibi.", "Tamam");
            return linked;
        }

        /// <summary>Portrenin sol ve sağ kenarından arka plan rengini alır, biraz koyulaştırır.</summary>
        private static Color EdgeColor(string path)
        {
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(File.ReadAllBytes(path))) { Object.DestroyImmediate(tex); return new Color(0f, 0f, 0f, 0f); }
            Color sum = Color.black; int n = 0;
            for (int y = (int)(tex.height * 0.3f); y < (int)(tex.height * 0.7f); y += 4)
                foreach (int x in new[] { 3, 6, tex.width - 4, tex.width - 7 })
                { sum += tex.GetPixel(x, y); n++; }
            Object.DestroyImmediate(tex);
            Color avg = sum / n;
            return new Color(avg.r * 0.85f, avg.g * 0.85f, avg.b * 0.85f, 1f);
        }

        private static Sprite Load(string dir, string name)
        {
            string path = $"{dir}/{name}.png";
            if (!File.Exists(path)) return null;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.maxTextureSize > 1024))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static string Slug(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                char c = ch switch
                {
                    'ç' => 'c', 'Ç' => 'C', 'ğ' => 'g', 'Ğ' => 'G', 'ı' => 'i', 'İ' => 'I',
                    'ö' => 'o', 'Ö' => 'O', 'ş' => 's', 'Ş' => 'S', 'ü' => 'u', 'Ü' => 'U', _ => ch
                };
                if (char.IsLetterOrDigit(c) && c < 128) sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
