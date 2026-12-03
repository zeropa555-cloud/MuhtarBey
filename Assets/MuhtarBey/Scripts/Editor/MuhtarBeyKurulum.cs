// ============================================================================
// Muhtar Bey: Mahalle Kararları · MuhtarBeyKurulum.cs
// Mekanik: Editör aracı: klasörleri, proje ayarlarını, kart/gösterge prefablarını ve ana sahneyi
//          tek tıkla kurar.
// Neden:   Projeyi sıfırdan tekrar kurulabilir tutmak ve sahne kurulumunu elle tekrar etmemek için;
//          var olan prefablara dokunmaz.
// ============================================================================

using System.Collections.Generic;
using System.IO;
using MuhtarBey.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MuhtarBey.EditorTools
{
    /// <summary>
    /// Muhtar Bey menüsü: klasörler, proje ayarları, prefablar ve ana sahneyi tek tıkla kurar.
    /// Var olan prefablara dokunmaz; elle yaptığın ayarlar korunur.
    /// </summary>
    public static class MuhtarBeyKurulum
    {
        private const string Root = "Assets/MuhtarBey";
        private const string PrefabDir = Root + "/Prefabs";
        private const string ScenePath = Root + "/Scenes/Main.unity";
        private const string CardPrefabPath = PrefabDir + "/Card.prefab";
        private const string StatPrefabPath = PrefabDir + "/StatSlot.prefab";

        private static readonly string[] Folders =
        {
            Root + "/Scripts/Runtime",
            Root + "/Scripts/Editor",
            Root + "/Prefabs",
            Root + "/Scenes",
            Root + "/Data/Cards",
            Root + "/Data/Characters",
            Root + "/Art/Characters",
            Root + "/Art/UI",
            Root + "/Art/Backgrounds",
            Root + "/Audio/SFX",
            Root + "/Audio/Music",
        };

        // Sunumdaki mahalle paleti
        private static readonly Color Ink = Hex("#24221F");
        private static readonly Color Paper = Hex("#F7F0E1");
        private static readonly Color Blue = Hex("#1E3A6E");
        private static readonly Color Orange = Hex("#E2632E");
        private static readonly Color CardColor = Hex("#FFFAF0");
        private static readonly Color Soft = Hex("#5A5248");
        private static readonly Color BarBg = Hex("#E3D7BD");

        // ---------------- Menü ----------------

        [MenuItem("Muhtar Bey/Kurulum/Hepsini Kur", priority = 0)]
        public static void HepsiniKur()
        {
            if (!TmpHazirMi()) return;
            KlasorleriOlustur();
            ProjeAyarlari();
            PrefablariOlustur();
            PrefablariGuncelle();
            MuhtarBeyIcerik.IcerikHazirla();
            AnaSahneyiKur();
            MuhtarBeyPortre.Bagla(false);
            MuhtarBeyTasarim.Uygula(false);
        }

        [MenuItem("Muhtar Bey/Kurulum/1 - Klasörleri Oluştur", priority = 20)]
        public static void KlasorleriOlustur()
        {
            foreach (string folder in Folders) EnsureFolder(folder);
            AssetDatabase.Refresh();
            Debug.Log("[Muhtar Bey] Klasörler hazır: " + Root);
        }

        [MenuItem("Muhtar Bey/Kurulum/2 - Proje Ayarları", priority = 21)]
        public static void ProjeAyarlari()
        {
            PlayerSettings.productName = "Muhtar Bey";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            Debug.Log("[Muhtar Bey] Proje ayarları: ürün adı 'Muhtar Bey', ekran dikey. " +
                      "Company Name ve Package Name'i stüdyo adı belli olunca Player Settings'ten gir.");
        }

        [MenuItem("Muhtar Bey/Kurulum/3 - Prefabları Oluştur", priority = 22)]
        public static void PrefablariOlustur()
        {
            if (!TmpHazirMi()) return;
            EnsureFolder(PrefabDir);

            if (AssetExists(StatPrefabPath))
                Debug.Log("[Muhtar Bey] StatSlot.prefab zaten var, elle yaptığın ayarlar korunsun diye dokunulmadı. Yeniden oluşturmak için önce sil.");
            else
                SavePrefab(BuildStatSlot(), StatPrefabPath);

            if (AssetExists(CardPrefabPath))
                Debug.Log("[Muhtar Bey] Card.prefab zaten var, elle yaptığın ayarlar korunsun diye dokunulmadı. Yeniden oluşturmak için önce sil.");
            else
            {
                SavePrefab(BuildCard(), CardPrefabPath);
                PrefablariGuncelle();
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("Muhtar Bey/Kurulum/4 - Ana Sahneyi Kur", priority = 23)]
        public static void AnaSahneyiKur()
        {
            if (!TmpHazirMi()) return;

            if (AssetExists(ScenePath) && !EditorUtility.DisplayDialog(
                    "Ana sahne zaten var",
                    "Main.unity baştan kurulursa sahnede elle yaptığın değişiklikler silinir.\n" +
                    "Kart ve gösterge prefablarındaki ayarların korunur.",
                    "Baştan kur", "İptal"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            KlasorleriOlustur();
            if (!AssetExists(StatPrefabPath) || !AssetExists(CardPrefabPath)) PrefablariOlustur();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Kamera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Paper;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            // EventSystem (yeni Input System)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Canvas
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Transform canvasT = canvasGo.transform;
            Stretch(Img(canvasT, "Background", null, Paper, false));

            var safeArea = NewRect(canvasT, "SafeArea");
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            // Üst bar: 4 gösterge
            var topBar = NewRect(safeArea, "TopBar");
            Place(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 250f));
            var layout = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 40f;
            layout.padding = new RectOffset(30, 30, 20, 10);
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var statPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StatPrefabPath);
            AddStat(statPrefab, topBar, Stat.Halk, "H", "Halk");
            AddStat(statPrefab, topBar, Stat.Kasa, "K", "Kasa");
            AddStat(statPrefab, topBar, Stat.Belediye, "B", "Belediye");
            AddStat(statPrefab, topBar, Stat.Huzur, "Hz", "Huzur");

            // Kart alanı
            var cardArea = NewRect(safeArea, "CardArea");
            Stretch(cardArea);
            cardArea.offsetMin = new Vector2(0f, 300f);
            cardArea.offsetMax = new Vector2(0f, -260f);

            var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            var card = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, cardArea);
            var cardRt = (RectTransform)card.transform;
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;

            // Alt bar: sayaç ve kaydırma ipuçları
            var bottomBar = NewRect(safeArea, "BottomBar");
            Place(bottomBar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 300f));

            var week = Text(bottomBar, "WeekCounter", "1. yıl · 1. hafta", 38f, Soft, FontStyles.Normal, TextAlignmentOptions.Center);
            Place(week.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 60f));

            var left = Text(bottomBar, "HintLeft", "← kaydır", 46f, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
            Place(left.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(80f, 90f), new Vector2(360f, 70f));

            var right = Text(bottomBar, "HintRight", "kaydır →", 46f, Ink, FontStyles.Bold, TextAlignmentOptions.Right);
            Place(right.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 90f), new Vector2(360f, 70f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildFirst(ScenePath);

            Debug.Log("[Muhtar Bey] Ana sahne kuruldu: " + ScenePath + " (Build Settings'te ilk sırada).");
            OyunYoneticisiniEkle();
        }

        [MenuItem("Muhtar Bey/Kurulum/6 - Oyun Yöneticisini Sahneye Ekle", priority = 25)]
        public static void OyunYoneticisiniEkle()
        {
            if (!TmpHazirMi()) return;

            Scene active = SceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                if (!AssetExists(ScenePath))
                {
                    EditorUtility.DisplayDialog("Ana sahne yok", "Önce '4 - Ana Sahneyi Kur'u çalıştır.", "Tamam");
                    return;
                }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                active = EditorSceneManager.OpenScene(ScenePath);
            }

            PrefablariGuncelle(); // kartta kaydırma yoksa ekler

            var cardView = Object.FindFirstObjectByType<CardView>(FindObjectsInactive.Include);
            var swipe = Object.FindFirstObjectByType<SwipeController>(FindObjectsInactive.Include);
            var stats = Object.FindObjectsByType<StatView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var weekGo = GameObject.Find("WeekCounter");
            if (cardView == null || swipe == null)
            {
                Debug.LogError("[Muhtar Bey] Sahnede kart ya da kaydırma bulunamadı. '4 - Ana Sahneyi Kur'u çalıştır.");
                return;
            }

            // Son ekranı yoksa kur (varsa elle yaptığın ayarlara dokunma)
            var gameOver = Object.FindFirstObjectByType<GameOverView>(FindObjectsInactive.Include);
            if (gameOver == null)
            {
                var canvas = cardView.GetComponentInParent<Canvas>();
                gameOver = BuildGameOver(canvas.transform);
            }

            // Deste: yoksa oluştur
            var deck = AssetDatabase.LoadAssetAtPath<CardDeck>(MuhtarBeyIcerik.DeckPath);
            if (deck == null) deck = MuhtarBeyIcerik.DesteyiGuncelle();
            if (deck.cards.Count == 0)
                Debug.LogWarning("[Muhtar Bey] Destede kart yok. Muhtar Bey > Kartlar > Kartları CSV\'den Aktar\'ı çalıştır.");

            var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (manager == null) manager = new GameObject("GameManager").AddComponent<GameManager>();

            var so = new SerializedObject(manager);
            so.FindProperty("deck").objectReferenceValue = deck;
            so.FindProperty("swipe").objectReferenceValue = swipe;
            so.FindProperty("cardView").objectReferenceValue = cardView;
            so.FindProperty("weekText").objectReferenceValue = weekGo != null ? weekGo.GetComponent<TMP_Text>() : null;
            so.FindProperty("gameOver").objectReferenceValue = gameOver;
            var statsProp = so.FindProperty("statViews");
            statsProp.arraySize = stats.Length;
            for (int i = 0; i < stats.Length; i++) statsProp.GetArrayElementAtIndex(i).objectReferenceValue = stats[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
            Selection.activeGameObject = manager.gameObject;
            Debug.Log($"[Muhtar Bey] Oyun yöneticisi bağlandı: {stats.Length} gösterge, destede {deck.cards.Count} kart. Play'e bas.");
        }

        private static GameOverView BuildGameOver(Transform canvas)
        {
            var dim = Img(canvas, "GameOverPanel", null, new Color(Ink.r, Ink.g, Ink.b, 0.88f), false);
            Stretch(dim);
            dim.raycastTarget = true; // arkadaki karta dokunulmasın
            dim.transform.SetAsLastSibling();

            var box = Img(dim.transform, "Box", Rounded, CardColor, true);
            Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 900f));

            var title = Text(box.transform, "Title", "Seçimi kaybettin", 64f, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(760f, 160f));

            var body = Text(box.transform, "Body", "Mahalle seni sevmedi.", 40f, Soft, FontStyles.Normal, TextAlignmentOptions.Top);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(720f, 360f));

            var button = Img(box.transform, "RestartButton", Rounded, Orange, true);
            button.raycastTarget = true;
            Place(button.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(520f, 130f));
            var btn = button.gameObject.AddComponent<Button>();
            btn.targetGraphic = button;
            var label = Text(button.transform, "Label", "Tekrar oyna", 48f, Paper, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);

            var view = dim.gameObject.AddComponent<GameOverView>();
            var so = new SerializedObject(view);
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("restartButton").objectReferenceValue = btn;
            so.ApplyModifiedPropertiesWithoutUndo();

            dim.gameObject.SetActive(false);
            return view;
        }

        [MenuItem("Muhtar Bey/Kurulum/5 - Prefabları Güncelle (ayarlarına dokunmaz)", priority = 24)]
        public static void PrefablariGuncelle()
        {
            if (!AssetExists(CardPrefabPath))
            {
                Debug.LogWarning("[Muhtar Bey] Card.prefab yok. Önce '3 - Prefabları Oluştur'u çalıştır.");
                return;
            }

            // Sadece eksik bileşenleri ekler; boyut, renk, konum gibi elle yaptığın ayarlar olduğu gibi kalır.
            GameObject root = PrefabUtility.LoadPrefabContents(CardPrefabPath);
            bool changed = false;

            var image = root.GetComponent<Image>();
            if (image != null && !image.raycastTarget)
            {
                image.raycastTarget = true; // kartın dokunmayı alabilmesi için
                changed = true;
            }

            if (root.GetComponent<SwipeController>() == null)
            {
                var swipe = root.AddComponent<SwipeController>();
                var so = new SerializedObject(swipe);
                so.FindProperty("view").objectReferenceValue = root.GetComponent<CardView>();
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
                Debug.Log("[Muhtar Bey] Card.prefab güncellendi: kaydırma eklendi. Diğer ayarlarına dokunulmadı.");
            }
            else
            {
                Debug.Log("[Muhtar Bey] Card.prefab zaten güncel.");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        [MenuItem("Muhtar Bey/Ana Sahneyi Aç", priority = 100)]
        public static void AnaSahneyiAc()
        {
            if (!AssetExists(ScenePath))
            {
                EditorUtility.DisplayDialog("Ana sahne yok", "Önce Muhtar Bey > Kurulum > Hepsini Kur'u çalıştır.", "Tamam");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        // ---------------- Prefablar ----------------

        private static GameObject BuildStatSlot()
        {
            var root = new GameObject("StatSlot", typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = new Vector2(200f, 210f);
            Transform t = root.transform;

            var dot = Img(t, "ChangeDot", Knob, Orange, false);
            Place(dot.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(22f, 22f));

            var icon = Img(t, "Icon", Knob, Blue, false);
            Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(110f, 110f));

            var letter = Text(icon.transform, "Letter", "H", 46f, Paper, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(letter.rectTransform);

            var label = Text(t, "Label", "Halk", 32f, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -145f), new Vector2(200f, 40f));

            var barBg = Img(t, "BarBg", Rounded, BarBg, true);
            Place(barBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(150f, 16f));

            var fill = Img(barBg.transform, "Fill", Rounded, Orange, false);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0.5f;

            var view = root.AddComponent<StatView>();
            var so = new SerializedObject(view);
            so.FindProperty("stat").enumValueIndex = (int)Stat.Halk;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("fill").objectReferenceValue = fill;
            so.FindProperty("changeDot").objectReferenceValue = dot.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject BuildCard()
        {
            var root = new GameObject("Card", typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = new Vector2(820f, 1100f);
            Transform t = root.transform;

            var bg = root.AddComponent<Image>();
            bg.sprite = Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = CardColor;
            var shadow = root.AddComponent<Shadow>();
            shadow.effectColor = Ink;
            shadow.effectDistance = new Vector2(14f, -14f);

            var banner = Img(t, "AnswerBanner", Rounded, Orange, true);
            Place(banner.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(-80f, 110f));
            var answer = Text(banner.transform, "AnswerText", "Tamam teyzem", 48f, Paper, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(answer.rectTransform);

            var portrait = Img(t, "Portrait", Knob, BarBg, false);
            Place(portrait.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(360f, 360f));
            portrait.preserveAspect = true;

            var nameText = Text(t, "Name", "Ayşe Teyze", 60f, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
            Place(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -580f), new Vector2(740f, 80f));

            var body = Text(t, "Body", "Evladım, sokak kedileri aç, kasadan mama alınsa?", 44f, Soft, FontStyles.Normal, TextAlignmentOptions.Top);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -680f), new Vector2(720f, 360f));

            var view = root.AddComponent<CardView>();
            var so = new SerializedObject(view);
            so.FindProperty("portrait").objectReferenceValue = portrait;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("answerBanner").objectReferenceValue = banner.gameObject;
            so.FindProperty("answerText").objectReferenceValue = answer;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static void AddStat(GameObject prefab, Transform parent, Stat stat, string letter, string label)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "Stat_" + stat;

            var view = go.GetComponent<StatView>();
            var so = new SerializedObject(view);
            so.FindProperty("stat").enumValueIndex = (int)stat;
            so.ApplyModifiedPropertiesWithoutUndo();

            var letterText = go.transform.Find("Icon/Letter")?.GetComponent<TMP_Text>();
            if (letterText != null) letterText.text = letter;
            var labelText = go.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (labelText != null) labelText.text = label;
        }

        // ---------------- Yardımcılar ----------------

        private static Sprite Knob => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        private static Sprite Rounded => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        private static bool TmpHazirMi()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;

            if (EditorUtility.DisplayDialog(
                    "TextMeshPro kaynakları eksik",
                    "Yazılar için TextMeshPro'nun temel kaynakları gerekiyor.\n" +
                    "İçe aktarma penceresinden 'Import TMP Essentials'a bas, bitince kurulumu tekrar çalıştır.",
                    "İçe aktarma penceresini aç", "İptal"))
            {
                EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
            }
            return false;
        }

        private static void SavePrefab(GameObject go, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            Debug.Log("[Muhtar Bey] Prefab oluşturuldu: " + path);
        }

        private static bool AssetExists(string path) => File.Exists(path);

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void AddSceneToBuildFirst(string path)
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != path) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced)
        {
            var rt = NewRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            FontStyles style, TextAlignmentOptions align)
        {
            var rt = NewRect(parent, name);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(Graphic g) => Stretch(g.rectTransform);

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
