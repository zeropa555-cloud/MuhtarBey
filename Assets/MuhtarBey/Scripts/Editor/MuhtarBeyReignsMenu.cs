// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyReignsMenu.cs
// Mekanik: Editör aracı: Reigns tarzı menü parçalarını kurar: hafta sayısı ve yolda yürüyen
//          muhtarlı mahalle şeridi, altta 3 hedefli pano.
// Neden:   Menüde oyuncuya ilerlemesini (toplam hafta, açık hedefler) göstermek; Reigns'teki
//          'hanedan çizgisi' hissini mahalleye uyarlamak için.
// ============================================================================

using MuhtarBey.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Reigns tarzı ana menü parçalarını sahneye kurar: üstte mahalle şeridi (büyük hafta sayısı + yolda kayan işaret + muhtar adı),
    /// altta hedef panosu (3 hedef, tik kutuları). Bir kez kurar; sonra yerlerini Hierarchy'den elle ayarlarsın, tekrar çalıştırınca dokunmaz.
    /// </summary>
    public static class MuhtarBeyReignsMenu
    {
        private const string UiDir = "Assets/MuhtarBey/Art/UI";
        private static readonly Color Cream = new Color(0.996f, 0.969f, 0.902f);
        private static readonly Color Navy = new Color(0.133f, 0.212f, 0.400f);
        private static readonly Color Mustard = new Color(0.851f, 0.627f, 0.180f);
        private static readonly Color Brick = new Color(0.70f, 0.20f, 0.17f);

        [MenuItem("Muhtar Bey/Kurulum/Reigns Menüsünü Kur (şerit + hedefler)", priority = 36)]
        public static void KurMenu() => Kur(true);

        /// <summary>Şerit + hedef panosu, Defter penceresi ve sekme ikonları. Bir şey yeni kurulduysa true döner.</summary>
        public static bool Kur(bool select)
        {
            bool a = SeritKur(select);
            bool b = DefterKur();
            bool c = IkonKur();
            bool d = DuzenKur();
            bool e = DengeAyar();
            return a || b || c || d || e;
        }

        private static bool SeritKur(bool select)
        {
            var menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu == null) { if (select) EditorUtility.DisplayDialog("Ana menü yok", "Önce Muhtar Bey > Kurulum > Ana Menüyü Kur.", "Tamam"); return false; }
            var mo = new SerializedObject(menu);
            var root = mo.FindProperty("menuRoot").objectReferenceValue as GameObject;
            if (root == null) { Debug.LogError("[Muhtar Bey] MainMenu'de Menu Root bağlı değil."); return false; }
            var font = (mo.FindProperty("infoText").objectReferenceValue as TMP_Text)?.font;

            var serit = LoadSprite("menu_serit.png");
            var pano = LoadSprite("hedef_pano.png");
            if (serit == null || pano == null) { Debug.LogError("[Muhtar Bey] Art/UI/menu_serit.png veya hedef_pano.png yok."); return false; }

            bool built = root.transform.Find("MahalleSerit") == null;
            if (!built && mo.FindProperty("weekText").objectReferenceValue != null) return false; // kurulu, elle ayarlara dokunma

            // Eski logo ve bilgi yazısı menüde gizlenir (silinmez, istersen geri açarsın)
            var logo = root.transform.Find("Logo"); if (logo != null) logo.gameObject.SetActive(false);
            var info = mo.FindProperty("infoText").objectReferenceValue as TMP_Text; if (info != null) info.gameObject.SetActive(false);

            // ───── Mahalle şeridi ─────
            var s = root.transform.Find("MahalleSerit") as RectTransform;
            if (s == null)
            {
                var img = NewImage(root.transform, "MahalleSerit", serit, Color.white);
                s = img.rectTransform;
                s.anchorMin = s.anchorMax = new Vector2(0.5f, 1f); s.pivot = new Vector2(0.5f, 1f);
                s.anchoredPosition = new Vector2(0f, -24f); s.sizeDelta = new Vector2(870f, 290f);
                img.raycastTarget = false;
                var o = img.gameObject.AddComponent<Outline>(); o.effectColor = Navy; o.effectDistance = new Vector2(5f, -5f);

                // Büyük sayı (gölgeli): mahallenin toplam haftası
                var shadow = NewText(s, "HaftaGolge", font, 92f, new Color(0.13f, 0.21f, 0.40f, 0.7f), FontStyles.Bold);
                var t = NewText(s, "Hafta", font, 92f, Cream, FontStyles.Bold);
                foreach (var (tx, off) in new[] { (shadow, new Vector2(5f, -5f)), (t, Vector2.zero) })
                {
                    var r = tx.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f); r.pivot = new Vector2(0.5f, 1f);
                    r.anchoredPosition = new Vector2(0f, -8f) + off; r.sizeDelta = new Vector2(420f, 130f);
                    tx.text = "66<size=35%>\nhafta</size>"; tx.lineSpacing = -30f;
                }

                // Yolda kayan işaret: muhtarlıktan (sol) çınara (sağ)
                var mk = NewImage(s, "Isaret", null, Brick);
                var mr = mk.rectTransform;
                mr.anchorMin = mr.anchorMax = new Vector2(0.3f, 0.15f); mr.pivot = new Vector2(0.5f, 0f);
                mr.anchoredPosition = Vector2.zero; mr.sizeDelta = new Vector2(10f, 78f);
                mk.raycastTarget = false;
                var flag = NewImage(mr, "Bayrak", null, Brick);
                var fr = flag.rectTransform;
                fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 1f); fr.pivot = new Vector2(0f, 1f);
                fr.anchoredPosition = new Vector2(5f, 0f); fr.sizeDelta = new Vector2(38f, 24f);
                var foot = NewImage(mr, "Taban", null, Brick);
                var br = foot.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f); br.pivot = new Vector2(0.5f, 0f);
                br.anchoredPosition = Vector2.zero; br.sizeDelta = new Vector2(34f, 12f);

                // Muhtar adı: şeridin alt kenarına oturan krem etiket
                var tag = NewImage(s, "AdEtiket", null, Cream);
                var tr = tag.rectTransform;
                tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 0.5f);
                tr.anchoredPosition = new Vector2(0f, 0f); tr.sizeDelta = new Vector2(600f, 92f);
                var to = tag.gameObject.AddComponent<Outline>(); to.effectColor = Navy; to.effectDistance = new Vector2(4f, -4f);
                var name = NewText(tr, "Ad", font, 36f, Navy, FontStyles.Bold);
                Stretch(name.rectTransform); name.text = "İhsan Bey\n<size=65%>2. dönem</size>"; name.lineSpacing = -10f;
            }

            // ───── Hedef panosu ─────
            var p = root.transform.Find("HedefPano") as RectTransform;
            if (p == null)
            {
                var img = NewImage(root.transform, "HedefPano", pano, Color.white);
                p = img.rectTransform; img.raycastTarget = false;
                p.anchorMin = p.anchorMax = new Vector2(0.5f, 0f); p.pivot = new Vector2(0.5f, 0f);
                p.anchoredPosition = new Vector2(0f, 24f); p.sizeDelta = new Vector2(860f, 290f);
                float[] rows = { 0.76f, 0.50f, 0.24f };
                for (int i = 0; i < 3; i++)
                {
                    var tick = NewImage(p, $"Tik{i + 1}", null, Mustard);
                    var kr = tick.rectTransform;
                    kr.anchorMin = kr.anchorMax = new Vector2(0.095f, rows[i]); kr.pivot = new Vector2(0.5f, 0.5f);
                    kr.anchoredPosition = Vector2.zero; kr.sizeDelta = new Vector2(34f, 34f);
                    tick.raycastTarget = false;
                    var tx = NewText(p, $"Hedef{i + 1}", font, 30f, Navy, FontStyles.Normal);
                    var r = tx.rectTransform;
                    r.anchorMin = new Vector2(0.18f, rows[i]); r.anchorMax = new Vector2(0.96f, rows[i]); r.pivot = new Vector2(0f, 0.5f);
                    r.anchoredPosition = new Vector2(0f, 12f); r.sizeDelta = new Vector2(0f, 64f);
                    tx.alignment = TextAlignmentOptions.BottomLeft;
                    tx.text = "Ayşe Teyze'nin kedilerine barınak kur";
                }
            }

            // ───── MainMenu'ye bağla ─────
            mo.FindProperty("weekText").objectReferenceValue = s.Find("Hafta")?.GetComponent<TMP_Text>();
            mo.FindProperty("weekShadow").objectReferenceValue = s.Find("HaftaGolge")?.GetComponent<TMP_Text>();
            mo.FindProperty("weekMarker").objectReferenceValue = s.Find("Isaret") as RectTransform;
            mo.FindProperty("muhtarName").objectReferenceValue = s.Find("AdEtiket/Ad")?.GetComponent<TMP_Text>();
            var gt = mo.FindProperty("goalTexts"); gt.arraySize = 3;
            var gk = mo.FindProperty("goalTicks"); gk.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                gt.GetArrayElementAtIndex(i).objectReferenceValue = p.Find($"Hedef{i + 1}")?.GetComponent<TMP_Text>();
                gk.GetArrayElementAtIndex(i).objectReferenceValue = p.Find($"Tik{i + 1}")?.GetComponent<Image>();
            }
            mo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            if (select) Selection.activeObject = s.gameObject;
            Debug.Log("[Muhtar Bey] Reigns menüsü kuruldu: MahalleSerit ve HedefPano. Yerlerini elle ayarlayabilirsin.");
            return built;
        }

        // ───── Defter penceresi (resimli panel, yazılar ve çubuklar resmin üstüne) ─────
        private const float PW = 941f, PH = 1672f; // defter_panel.png boyutu: alanlar bu piksellere göre

        private static bool DefterKur()
        {
            var menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu == null) return false;
            var mo = new SerializedObject(menu);
            if (mo.FindProperty("defterPanel").objectReferenceValue != null) return false; // kurulu: elle ayarlara dokunma
            var sprite = LoadSprite("defter_panel.png");
            if (sprite == null) { Debug.LogWarning("[Muhtar Bey] Art/UI/defter_panel.png yok, Defter eski haliyle açılacak."); return false; }
            var canvas = menu.GetComponentInParent<Canvas>(true);
            var parent = canvas != null ? canvas.rootCanvas.transform : menu.transform;
            var font = (mo.FindProperty("infoText").objectReferenceValue as TMP_Text)?.font;

            var dim = NewImage(parent, "DefterPenceresi", null, new Color(0f, 0f, 0f, 0.6f));
            Stretch(dim.rectTransform);
            var panel = NewImage(dim.transform, "Panel", sprite, Color.white);
            Stretch(panel.rectTransform);
            panel.preserveAspect = true;
            var fit = panel.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = PW / PH;
            var pr = panel.rectTransform;

            string[] rowNames = { "Hedefler", "Sonlar", "Sakinler" };
            float[] rowTop = { 345f, 540f, 735f };
            float[] barTop = { 450f, 643f, 840f };
            var rowTexts = mo.FindProperty("defterRowTexts"); rowTexts.arraySize = 3;
            var rowFills = mo.FindProperty("defterRowFills"); rowFills.arraySize = 3;
            var rowBtns = mo.FindProperty("defterRowButtons"); rowBtns.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var btn = NewImage(pr, "Satir_" + rowNames[i], null, new Color(1f, 1f, 1f, 0.001f));
                Area(btn.rectTransform, 70f, rowTop[i], 870f, rowTop[i] + 160f);
                var b = btn.gameObject.AddComponent<Button>(); b.targetGraphic = btn;
                var t = NewText(pr, "Yazi_" + rowNames[i], font, 40f, Navy, FontStyles.Bold);
                Area(t.rectTransform, 238f, rowTop[i] + 18f, 790f, barTop[i] - 4f);
                t.alignment = TextAlignmentOptions.BottomLeft; t.text = rowNames[i] + "  1/12";
                var bar = NewRect(pr, "Cubuk_" + rowNames[i]);
                Area(bar, 232f, barTop[i], 790f, barTop[i] + 38f);
                var fill = NewImage(bar, "Dolu", null, Mustard);
                var fr = fill.rectTransform;
                fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0.3f, 1f);
                fr.offsetMin = new Vector2(7f, 7f); fr.offsetMax = new Vector2(-7f, -7f);
                fill.raycastTarget = false;
                rowTexts.GetArrayElementAtIndex(i).objectReferenceValue = t;
                rowFills.GetArrayElementAtIndex(i).objectReferenceValue = fr;
                rowBtns.GetArrayElementAtIndex(i).objectReferenceValue = b;
            }

            var close = NewImage(pr, "Kapat", null, new Color(1f, 1f, 1f, 0.001f));
            Area(close.rectTransform, 775f, 262f, 868f, 340f);
            var cb = close.gameObject.AddComponent<Button>(); cb.targetGraphic = close;

            var rt = NewText(pr, "RekorBaslik", font, 44f, Navy, FontStyles.Bold);
            Area(rt.rectTransform, 228f, 955f, 860f, 1035f); rt.alignment = TextAlignmentOptions.Left; rt.text = "Rekorlar";
            var recs = mo.FindProperty("defterRecords"); recs.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                float y = 1110f + i * 100f;
                var t = NewText(pr, $"Rekor{i + 1}", font, 32f, Navy, FontStyles.Normal);
                Area(t.rectTransform, 192f, y - 42f, 870f, y + 42f); t.alignment = TextAlignmentOptions.Left;
                t.text = "Dayanıklı Tahsin Bey  <size=80%>1 yıl 14 hafta</size>";
                recs.GetArrayElementAtIndex(i).objectReferenceValue = t;
            }
            var cbar = NewRect(pr, "KartCubuk");
            Area(cbar, 88f, 1492f, 855f, 1540f);
            var cfill = NewImage(cbar, "Dolu", null, Mustard);
            var cfr = cfill.rectTransform;
            cfr.anchorMin = Vector2.zero; cfr.anchorMax = new Vector2(0.6f, 1f);
            cfr.offsetMin = new Vector2(7f, 7f); cfr.offsetMax = new Vector2(-7f, -7f); cfill.raycastTarget = false;
            var ct = NewText(cbar, "Yazi", font, 28f, Navy, FontStyles.Bold);
            Stretch(ct.rectTransform); ct.text = "66/90 kart keşfedildi";

            mo.FindProperty("defterPanel").objectReferenceValue = dim.gameObject;
            mo.FindProperty("defterClose").objectReferenceValue = cb;
            mo.FindProperty("defterRecordsTitle").objectReferenceValue = rt;
            mo.FindProperty("defterCardsText").objectReferenceValue = ct;
            mo.FindProperty("defterCardsFill").objectReferenceValue = cfr;
            mo.ApplyModifiedPropertiesWithoutUndo();
            dim.gameObject.SetActive(false);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            Debug.Log("[Muhtar Bey] Defter penceresi kuruldu (Canvas > DefterPenceresi). Yazıların yerini elle ayarlayabilirsin.");
            return true;
        }

        // ───── Sekme ikonları: Defter / Eşyalar / Ayarlar butonlarına resim ─────
        private static bool IkonKur()
        {
            var menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu == null) return false;
            var mo = new SerializedObject(menu);
            string[] props = { "charactersButton", "endingsButton", "settingsButton" };
            string[] files = { "sekme_defter.png", "sekme_esya.png", "sekme_ayar.png" };
            bool changed = false;
            for (int i = 0; i < 3; i++)
            {
                var b = mo.FindProperty(props[i]).objectReferenceValue as Button;
                var sp = LoadSprite(files[i]);
                if (b == null || sp == null) continue;
                var img = b.targetGraphic as Image;
                if (img == null || img.sprite == sp) continue;
                Undo.RecordObject(img, "Sekme ikonu");
                img.sprite = sp; img.color = Color.white; img.type = Image.Type.Simple; img.preserveAspect = true;
                var r = (RectTransform)b.transform;
                Undo.RecordObject(r, "Sekme ikonu");
                r.sizeDelta = new Vector2(150f, 150f);
                var le = b.GetComponent<LayoutElement>();
                if (le == null) le = Undo.AddComponent<LayoutElement>(b.gameObject); else Undo.RecordObject(le, "Sekme ikonu");
                le.preferredWidth = 150f; le.preferredHeight = 150f; le.minWidth = 150f; le.minHeight = 150f;
                var label = b.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.gameObject.SetActive(false);
                EditorUtility.SetDirty(b.gameObject);
                changed = true;
            }
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
                Debug.Log("[Muhtar Bey] Sekme ikonları butonlara takıldı (Defter, Eşyalar, Ayarlar).");
            }
            return changed;
        }

        // ───── Denge: başlangıç 55, Fırsat 78. hafta (simülasyonla seçildi). Elle başka değer verdiysen dokunmaz ─────
        private static bool DengeAyar()
        {
            var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gm == null) return false;
            var so = new SerializedObject(gm);
            bool changed = false;
            var sv = so.FindProperty("startValue");
            if (sv != null && sv.intValue == 50) { sv.intValue = 55; changed = true; }
            var fw = so.FindProperty("weeksForOpportunity");
            if (fw != null && fw.intValue == 104) { fw.intValue = 78; changed = true; }
            if (!changed) return false;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            Debug.Log("[Muhtar Bey] Denge: başlangıç değeri 55, Fırsat 78. hafta yapıldı.");
            return true;
        }

        // ───── Reigns düzeni: menüde kart yok; üstte sekmeler, ortada büyük şerit, altında ad, hedefler ve "Göreve başla" ─────
        private static bool DuzenKur()
        {
            var menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu == null) return false;
            var mo = new SerializedObject(menu);
            var root = mo.FindProperty("menuRoot").objectReferenceValue as GameObject;
            if (root == null || root.transform.Find("BaslaButonu") != null) return false; // bir kez: sonra elle ayarların korunur
            var font = (mo.FindProperty("infoText").objectReferenceValue as TMP_Text)?.font;
            var t = root.transform;

            var tabs = t.Find("Butonlar") as RectTransform;
            if (tabs != null)
            {
                Undo.RecordObject(tabs, "Reigns düzeni");
                tabs.anchorMin = tabs.anchorMax = new Vector2(0.5f, 1f); tabs.pivot = new Vector2(0.5f, 1f);
                tabs.anchoredPosition = new Vector2(0f, -40f);
            }
            var strip = t.Find("MahalleSerit") as RectTransform;
            if (strip != null)
            {
                Undo.RecordObject(strip, "Reigns düzeni");
                strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0.5f); strip.pivot = new Vector2(0.5f, 0.5f);
                strip.anchoredPosition = new Vector2(0f, 250f); strip.sizeDelta = new Vector2(1000f, 333f);
                var tag = strip.Find("AdEtiket") as RectTransform;
                if (tag != null)
                {
                    Undo.RecordObject(tag, "Reigns düzeni");
                    tag.anchoredPosition = new Vector2(0f, -78f); tag.sizeDelta = new Vector2(900f, 120f);
                    var img = tag.GetComponent<Image>(); if (img != null) { Undo.RecordObject(img, "Reigns düzeni"); img.color = new Color(1f, 1f, 1f, 0f); }
                    var ol = tag.GetComponent<Outline>(); if (ol != null) { Undo.RecordObject(ol, "Reigns düzeni"); ol.enabled = false; }
                    var ad = tag.Find("Ad")?.GetComponent<TMP_Text>(); if (ad != null) { Undo.RecordObject(ad, "Reigns düzeni"); ad.fontSize = 50f; }
                }
            }
            var pano = t.Find("HedefPano") as RectTransform;
            if (pano != null)
            {
                Undo.RecordObject(pano, "Reigns düzeni");
                pano.anchorMin = pano.anchorMax = new Vector2(0.5f, 0.5f); pano.pivot = new Vector2(0.5f, 0.5f);
                pano.anchoredPosition = new Vector2(0f, -360f); pano.sizeDelta = new Vector2(940f, 318f);
            }

            // Göreve başla
            var bimg = NewImage(t, "BaslaButonu", null, Navy);
            var br = bimg.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f); br.pivot = new Vector2(0.5f, 0f);
            br.anchoredPosition = new Vector2(0f, 110f); br.sizeDelta = new Vector2(560f, 120f);
            var bo = bimg.gameObject.AddComponent<Outline>(); bo.effectColor = Mustard; bo.effectDistance = new Vector2(5f, -5f);
            var btn = bimg.gameObject.AddComponent<Button>(); btn.targetGraphic = bimg;
            var bt = NewText(br, "Yazi", font, 46f, Cream, FontStyles.Bold); Stretch(bt.rectTransform); bt.text = "Göreve başla  >";
            mo.FindProperty("startButton").objectReferenceValue = btn;

            // Menüdeyken kart ve alt ipuçları gizli
            var hide = mo.FindProperty("hideDuringMenu");
            foreach (var name in new[] { "CardArea", "BottomBar" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                bool has = false;
                for (int i = 0; i < hide.arraySize; i++) if (hide.GetArrayElementAtIndex(i).objectReferenceValue == go) has = true;
                if (has) continue;
                hide.arraySize++;
                hide.GetArrayElementAtIndex(hide.arraySize - 1).objectReferenceValue = go;
            }
            mo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
            Debug.Log("[Muhtar Bey] Reigns düzeni: menüde kart gizli, şerit ortada, 'Göreve başla' butonu eklendi.");
            return true;
        }

        /// <summary>Panel resmindeki piksel alanına (sol, üst, sağ, alt) yerleştirir; panel büyüyüp küçülünce birlikte ölçeklenir.</summary>
        private static void Area(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0 / PW, 1f - y1 / PH);
            r.anchorMax = new Vector2(x1 / PW, 1f - y0 / PH);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Reigns menü");
            return (RectTransform)go.transform;
        }

        private static Sprite LoadSprite(string file)
        {
            string path = UiDir + "/" + file;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite; img.color = color;
            Undo.RegisterCreatedObjectUndo(go, "Reigns menü");
            return img;
        }

        private static TextMeshProUGUI NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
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
    }
}
