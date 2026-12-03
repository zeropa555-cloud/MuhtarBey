// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyHaber.cs
// Mekanik: Editör aracı: 'Mahalle Grubu' mesaj balonunu, eşya çubuğunu, yıl sonu gazetesini ve son
//          kartı sahnelerini sahneye kurup GameManager'a bağlar.
// Neden:   UI parçalarını kodla bir kez kurup sonra elle ince ayar yapabilmek için; tekrar
//          çalıştırınca elle yapılan ayarları ezmez.
// ============================================================================

using MuhtarBey.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// "Mahalle Grubu" mesaj balonunu sahneye bir kez kurar ve GameManager'a bağlar.
    /// Kurulduktan sonra konumuna, rengine, yazı boyuna dokunmaz: elle ayarlayabilirsin.
    /// </summary>
    public static class MuhtarBeyHaber
    {
        private static readonly Color Ink = Hex("#24221F");
        private static readonly Color Navy = Hex("#1E3A6E");
        private static readonly Color Green = Hex("#1F7A5C");
        private static readonly Color Gold = Hex("#E3A92B");
        private static readonly Color Cream = Hex("#FBF1DA");
        private static readonly Color Red = Hex("#8E2C2A");
        private static readonly Color Soft = Hex("#6B6455");

        private const int CurrentVersion = 7;
        private const string UiDir = "Assets/MuhtarBey/Art/UI";

        [MenuItem("Muhtar Bey/Kurulum/Mahalle Grubu Mesajını Kur", priority = 30)]
        public static void KurMenu() => Kur(true);

        /// <summary>Yoksa kurar. Kurduysa true döner.</summary>
        public static bool Kur(bool showDialog)
        {
            var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            var existing = Object.FindFirstObjectByType<NewsToast>(FindObjectsInactive.Include);
            if (existing != null && existing.BuildVersion < CurrentVersion)
            {
                Undo.DestroyObjectImmediate(existing.gameObject); // eski görünüm: yeniden kur
                existing = null;
            }
            if (existing != null)
            {
                Bagla(manager, existing);
                if (showDialog) EditorUtility.DisplayDialog("Mahalle Grubu", "Mesaj balonu zaten var, ayarlarına dokunulmadı.", "Tamam");
                return false;
            }

            Transform parent = GameObject.Find("SafeArea")?.transform;
            if (parent == null) parent = Object.FindFirstObjectByType<Canvas>()?.transform;
            if (parent == null)
            {
                Debug.LogError("[Muhtar Bey] Canvas bulunamadı, mesaj balonu kurulamadı.");
                return false;
            }

            // Kök: tam ekran, tıklamayı engellemez
            var root = NewRect(parent, "MahalleGrubu");
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsLastSibling();
            var toast = root.gameObject.AddComponent<NewsToast>();

            // Balon
            var panel = NewRect(root, "Balon");
            panel.anchorMin = new Vector2(0f, 1f); panel.anchorMax = new Vector2(1f, 1f); panel.pivot = new Vector2(0.5f, 1f);
            panel.offsetMin = new Vector2(40f, 0f); panel.offsetMax = new Vector2(-40f, 0f);
            panel.anchoredPosition = new Vector2(0f, -150f);
            // Yumuşak gölge: balonun arkasında, biraz aşağıda, yarı saydam lacivert
            var shadow = NewRect(panel, "Golge").gameObject.AddComponent<Image>();
            shadow.sprite = Rounded; shadow.type = Image.Type.Sliced; shadow.color = new Color(0.12f, 0.18f, 0.36f, 0.22f); shadow.raycastTarget = false;
            shadow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var srt = shadow.rectTransform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(-6f, -22f); srt.offsetMax = new Vector2(6f, -6f);
            var face0 = NewRect(panel, "Zemin").gameObject.AddComponent<Image>();
            face0.sprite = Rounded; face0.type = Image.Type.Sliced; face0.color = Color.white; face0.raycastTarget = false;
            face0.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var zrt = face0.rectTransform; zrt.anchorMin = Vector2.zero; zrt.anchorMax = Vector2.one; zrt.offsetMin = zrt.offsetMax = Vector2.zero;
            var gptCard = CardGpt;
            if (gptCard != null)
            {
                // ChatGPT kartının kendi gölgesi var: beyaz kısım balonu tam kaplasın, gölge dışarı taşsın
                shadow.gameObject.SetActive(false);
                face0.sprite = gptCard;
                zrt.offsetMin = new Vector2(-35f, -39f); zrt.offsetMax = new Vector2(34f, 12f);
            }
            var bg = panel.gameObject.AddComponent<Image>(); bg.color = new Color(1f, 1f, 1f, 0f); // tıklama alanı
            var cg = panel.gameObject.AddComponent<CanvasGroup>();
            var btn = panel.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = bg;
            var v = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(48, 48, 36, 34); v.spacing = 22f;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Üst satır: grup adı + zaman
            var head = NewRect(panel, "Ust");
            var h = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 12f; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childAlignment = TextAnchor.MiddleLeft;
            var dot = NewRect(head, "Nokta").gameObject.AddComponent<Image>(); dot.raycastTarget = false;
            var icon = ChatIcon;
            dot.sprite = icon != null ? icon : Knob; dot.color = icon != null ? Color.white : Green; dot.preserveAspect = true;
            float isz = icon != null ? 42f : 30f;
            var dle = dot.gameObject.AddComponent<LayoutElement>(); dle.preferredWidth = isz; dle.preferredHeight = isz; dle.minWidth = isz; dle.minHeight = isz;
            var group = Text(head, "Grup", "Mahalle Grubu", 36f, Green, FontStyles.Bold, TextAlignmentOptions.Left);
            group.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var time = Text(head, "Zaman", "şimdi", 32f, Soft, FontStyles.Normal, TextAlignmentOptions.Right);

            // Hatırlatma etiketi (gecikmeli sonuçlarda)
            var rem = NewRect(panel, "Hatirlatma");
            var remBg = rem.gameObject.AddComponent<Image>(); remBg.sprite = ReminderPill ?? Pill; remBg.type = Image.Type.Sliced; if (ReminderPill != null) remBg.color = Color.white; remBg.color = Cream; remBg.raycastTarget = false;
            var rh = rem.gameObject.AddComponent<HorizontalLayoutGroup>(); rh.padding = new RectOffset(26, 26, 12, 12); rh.childControlWidth = true; rh.childControlHeight = true; rh.childForceExpandWidth = false;
            var remText = Text(rem, "Yazi", "6 hafta önce: Berk'e \"Olurum\" dedin", 33f, Red, FontStyles.Bold, TextAlignmentOptions.Left);
            rem.gameObject.SetActive(false);

            // Mesaj satırı: avatar + isim/yazı
            var row = NewRect(panel, "Mesaj");
            var rr = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rr.spacing = 34f; rr.childControlWidth = true; rr.childControlHeight = true; rr.childForceExpandWidth = false; rr.childForceExpandHeight = false; rr.childAlignment = TextAnchor.UpperLeft;

            var ring = NewRect(row, "Avatar");
            var ringImg = ring.gameObject.AddComponent<Image>(); ringImg.sprite = Knob; ringImg.color = Gold; ringImg.raycastTarget = false;
            var goldRing = GoldRing;
            var rle = ring.gameObject.AddComponent<LayoutElement>(); rle.preferredWidth = 150f; rle.preferredHeight = 150f; rle.minWidth = 150f; rle.minHeight = 150f; rle.flexibleWidth = 0f;
            var maskRt = NewRect(ring, "Maske");
            maskRt.anchorMin = Vector2.zero; maskRt.anchorMax = Vector2.one; maskRt.offsetMin = new Vector2(7f, 7f); maskRt.offsetMax = new Vector2(-7f, -7f);
            var maskImg = maskRt.gameObject.AddComponent<Image>(); maskImg.sprite = Knob; maskImg.raycastTarget = false;
            maskRt.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            // Portrenin yüz kısmı daireye gelsin: portre 768x1028, yüz üst-orta bölgede
            var face = NewRect(maskRt, "Yuz").gameObject.AddComponent<Image>(); face.raycastTarget = false; face.preserveAspect = true;
            var frt = face.rectTransform; frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.sizeDelta = new Vector2(260f, 348f); frt.anchoredPosition = new Vector2(0f, -40f);
            if (goldRing != null)
            {
                // ChatGPT halkası yüzün üstünde; altındaki düz daire görünmesin
                ringImg.color = new Color(1f, 1f, 1f, 0f);
                maskRt.offsetMin = new Vector2(8f, 8f); maskRt.offsetMax = new Vector2(-8f, -8f);
                var top = NewRect(ring, "Halka").gameObject.AddComponent<Image>();
                top.sprite = goldRing; top.raycastTarget = false; top.preserveAspect = true;
                var trt = top.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            }

            var col = NewRect(row, "Yazilar");
            var cv = col.gameObject.AddComponent<VerticalLayoutGroup>(); cv.spacing = 6f; cv.childControlWidth = true; cv.childControlHeight = true; cv.childForceExpandWidth = true; cv.childForceExpandHeight = false;
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var name = Text(col, "Isim", "Kapıcı Rasim", 44f, Navy, FontStyles.Bold, TextAlignmentOptions.Left);
            var body = Text(col, "Yazi", "Yayın onda bitti muhtarım.", 40f, Ink, FontStyles.Normal, TextAlignmentOptions.Left);

            // Etki etiketleri: Halk +10, Huzur −5 ...
            var fxRow = NewRect(panel, "Etkiler");
            var fh = fxRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            fh.spacing = 16f; fh.childControlWidth = true; fh.childControlHeight = true; fh.childForceExpandWidth = false; fh.childAlignment = TextAnchor.MiddleLeft;
            var chips = new Image[3]; var chipTexts = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var chip = NewRect(fxRow, "Etiket" + (i + 1));
                var ci = chip.gameObject.AddComponent<Image>(); ci.sprite = Pill; ci.type = Image.Type.Sliced; ci.color = Hex("#E6F3EC"); ci.raycastTarget = false;
                var ch = chip.gameObject.AddComponent<HorizontalLayoutGroup>(); ch.padding = new RectOffset(24, 24, 10, 10); ch.childControlWidth = true; ch.childControlHeight = true;
                chipTexts[i] = Text(chip, "Yazi", "Halk +10", 32f, Green, FontStyles.Bold, TextAlignmentOptions.Center);
                chipTexts[i].textWrappingMode = TextWrappingModes.NoWrap;
                chips[i] = ci;
            }
            fxRow.gameObject.SetActive(false);

            // Süre çubuğu
            var bar = NewRect(panel, "Sure");
            var barBg = bar.gameObject.AddComponent<Image>(); barBg.color = Hex("#EFE7D6"); barBg.sprite = BarTrack ?? Pill; barBg.type = Image.Type.Sliced; barBg.raycastTarget = false;
            var ble = bar.gameObject.AddComponent<LayoutElement>(); ble.preferredHeight = 14f; ble.minHeight = 14f;
            var fill = NewRect(bar, "Dolu").gameObject.AddComponent<Image>();
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one; fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.color = Green; fill.raycastTarget = false;
            if (BarFill != null) { fill.sprite = BarFill; fill.type = Image.Type.Sliced; }
            else { fill.sprite = Rounded; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; }

            var so = new SerializedObject(toast);
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("group").objectReferenceValue = cg;
            so.FindProperty("nameText").objectReferenceValue = name;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("timeText").objectReferenceValue = time;
            so.FindProperty("reminderRoot").objectReferenceValue = rem.gameObject;
            so.FindProperty("reminderText").objectReferenceValue = remText;
            so.FindProperty("avatar").objectReferenceValue = face;
            so.FindProperty("avatarRoot").objectReferenceValue = ring.gameObject;
            so.FindProperty("timerFill").objectReferenceValue = fill;
            so.FindProperty("tapToClose").objectReferenceValue = btn;
            so.FindProperty("effectsRow").objectReferenceValue = fxRow.gameObject;
            so.FindProperty("upSprite").objectReferenceValue = ChipUp;
            so.FindProperty("downSprite").objectReferenceValue = ChipDown;
            var cArr = so.FindProperty("effectChips"); cArr.arraySize = 3;
            var tArr = so.FindProperty("effectTexts"); tArr.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                cArr.GetArrayElementAtIndex(i).objectReferenceValue = chips[i];
                tArr.GetArrayElementAtIndex(i).objectReferenceValue = chipTexts[i];
            }
            so.FindProperty("buildVersion").intValue = CurrentVersion;
            so.ApplyModifiedPropertiesWithoutUndo();

            Undo.RegisterCreatedObjectUndo(root.gameObject, "Mahalle Grubu");
            Bagla(manager, toast);
            if (showDialog) EditorUtility.DisplayDialog("Mahalle Grubu", "Mesaj balonu kuruldu. Konumunu Hierarchy > MahalleGrubu > Balon'dan ayarlayabilirsin.", "Tamam");
            return true;
        }


        // ───────────── Eşya çubuğu ─────────────
        [MenuItem("Muhtar Bey/Kurulum/Eşya Çubuğunu Kur", priority = 34)]
        public static void EsyaMenu() => EsyaKur(true);

        public static bool EsyaKur(bool showDialog)
        {
            var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            var existing = Object.FindFirstObjectByType<ItemBar>(FindObjectsInactive.Include);
            if (existing != null) { AltaTasi(existing); BaglaEsya(manager, existing); return false; }
            Transform parent = GameObject.Find("CardArea")?.transform;
            if (parent == null) parent = GameObject.Find("SafeArea")?.transform;
            if (parent == null) parent = Object.FindFirstObjectByType<Canvas>()?.transform;
            var slotSprite = UiSprite("esya_yuva.png", 0);
            if (parent == null || slotSprite == null) { Debug.LogError("[Muhtar Bey] SafeArea ya da esya_yuva.png yok, eşya çubuğu kurulamadı."); return false; }

            var root = NewRect(parent, "EsyaCubugu");
            root.SetAsFirstSibling();
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f); root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = BarBottomPos; root.sizeDelta = new Vector2(600f, 110f);
            var h = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 40f; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = false; h.childControlHeight = false; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            var bar = root.gameObject.AddComponent<ItemBar>();

            var types = new[] { ItemType.Dedikodu, ItemType.Anket, ItemType.Nazar, ItemType.Muhur };
            var files = new[] { "esya_dedikodu.png", "esya_anket.png", "esya_nazar.png", "esya_muhur.png" };
            var so = new SerializedObject(bar);
            var arr = so.FindProperty("slots"); arr.arraySize = types.Length;
            for (int i = 0; i < types.Length; i++)
            {
                var slot = NewRect(root, "Yuva_" + types[i]); slot.sizeDelta = new Vector2(100f, 100f);
                var bg = slot.gameObject.AddComponent<Image>(); bg.sprite = slotSprite; bg.preserveAspect = true;
                var btn = slot.gameObject.AddComponent<Button>(); btn.targetGraphic = bg;
                var icon = NewRect(slot, "Ikon").gameObject.AddComponent<Image>(); icon.sprite = UiSprite(files[i], 0); icon.preserveAspect = true; icon.raycastTarget = false;
                var irt = icon.rectTransform; irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = new Vector2(20f, 20f); irt.offsetMax = new Vector2(-20f, -20f);
                var badge = NewRect(slot, "Adet");
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 0f); badge.pivot = new Vector2(0.5f, 0.5f);
                badge.anchoredPosition = new Vector2(-12f, 14f); badge.sizeDelta = new Vector2(44f, 44f);
                var bimg = badge.gameObject.AddComponent<Image>(); bimg.sprite = Knob; bimg.color = Navy; bimg.raycastTarget = false;
                var cnt = Text(badge, "Sayi", "1", 28f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
                var crt = cnt.rectTransform; crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = crt.offsetMax = Vector2.zero;

                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("type").enumValueIndex = (int)types[i];
                e.FindPropertyRelative("button").objectReferenceValue = btn;
                e.FindPropertyRelative("icon").objectReferenceValue = icon;
                e.FindPropertyRelative("count").objectReferenceValue = cnt;
                e.FindPropertyRelative("badge").objectReferenceValue = badge.gameObject;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Eşya çubuğu");
            BaglaEsya(manager, bar);
            if (showDialog) EditorUtility.DisplayDialog("Eşyalar", "Eşya çubuğu kuruldu. Yerini Hierarchy > EsyaCubugu'ndan ayarlayabilirsin.", "Tamam");
            return true;
        }

        private static readonly Vector2 BarBottomPos = new Vector2(0f, -65f); // CardArea altından, kart yazısının hemen altı

        /// <summary>Bir kereye mahsus: eşya çubuğunu üstten alta (BottomBar) taşır, kartı biraz yukarı çeker.
        /// Elle yerini değiştirdiysen dokunmaz.</summary>
        private static void AltaTasi(ItemBar bar)
        {
            var rt = bar.transform as RectTransform;
            var bottom = GameObject.Find("CardArea")?.transform;
            if (rt == null || bottom == null) return;
            if (rt.parent == bottom)
            {
                // 120'deki ilk yer kart yazısına biniyordu: bir kereye mahsus 0'a indir
                if (Vector2.Distance(rt.anchoredPosition, new Vector2(0f, 120f)) < 0.5f || Vector2.Distance(rt.anchoredPosition, Vector2.zero) < 0.5f)
                {
                    Undo.RecordObject(rt, "Eşya çubuğunu aşağı al");
                    rt.anchoredPosition = BarBottomPos; EditorUtility.SetDirty(rt);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rt.gameObject.scene);
                    Debug.Log("[Muhtar Bey] Eşya çubuğu biraz daha aşağı alındı (Pos Y -65).");
                }
                return;
            }
            bool eskiUst = rt.anchorMin == new Vector2(0.5f, 1f) && Vector2.Distance(rt.anchoredPosition, new Vector2(0f, -262f)) < 0.5f;
            bool eskiAlt = rt.parent != null && rt.parent.name == "BottomBar" && Vector2.Distance(rt.anchoredPosition, new Vector2(0f, 185f)) < 0.5f;
            if (!eskiUst && !eskiAlt) return; // elle taşındıysa dokunma

            Undo.RecordObject(rt, "Eşya çubuğunu alta al");
            rt.SetParent(bottom, false);
            rt.SetAsFirstSibling(); // kart sürüklenince çubuğun üstünden geçsin
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = BarBottomPos; rt.sizeDelta = new Vector2(600f, 110f);
            foreach (Transform c in rt) if (c is RectTransform crt && c.name.StartsWith("Yuva_")) crt.sizeDelta = new Vector2(100f, 100f);
            EditorUtility.SetDirty(rt);

            // Kart alanı: üstte yer açıldı, kartı 100 px yukarı al (varsayılan yerindeyse)
            var area = GameObject.Find("CardArea")?.transform as RectTransform;
            if (area != null && Mathf.Abs(area.anchoredPosition.y - 20f) < 0.5f)
            {
                Undo.RecordObject(area, "Kartı yukarı al");
                area.anchoredPosition = new Vector2(area.anchoredPosition.x, 120f);
                EditorUtility.SetDirty(area);
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rt.gameObject.scene);
            Debug.Log("[Muhtar Bey] Eşya çubuğu kartın yazısının altına alındı.");
        }

        private static void BaglaEsya(GameManager manager, ItemBar bar)
        {
            if (manager == null || bar == null) return;
            var so = new SerializedObject(manager);
            var p = so.FindProperty("itemBar");
            if (p == null || p.objectReferenceValue == bar) return;
            p.objectReferenceValue = bar; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(manager);
        }

        // ───────────── Oyun sonu sahneleri ─────────────
        private static readonly string[] EndingFiles = { "son_halk", "son_kasa", "son_belediye", "son_huzur" };

        /// <summary>Art/Endings/son_*.png görsellerini GameManager'ın son kartlarına bağlar.</summary>
        [MenuItem("Muhtar Bey/Kurulum/Son Kartı Sahnelerini Bağla", priority = 33)]
        public static void SonMenu() => SonlariBagla();

        public static bool SonlariBagla()
        {
            var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (manager == null) return false;
            var so = new SerializedObject(manager);
            var arr = so.FindProperty("endingScenes");
            if (arr == null) return false;
            arr.arraySize = EndingFiles.Length;
            bool changed = false;
            for (int i = 0; i < EndingFiles.Length; i++)
            {
                string path = $"Assets/MuhtarBey/Art/Endings/{EndingFiles[i]}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                if (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize > 1024)
                {
                    imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
                    imp.mipmapEnabled = false; imp.maxTextureSize = 1024; imp.SaveAndReimport();
                }
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var el = arr.GetArrayElementAtIndex(i);
                if (sp != null && el.objectReferenceValue != sp) { el.objectReferenceValue = sp; changed = true; }
            }
            if (changed) { so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(manager); }
            return changed;
        }

        // ───────────── Gösterge şeritleri ─────────────
        private const string StatPrefabPath = "Assets/MuhtarBey/Prefabs/StatSlot.prefab";

        /// <summary>Üstteki 4 göstergenin çubuğunu yuvarlak uçlu şeritle değiştirir (renklere dokunmaz).</summary>
        [MenuItem("Muhtar Bey/Kurulum/Gösterge Şeritlerini Uygula", priority = 32)]
        public static void SeritMenu() => SeritleriUygula();

        public static bool SeritleriUygula()
        {
            var track = BarTrack; var fillSp = BarFill;
            if (track == null || fillSp == null || AssetDatabase.LoadAssetAtPath<GameObject>(StatPrefabPath) == null) return false;
            var root = PrefabUtility.LoadPrefabContents(StatPrefabPath);
            bool changed = false;
            try
            {
                var bg = root.transform.Find("BarBg")?.GetComponent<Image>();
                var fill = root.transform.Find("BarBg/Fill")?.GetComponent<Image>();
                if (bg != null && fill != null && fill.sprite != fillSp)
                {
                    bg.sprite = track; bg.type = Image.Type.Sliced;
                    var r = bg.rectTransform;
                    if (r.sizeDelta.y < 22f) r.sizeDelta = new Vector2(r.sizeDelta.x, 22f);
                    fill.sprite = fillSp; fill.type = Image.Type.Sliced;
                    var f = fill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(0.5f, 1f); f.offsetMin = f.offsetMax = Vector2.zero;
                    PrefabUtility.SaveAsPrefabAsset(root, StatPrefabPath);
                    changed = true;
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return changed;
        }

        // ───────────── Yıl sonu gazetesi ─────────────
        private const float GW = 941f, GH = 1672f; // arka plan görselinin ölçüsü (oranlar bunun üstünden)

        [MenuItem("Muhtar Bey/Kurulum/Yıl Sonu Gazetesini Kur", priority = 31)]
        public static void GazeteMenu() => GazeteKur(true);

        public static bool GazeteKur(bool showDialog)
        {
            var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            var existing = Object.FindFirstObjectByType<YearNewspaper>(FindObjectsInactive.Include);
            if (existing != null)
            {
                BaglaGazete(manager, existing);
                if (showDialog) EditorUtility.DisplayDialog("Gazete", "Gazete zaten var, ayarlarına dokunulmadı.", "Tamam");
                return false;
            }
            var bgSprite = UiSprite("gazete_arkaplan.png", 0);
            Transform parent = Object.FindFirstObjectByType<Canvas>()?.transform;
            if (parent == null || bgSprite == null)
            {
                Debug.LogError("[Muhtar Bey] Canvas ya da Art/UI/gazete_arkaplan.png bulunamadı, gazete kurulamadı.");
                return false;
            }

            var root = NewRect(parent, "Gazete");
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsLastSibling();
            var view = root.gameObject.AddComponent<YearNewspaper>();

            var page = NewRect(root, "Sayfa");
            page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one; page.offsetMin = page.offsetMax = Vector2.zero;
            var dim = page.gameObject.AddComponent<Image>(); dim.color = Hex("#F6EEDF"); // oyunu tamamen örter, tıklamayı yakalar

            var paper = NewRect(page, "Kagit");
            paper.anchorMin = Vector2.zero; paper.anchorMax = Vector2.one; paper.offsetMin = paper.offsetMax = Vector2.zero;
            var arf = paper.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent; arf.aspectRatio = GW / GH;
            var bg = paper.gameObject.AddComponent<Image>(); bg.sprite = bgSprite; bg.raycastTarget = false;

            var title = Text(paper, "Baslik", "MAHALLE POSTASI", 110f, Red, FontStyles.Bold, TextAlignmentOptions.Center);
            Box(title.rectTransform, 150, 190, 790, 330); AutoSize(title, 50, 120);
            title.characterSpacing = 4f;
            var issue = Text(paper, "Sayi", "1. YIL · ÖZEL SAYI · YILIN MANŞETLERİ", 30f, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
            Box(issue.rectTransform, 100, 364, 840, 402); AutoSize(issue, 18, 32);

            var stories = new YearNewspaper.Story[3];
            stories[0] = StoryAt(paper, "Haber1", new Rect(101, 457, 216, 217), new Rect(345, 452, 505, 160), new Rect(345, 614, 505, 90), 50f, 32f);
            stories[1] = StoryAt(paper, "Haber2", new Rect(101, 754, 164, 162), new Rect(292, 744, 558, 126), new Rect(292, 872, 558, 74), 42f, 30f);
            stories[2] = StoryAt(paper, "Haber3", new Rect(101, 997, 164, 163), new Rect(292, 987, 558, 126), new Rect(292, 1115, 558, 74), 42f, 30f);

            // Devam düğmesi (kağıdın altında)
            var btnRt = NewRect(paper, "Devam");
            Box(btnRt, 220, 1440, 721, 1556);
            var btnImg = btnRt.gameObject.AddComponent<Image>(); btnImg.sprite = Pill; btnImg.type = Image.Type.Sliced; btnImg.color = Navy;
            var btn = btnRt.gameObject.AddComponent<Button>(); btn.targetGraphic = btnImg;
            var btnText = Text(btnRt, "Yazi", "2. yıla devam", 46f, Hex("#F6EEDF"), FontStyles.Bold, TextAlignmentOptions.Center);
            var brt = btnText.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
            AutoSize(btnText, 24, 48);

            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = page.gameObject;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("issue").objectReferenceValue = issue;
            so.FindProperty("continueButton").objectReferenceValue = btn;
            so.FindProperty("continueText").objectReferenceValue = btnText;
            var arr = so.FindProperty("stories"); arr.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("root").objectReferenceValue = stories[i].root;
                e.FindPropertyRelative("face").objectReferenceValue = stories[i].face;
                e.FindPropertyRelative("headline").objectReferenceValue = stories[i].headline;
                e.FindPropertyRelative("byline").objectReferenceValue = stories[i].byline;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            page.gameObject.SetActive(false);

            Undo.RegisterCreatedObjectUndo(root.gameObject, "Gazete");
            BaglaGazete(manager, view);
            if (showDialog) EditorUtility.DisplayDialog("Gazete", "Yıl sonu gazetesi kuruldu. Görmek için Hierarchy > Gazete > Sayfa'yı aç.", "Tamam");
            return true;
        }

        private static YearNewspaper.Story StoryAt(Transform paper, string name, Rect photo, Rect head, Rect by, float headSize, float bySize)
        {
            var root = NewRect(paper, name);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;

            // Fotoğraf çerçevesinin içi: portrenin yüz kısmı görünsün (portre 768x1028, yüz üst-orta)
            var frame = NewRect(root, "Foto");
            Box(frame, photo.xMin + 4, photo.yMin + 4, photo.xMax - 4, photo.yMax - 4);
            frame.gameObject.AddComponent<RectMask2D>();
            var face = NewRect(frame, "Yuz").gameObject.AddComponent<Image>(); face.raycastTarget = false;
            var frt = face.rectTransform;
            float w = 1f / 0.56f, h = w * (1028f / 768f), left = 0.22f * w, top = 0.17f * h;
            frt.anchorMin = new Vector2(-left, 1f + top - h); frt.anchorMax = new Vector2(-left + w, 1f + top);
            frt.offsetMin = frt.offsetMax = Vector2.zero;

            var headline = Text(root, "Manset", "“Yayın onda bitti muhtarım.”", headSize, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Box(headline.rectTransform, head.xMin, head.yMin, head.xMax, head.yMax); AutoSize(headline, headSize * 0.55f, headSize);
            var byline = Text(root, "Kunye", "— Kapıcı Rasim", bySize, Soft, FontStyles.Italic, TextAlignmentOptions.TopLeft);
            Box(byline.rectTransform, by.xMin, by.yMin, by.xMax, by.yMax); AutoSize(byline, bySize * 0.6f, bySize);

            return new YearNewspaper.Story { root = root.gameObject, face = face, headline = headline, byline = byline };
        }

        // Görseldeki piksel kutusunu (sol, üst, sağ, alt) kağıda göre oransal yerleştir
        private static void Box(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0 / GW, 1f - y1 / GH);
            rt.anchorMax = new Vector2(x1 / GW, 1f - y0 / GH);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void AutoSize(TMP_Text t, float min, float max)
        {
            t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = max;
            t.overflowMode = TextOverflowModes.Truncate;
        }

        private static void BaglaGazete(GameManager manager, YearNewspaper view)
        {
            if (manager == null || view == null) return;
            var so = new SerializedObject(manager);
            var p = so.FindProperty("newspaper");
            if (p == null || p.objectReferenceValue == view) return;
            p.objectReferenceValue = view;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
        }

        private static void Bagla(GameManager manager, NewsToast toast)
        {
            if (manager == null || toast == null) return;
            var so = new SerializedObject(manager);
            var p = so.FindProperty("newsToast");
            if (p == null || p.objectReferenceValue == toast) return;
            p.objectReferenceValue = toast;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
        }

        private static Sprite Knob => UiSprite("haber_daire.png", 0) ?? AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        private static Sprite Rounded => UiSprite("haber_kutu.png", 64) ?? AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        private static Sprite Pill => UiSprite("haber_etiket.png", 24) ?? Rounded;
        // ChatGPT'den gelen parçalar (yoksa yukarıdakiler kullanılır)
        private static Sprite CardGpt => UiSprite("haber_kutu_gpt.png", 75);
        private static Sprite ChatIcon => UiSprite("haber_ikon.png", 0);
        private static Sprite GoldRing => UiSprite("haber_halka.png", 0);
        private static Sprite ChipUp => UiSprite("haber_arti.png", 44);
        private static Sprite ChipDown => UiSprite("haber_eksi.png", 44);
        private static Sprite BarTrack => UiSprite("serit_zemin.png", 20);
        private static Sprite BarFill => UiSprite("serit_dolu.png", 20);
        private static Sprite ReminderPill => UiSprite("haber_hatirlatma.png", 44);

        private static Sprite UiSprite(string file, int border)
        {
            string path = UiDir + "/" + file;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            var b = new Vector4(border, border, border, border);
            if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder != b || imp.mipmapEnabled)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = b;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            FontStyles style, TextAlignmentOptions align)
        {
            var tmp = NewRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.fontStyle = style; tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal; tmp.raycastTarget = false;
            return tmp;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
