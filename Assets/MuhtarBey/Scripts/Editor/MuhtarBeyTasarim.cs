// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyTasarim.cs
// Mekanik: Editör aracı: yeni kart tasarımını uygular (portre tüm kartı kaplar, kilim şeridi, sokak
//          tabelası gibi isim, cevap bandı).
// Neden:   Kart görünümünü tek komutla güncellemek için; tasarım bir kez uygulandıysa elle yapılan
//          ince ayarları korur.
// ============================================================================

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Yeni kart tasarımı: portre bütün kartı kaplar, üstte kilim şeridi, altta sokak tabelası gibi isim,
    /// istek metni kartın altında. Sahnede gösterge ikonları ve alt kilim bordürü.
    /// </summary>
    public static class MuhtarBeyTasarim
    {
        private const string CardPath = "Assets/MuhtarBey/Prefabs/Card.prefab";
        private const string UiDir = "Assets/MuhtarBey/Art/UI";

        private static readonly Color Madder = Hex("#8E2F2A");
        private static readonly Color Ink = Hex("#24221F");
        private static readonly Color Paper = Hex("#F7F0E1");

        [MenuItem("Muhtar Bey/Kurulum/7 - Kart Tasarımını Güncelle (büyük portre)", priority = 7)]
        public static void KartTasariminiGuncelle()
        {
            if (!EditorUtility.DisplayDialog("Kart tasarımını güncelle",
                    "Card.prefab yeni tasarıma çevrilecek:\n" +
                    "• Portre bütün kartı kaplar, kart zemini kökboya kırmızısı\n" +
                    "• Üstte kilim şeridi, altta lacivert isim tabelası\n" +
                    "• İstek metni kartın altına iner\n\n" +
                    "Açık sahnede de gösterge ikonları ve alt kilim bordürü eklenir.\n" +
                    "Card'da elle yaptığın konum/boyut ayarları değişir (Git'ten geri alınabilir).",
                    "Güncelle", "İptal"))
                return;

            Uygula(true);
            Debug.Log("[Muhtar Bey] Kart tasarımı güncellendi. Konumları Card prefabında elle ince ayar yapabilirsin.");
        }

        /// <summary>
        /// force = false: tasarım daha önce uygulandıysa kartın yerleşimine ve konumlara dokunmaz
        /// (elle yaptığın ince ayarlar korunur), sadece ikonları ve bordürü tamamlar.
        /// </summary>
        public static bool Uygula(bool force)
        {
            PrepareSprites();
            bool applied = IsApplied();
            bool layout = force || !applied;
            if (layout) UpdateCardPrefab();
            UpdateScene(layout);
            return layout;
        }

        private static bool IsApplied()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CardPath);
            try { return root.transform.Find("NameBand") != null; }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void UpdateCardPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CardPath);
            try
            {
                var rt = (RectTransform)root.transform;
                rt.sizeDelta = new Vector2(700f, 937f);
                var bg = root.GetComponent<Image>();
                if (bg != null) bg.color = Madder;

                var portrait = root.transform.Find("Portrait")?.GetComponent<Image>();
                if (portrait != null)
                {
                    var prt = portrait.rectTransform;
                    prt.anchorMin = Vector2.zero;
                    prt.anchorMax = Vector2.one;
                    prt.pivot = new Vector2(0.5f, 0.5f);
                    prt.offsetMin = new Vector2(8f, 8f);
                    prt.offsetMax = new Vector2(-8f, -8f);
                    prt.sizeDelta = new Vector2(-16f, -16f);
                    prt.anchoredPosition = Vector2.zero;
                    portrait.preserveAspect = false;
                    portrait.transform.SetSiblingIndex(0);
                }

                var strip = GetOrCreateImage(root.transform, "KilimStrip");
                strip.sprite = LoadSprite("kilim_serit");
                strip.color = Color.white;
                Place(strip.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(-60f, 40f));
                strip.transform.SetSiblingIndex(1);

                var band = GetOrCreateImage(root.transform, "NameBand");
                band.sprite = LoadSprite("tabela");
                band.type = Image.Type.Sliced;
                band.color = Color.white;
                Place(band.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(500f, 96f));

                Transform name = root.transform.Find("Name") ?? root.transform.Find("NameBand/Name");
                if (name != null)
                {
                    name.SetParent(band.transform, false);
                    var nrt = (RectTransform)name;
                    nrt.anchorMin = Vector2.zero;
                    nrt.anchorMax = Vector2.one;
                    nrt.pivot = new Vector2(0.5f, 0.5f);
                    nrt.offsetMin = new Vector2(24f, 6f);
                    nrt.offsetMax = new Vector2(-24f, -6f);
                    var tmp = name.GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.color = Paper;
                        tmp.fontSize = 46f;
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.alignment = TextAlignmentOptions.Center;
                    }
                }

                var body = root.transform.Find("Body")?.GetComponent<TMP_Text>();
                if (body != null)
                {
                    Place(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(780f, 170f));
                    body.color = Ink;
                    body.fontSize = 40f;
                    body.alignment = TextAlignmentOptions.Top;
                }

                // Cevap bandı: kilim şeridinin altında, koyu bant, krem yazı (şeridi kapatmasın)
                var banner = root.transform.Find("AnswerBanner")?.GetComponent<Image>();
                if (banner != null)
                {
                    Place(banner.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(-90f, 88f));
                    banner.color = new Color(Ink.r, Ink.g, Ink.b, 0.88f);
                    var answer = banner.GetComponentInChildren<TMP_Text>(true);
                    if (answer != null)
                    {
                        answer.color = Paper;
                        answer.fontSize = 42f;
                    }
                    banner.transform.SetAsLastSibling();
                }
                PrefabUtility.SaveAsPrefabAsset(root, CardPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateScene(bool moveLayout)
        {
            var scene = EditorSceneManager.GetActiveScene();

            foreach (var view in Object.FindObjectsByType<UI.StatView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(view);
                var icon = so.FindProperty("icon").objectReferenceValue as Image;
                if (icon == null) continue;
                string file = view.Stat switch
                {
                    Stat.Halk => "ikon_halk",
                    Stat.Kasa => "ikon_kasa",
                    Stat.Belediye => "ikon_belediye",
                    _ => "ikon_huzur",
                };
                Undo.RecordObject(icon, "İkon");
                icon.sprite = LoadSprite(file);
                icon.color = Color.white;
                icon.preserveAspect = true;
                var letter = icon.transform.Find("Letter");
                if (letter != null) letter.gameObject.SetActive(false);
                EditorUtility.SetDirty(icon);
            }

            // Kartı biraz yukarı al, hafta sayacını aşağı indir: altındaki yazı sayaca binmesin
            var cardView = moveLayout ? Object.FindFirstObjectByType<UI.CardView>(FindObjectsInactive.Include) : null;
            if (cardView != null)
            {
                var crt = (RectTransform)cardView.transform;
                Undo.RecordObject(crt, "Kart konumu");
                crt.anchoredPosition = new Vector2(0f, 70f);
            }
            var week = moveLayout ? GameObject.Find("WeekCounter") : null;
            if (week != null)
            {
                var wrt = (RectTransform)week.transform;
                Undo.RecordObject(wrt, "Hafta sayacı");
                wrt.anchoredPosition = new Vector2(wrt.anchoredPosition.x, -80f);
            }

            var bottomBar = GameObject.Find("BottomBar");
            if (bottomBar != null && bottomBar.transform.Find("KilimBorder") == null)
            {
                var border = GetOrCreateImage(bottomBar.transform, "KilimBorder");
                border.sprite = LoadSprite("kilim_bordur");
                border.preserveAspect = false;
                Place(border.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-60f, 46f));
                Undo.RegisterCreatedObjectUndo(border.gameObject, "Kilim bordürü");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void PrepareSprites()
        {
            foreach (string n in new[] { "kilim_serit", "kilim_bordur", "tabela", "ikon_halk", "ikon_kasa", "ikon_belediye", "ikon_huzur" })
            {
                string path = $"{UiDir}/{n}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) { Debug.LogWarning("[Muhtar Bey] Eksik: " + path); continue; }
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                if (n == "tabela") imp.spriteBorder = new Vector4(22f, 22f, 22f, 22f);
                imp.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UiDir}/{name}.png");

        private static Image GetOrCreateImage(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.layer = LayerMask.NameToLayer("UI");
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            var img = t.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
