// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyMenu.cs
// Mekanik: Editör aracı: ana menüyü (açılış logosu, yükleme yazıları, ayarlar ve karakterler
//          pencereleri) sahneye kurar; test kayıtlarını açar, ilk açılışı sıfırlar.
// Neden:   Menü düzenini kodla kurup bağlantıları otomatik tazelemek, menü görünümünü ise elle
//          ayarlayabilmek için.
// ============================================================================

using MuhtarBey.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Ana menüyü sahneye kurar: açılış (logo + yükleme yazıları), menü parçaları (logo, bilgi yazısı, butonlar),
    /// ayarlar ve karakterler pencereleri. Menü kartının kendisi oyunun kartıdır (GameManager gösterir).
    /// Bir kez kurulduktan sonra elle yaptığın ayarlara dokunmaz, sadece bağlantıları tazeler.
    /// </summary>
    public static class MuhtarBeyMenu
    {
        private const string UiDir = "Assets/MuhtarBey/Art/UI";
        private static readonly Color Cream = new Color(0.961f, 0.937f, 0.890f);
        private static readonly Color Navy = new Color(0.133f, 0.212f, 0.400f);
        private static readonly Color Mustard = new Color(0.851f, 0.627f, 0.180f);
        private static readonly Color Ink = new Color(0.20f, 0.18f, 0.16f);

        /// <summary>Hanım'ın tanıtımı, galeri, rekor ve eşyalar sıfırlanır: oyun ilk kez açılıyormuş gibi olur.</summary>
        /// <summary>Her oyun sonunun yazıldığı oyun_kayitlari.csv dosyasının klasörünü açar.</summary>
        [MenuItem("Muhtar Bey/Test/Oyun Kayıtlarını Aç (denge)", priority = 2)]
        public static void KayitlariAc()
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, "oyun_kayitlari.csv");
            if (System.IO.File.Exists(path)) EditorUtility.RevealInFinder(path);
            else EditorUtility.DisplayDialog("Kayıt yok", "Henüz biten oyun yok. Bir oyun bitince her sonuç bu dosyaya yazılır:\n" + path, "Tamam");
        }

        [MenuItem("Muhtar Bey/Test/İlk Açılışı Sıfırla", priority = 1)]
        public static void IlkAcilisiSifirla()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Önce Play'i kapat", "Sıfırlamak için Play'i kapatıp tekrar dene.", "Tamam");
                return;
            }
            PlayerPrefs.DeleteKey("MuhtarBey.GirisTamam");
            PlayerPrefs.DeleteKey("MuhtarBey.Donem");
            PlayerPrefs.DeleteKey("MuhtarBey.EnUzun");
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType)))
            {
                PlayerPrefs.DeleteKey("MuhtarBey.Esya." + t);
                PlayerPrefs.DeleteKey("MuhtarBey.EsyaAnlatildi." + t);
            }
            PlayerPrefs.DeleteKey("MuhtarBey.Esya.Ilk");
            foreach (var guid in AssetDatabase.FindAssets("t:CharacterData"))
            {
                var c = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null) PlayerPrefs.DeleteKey("MuhtarBey.Tanisildi." + c.displayName);
            }
            PlayerPrefs.Save();
            Debug.Log("[Muhtar Bey] İlk açılış sıfırlandı: Play'e basınca açılış, sonra Hanım'ın tanıtımı gelir.");
            EditorUtility.DisplayDialog("Sıfırlandı", "Play'e bas: önce açılış, sonra Hanım'ın tanıtım kartları gelecek.\nGaleri, rekor ve eşyalar da sıfırlandı.", "Tamam");
        }

        [MenuItem("Muhtar Bey/Kurulum/Ana Menüyü Kur", priority = 35)]
        public static void MenuMenu() => MenuKur(true);

        public static bool MenuKur(bool showDialog)
        {
            var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            var canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            var safe = GameObject.Find("SafeArea")?.transform;
            if (manager == null || canvas == null || safe == null)
            {
                Debug.LogError("[Muhtar Bey] GameManager, Canvas ya da SafeArea bulunamadı; ana menü kurulamadı.");
                return false;
            }

            var logo = LoadSprite("logo.png");
            var scene = LoadSprite("menu_sahne.png", 1024);
            UygulamaIkonu();

            var existing = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Bagla(manager, existing, scene);
                EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
                return false;
            }
            if (logo == null) { Debug.LogError("[Muhtar Bey] Art/UI/logo.png yok."); return false; }

            TMP_FontAsset font = null;
            var week = GameObject.Find("WeekCounter")?.GetComponent<TMP_Text>();
            if (week != null) font = week.font;
            var pill = AssetDatabase.LoadAssetAtPath<Sprite>(UiDir + "/haber_etiket.png");

            // ───── Kök ─────
            var root = NewRect(safe, "AnaMenu");
            Stretch(root);
            var menu = root.gameObject.AddComponent<MainMenu>();

            var content = NewRect(root, "MenuIcerik");
            Stretch(content);

            var logoImg = NewImage(content, "Logo", logo, Color.white);
            logoImg.preserveAspect = true; logoImg.raycastTarget = false;
            var lrt = logoImg.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 1f); lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, -30f); lrt.sizeDelta = new Vector2(760f, 296f);

            var info = NewText(content, "Bilgi", font, 34f, Ink, FontStyles.Normal);
            var irt = info.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0f); irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(0f, 190f); irt.sizeDelta = new Vector2(940f, 110f);
            info.text = "İlk dönemin, hayırlı olsun muhtarım.";

            var row = NewRect(content, "Butonlar");
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f); row.pivot = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = new Vector2(0f, 400f); row.sizeDelta = new Vector2(960f, 90f);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24f; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = h.childForceExpandHeight = false;
            var bChars = NewButton(row, "Karakterler", "Karakterler", pill, Navy, Color.white, font, new Vector2(290f, 82f));
            var bEnds = NewButton(row, "Sonlar", "Sonlar · yakında", pill, Navy, Color.white, font, new Vector2(290f, 82f));
            var bSet = NewButton(row, "Ayarlar", "Ayarlar", pill, Navy, Color.white, font, new Vector2(290f, 82f));

            // ───── Ayarlar penceresi ─────
            var setPanel = Modal(canvas.transform, "AyarlarPenceresi", new Vector2(760f, 640f), out var setBox);
            var setTitle = NewText(setBox, "Baslik", font, 54f, Navy, FontStyles.Bold);
            Top(setTitle.rectTransform, -40f, 80f); setTitle.text = "Ayarlar";
            var bSound = NewButton(setBox, "Ses", "Ses: Açık", pill, Navy, Color.white, font, new Vector2(560f, 110f));
            Place(bSound, 70f);
            var bVib = NewButton(setBox, "Titresim", "Titreşim: Açık", pill, Navy, Color.white, font, new Vector2(560f, 110f));
            Place(bVib, -70f);
            var bSetClose = NewButton(setBox, "Kapat", "Kapat", pill, Mustard, Navy, font, new Vector2(360f, 96f));
            Place(bSetClose, -230f);

            // ───── Karakterler penceresi ─────
            var chPanel = Modal(canvas.transform, "KarakterlerPenceresi", Vector2.zero, out var chBox);
            chBox.anchorMin = Vector2.zero; chBox.anchorMax = Vector2.one;
            chBox.offsetMin = new Vector2(50f, 160f); chBox.offsetMax = new Vector2(-50f, -160f);
            var chTitle = NewText(chBox, "Baslik", font, 54f, Navy, FontStyles.Bold);
            Top(chTitle.rectTransform, -30f, 80f); chTitle.text = "Mahallenin sakinleri";

            var scroll = NewRect(chBox, "Liste");
            scroll.anchorMin = Vector2.zero; scroll.anchorMax = Vector2.one;
            scroll.offsetMin = new Vector2(30f, 150f); scroll.offsetMax = new Vector2(-30f, -130f);
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
            var viewport = NewImage(scroll, "Viewport", null, Color.white);
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.color = new Color(1f, 1f, 1f, 0.004f); // tıklama yakalasın, görünmesin
            var grid = NewRect(viewport.rectTransform, "Izgara");
            grid.anchorMin = new Vector2(0f, 1f); grid.anchorMax = new Vector2(1f, 1f); grid.pivot = new Vector2(0.5f, 1f);
            grid.anchoredPosition = Vector2.zero; grid.sizeDelta = Vector2.zero;
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(270f, 330f); gl.spacing = new Vector2(24f, 24f);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
            gl.childAlignment = TextAnchor.UpperCenter; gl.padding = new RectOffset(0, 0, 10, 10);
            var fit = grid.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = viewport.rectTransform; sr.content = grid;

            var bChClose = NewButton(chBox, "Kapat", "Kapat", pill, Mustard, Navy, font, new Vector2(360f, 96f));
            var crt = (RectTransform)bChClose.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f); crt.anchoredPosition = new Vector2(0f, 80f);

            // ───── Açılış ─────
            var splash = NewImage(canvas.transform, "Acilis", null, Cream);
            Stretch(splash.rectTransform);
            var cg = splash.gameObject.AddComponent<CanvasGroup>();
            var sLogo = NewImage(splash.transform, "Logo", logo, Color.white);
            sLogo.preserveAspect = true; sLogo.raycastTarget = false;
            sLogo.rectTransform.anchorMin = sLogo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sLogo.rectTransform.anchoredPosition = new Vector2(0f, 120f); sLogo.rectTransform.sizeDelta = new Vector2(900f, 350f);
            var line = NewText(splash.transform, "Yukleniyor", font, 44f, Navy, FontStyles.Italic);
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -170f); line.rectTransform.sizeDelta = new Vector2(940f, 80f);
            line.text = "Çay demleniyor…";
            splash.transform.SetAsLastSibling();

            // ───── Bağla ─────
            var so = new SerializedObject(menu);
            so.FindProperty("splash").objectReferenceValue = cg;
            so.FindProperty("splashLine").objectReferenceValue = line;
            so.FindProperty("menuRoot").objectReferenceValue = content.gameObject;
            so.FindProperty("infoText").objectReferenceValue = info;
            so.FindProperty("charactersButton").objectReferenceValue = bChars;
            so.FindProperty("endingsButton").objectReferenceValue = bEnds;
            so.FindProperty("settingsButton").objectReferenceValue = bSet;
            so.FindProperty("settingsPanel").objectReferenceValue = setPanel;
            so.FindProperty("soundButton").objectReferenceValue = bSound;
            so.FindProperty("soundLabel").objectReferenceValue = bSound.GetComponentInChildren<TMP_Text>();
            so.FindProperty("vibrationButton").objectReferenceValue = bVib;
            so.FindProperty("vibrationLabel").objectReferenceValue = bVib.GetComponentInChildren<TMP_Text>();
            so.FindProperty("settingsClose").objectReferenceValue = bSetClose;
            so.FindProperty("charactersPanel").objectReferenceValue = chPanel;
            so.FindProperty("charactersGrid").objectReferenceValue = grid;
            so.FindProperty("charactersClose").objectReferenceValue = bChClose;
            so.ApplyModifiedPropertiesWithoutUndo();

            Bagla(manager, menu, scene);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Ana menü");
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Debug.Log("[Muhtar Bey] Ana menü kuruldu: açılış, menü kartı, ayarlar ve karakterler.");
            if (showDialog) EditorUtility.DisplayDialog("Ana menü", "Ana menü kuruldu. Yerleri Hierarchy > SafeArea > AnaMenu altından elle ayarlayabilirsin.", "Tamam");
            return true;
        }

        /// <summary>GameManager'a menüyü ve sahneyi, menüye de gizlenecek oyun parçalarını bağlar.</summary>
        private static void Bagla(GameManager manager, MainMenu menu, Sprite scene)
        {
            var so = new SerializedObject(manager);
            so.FindProperty("mainMenu").objectReferenceValue = menu;
            if (scene != null) so.FindProperty("menuScene").objectReferenceValue = scene;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);

            var mo = new SerializedObject(menu);
            // Karakter penceresinin başlığı (sayaç için) ve kilitli kart görseli
            var title = mo.FindProperty("charactersTitle");
            if (title != null && title.objectReferenceValue == null)
            {
                var panel = mo.FindProperty("charactersPanel").objectReferenceValue as GameObject;
                var t = panel != null ? panel.transform.Find("Kutu/Baslik")?.GetComponent<TMP_Text>() : null;
                if (t != null) { title.objectReferenceValue = t; mo.ApplyModifiedPropertiesWithoutUndo(); }
            }
            var back = LoadSprite("kart_arkasi.png", 1024);
            if (back != null)
            {
                var ls = mo.FindProperty("lockedSprite");
                if (ls.objectReferenceValue != back) { ls.objectReferenceValue = back; mo.ApplyModifiedPropertiesWithoutUndo(); }
                var card = Object.FindFirstObjectByType<CardView>(FindObjectsInactive.Include);
                if (card != null)
                {
                    var co = new SerializedObject(card);
                    var bs = co.FindProperty("backSprite");
                    if (bs != null && bs.objectReferenceValue != back)
                    {
                        bs.objectReferenceValue = back; co.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(card);
                        Debug.Log("[Muhtar Bey] Kart arkası bağlandı: kartlar artık dönerek açılıyor.");
                    }
                }
            }
            AcilisGuncelle(mo);
            var hide = mo.FindProperty("hideDuringMenu");
            if (hide.arraySize == 0)
            {
                var parts = new[] { GameObject.Find("TopBar"), GameObject.Find("EsyaCubugu") };
                int n = 0; foreach (var p in parts) if (p != null) n++;
                hide.arraySize = n; int i = 0;
                foreach (var p in parts) if (p != null) hide.GetArrayElementAtIndex(i++).objectReferenceValue = p;
                mo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menu);
            }
        }

        /// <summary>Açılış: logo parıltısı, "Başlamak için dokun" yazısı ve dönen yükleme simgesi (yoksa ekler).</summary>
        private static void AcilisGuncelle(SerializedObject mo)
        {
            var cg = mo.FindProperty("splash").objectReferenceValue as CanvasGroup;
            if (cg == null) return;
            var splash = cg.transform;
            var font = (mo.FindProperty("splashLine").objectReferenceValue as TMP_Text)?.font;
            bool changed = false;

            var logo = splash.Find("Logo")?.GetComponent<Image>();
            if (logo != null && mo.FindProperty("splashLogo").objectReferenceValue == null)
            {
                mo.FindProperty("splashLogo").objectReferenceValue = logo; changed = true;
            }
            if (logo != null && logo.GetComponent<Mask>() == null)
            {
                var m = logo.gameObject.AddComponent<Mask>(); m.showMaskGraphic = true;
            }
            if (logo != null && logo.transform.Find("Parilti") == null)
            {
                var shine = NewImage(logo.transform, "Parilti", null, new Color(1f, 1f, 1f, 0.45f));
                shine.raycastTarget = false;
                var r = shine.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(110f, 900f);
                r.localRotation = Quaternion.Euler(0f, 0f, -22f);
                shine.gameObject.SetActive(false);
                mo.FindProperty("splashShine").objectReferenceValue = r; changed = true;
            }
            if (splash.Find("Dokun") == null)
            {
                var tap = NewText(splash, "Dokun", font, 40f, Navy, FontStyles.Bold);
                tap.rectTransform.anchorMin = tap.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                tap.rectTransform.anchoredPosition = new Vector2(0f, 260f); tap.rectTransform.sizeDelta = new Vector2(900f, 80f);
                tap.text = "Başlamak için dokun";
                mo.FindProperty("tapText").objectReferenceValue = tap; changed = true;
            }
            var spinSprite = LoadSprite("yukleme.png", 512) ?? AssetDatabase.LoadAssetAtPath<Sprite>(UiDir + "/ikon_huzur.png");
            var spin = splash.Find("Donen")?.GetComponent<Image>();
            if (spin == null)
            {
                spin = NewImage(splash, "Donen", spinSprite, Color.white);
                spin.preserveAspect = true; spin.raycastTarget = false;
                spin.rectTransform.anchorMin = spin.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                spin.rectTransform.anchoredPosition = new Vector2(0f, -280f); spin.rectTransform.sizeDelta = new Vector2(110f, 110f);
                mo.FindProperty("spinner").objectReferenceValue = spin.rectTransform; changed = true;
            }
            else if (spinSprite != null && spin.sprite != spinSprite && spinSprite.name == "yukleme")
            {
                spin.sprite = spinSprite; EditorUtility.SetDirty(spin);
                Debug.Log("[Muhtar Bey] Yükleme simgesi güncellendi (yukleme.png).");
            }
            if (changed)
            {
                mo.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[Muhtar Bey] Açılış güncellendi: parıltı, 'Başlamak için dokun' ve dönen simge.");
            }
        }

        /// <summary>Art/UI/app_ikon.png → uygulamanın varsayılan ikonu.</summary>
        private static void UygulamaIkonu()
        {
            string path = UiDir + "/app_ikon.png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            if (imp.textureType != TextureImporterType.Default || imp.maxTextureSize < 1024 || imp.textureCompression != TextureImporterCompression.Uncompressed)
            {
                imp.textureType = TextureImporterType.Default;
                imp.maxTextureSize = 1024;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return;
            var cur = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (cur != null && cur.Length > 0 && cur[0] == tex) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            Debug.Log("[Muhtar Bey] Uygulama ikonu ayarlandı (Art/UI/app_ikon.png).");
        }

        // ───── Yardımcılar ─────
        private static Sprite LoadSprite(string file, int maxSize = 2048)
        {
            string path = UiDir + "/" + file;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled || imp.maxTextureSize != maxSize)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.maxTextureSize = maxSize;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject Modal(Transform canvas, string name, Vector2 boxSize, out RectTransform box)
        {
            var dim = NewImage(canvas, name, null, new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform);
            var b = NewImage(dim.transform, "Kutu", null, Cream);
            box = b.rectTransform;
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f); box.sizeDelta = boxSize;
            var o = b.gameObject.AddComponent<Outline>(); o.effectColor = Navy; o.effectDistance = new Vector2(6f, -6f);
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        private static Button NewButton(Transform parent, string name, string label, Sprite sprite, Color bg, Color fg, TMP_FontAsset font, Vector2 size)
        {
            var img = NewImage(parent, name, sprite, bg);
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.rectTransform.sizeDelta = size;
            var btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
            var t = NewText(img.transform, "Yazi", font, size.y * 0.38f, fg, FontStyles.Bold);
            Stretch(t.rectTransform); t.text = label;
            return btn;
        }

        private static void Place(Button b, float y)
        {
            var r = (RectTransform)b.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.anchoredPosition = new Vector2(0f, y);
        }

        private static void Top(RectTransform r, float y, float h)
        {
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, y); r.sizeDelta = new Vector2(0f, h);
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var img = NewRect(parent, name).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color;
            return img;
        }

        private static TextMeshProUGUI NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style)
        {
            var t = NewRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size; t.color = color; t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            return t;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
