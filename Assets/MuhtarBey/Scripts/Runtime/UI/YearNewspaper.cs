// ============================================================================
// Muhtar Bey: Mahalle Kararları · YearNewspaper.cs
// Mekanik: Yıl sonu 'MAHALLE POSTASI' gazetesi: o yılın en fazla 3 haberini portreleriyle gösterir.
// Neden:   52 kartlık bir yılı oyuncuya özetlemek ve verdiği kararların sonuçlarını hatırlatmak
//          için.
// ============================================================================

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Yıl sonu "MAHALLE POSTASI" gazetesi: o yılın en fazla 3 haberini portreleriyle gösterir.
    /// Yerleşim sahnede elle ayarlanabilir (Hierarchy > Gazete).
    /// </summary>
    public class YearNewspaper : MonoBehaviour
    {
        [Serializable]
        public class Story
        {
            public GameObject root;
            public Image face;
            public TMP_Text headline;
            public TMP_Text byline;
        }

        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text issue;
        [SerializeField] private Story[] stories = new Story[3];
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueText;

        private Action onContinue;

        public struct Item
        {
            public string name;
            public string quote;
            public string headline;
            public Sprite face;
        }

        private void Awake()
        {
            // Fontta "…" yok: Unity her seferinde uyarı basıyordu, kesmeye geç
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                if (t.overflowMode == TextOverflowModes.Ellipsis) t.overflowMode = TextOverflowModes.Truncate;
            if (continueButton != null) continueButton.onClick.AddListener(Continue);
            if (panel != null) panel.SetActive(false);
        }

        public void Show(int year, IList<Item> items, Action done)
        {
            onContinue = done;
            if (title != null) title.text = L.T("MAHALLE POSTASI");
            if (issue != null) issue.text = L.T($"{year}. YIL · ÖZEL SAYI · YILIN MANŞETLERİ");
            if (continueText != null) continueText.text = L.T($"{year + 1}. yıla devam");

            for (int i = 0; i < stories.Length; i++)
            {
                var s = stories[i];
                if (s == null) continue;
                bool has = items != null && i < items.Count;
                if (s.root != null) s.root.SetActive(has);
                if (!has) continue;
                var it = items[i];
                bool hasHeadline = !string.IsNullOrWhiteSpace(it.headline);
                if (s.headline != null) s.headline.text = L.T(hasHeadline ? it.headline : $"“{it.quote}”");
                if (s.byline != null) s.byline.text = L.T(hasHeadline ? $"{it.name}: “{it.quote}”" : $"— {it.name}");
                if (s.face != null)
                {
                    s.face.sprite = it.face;
                    s.face.enabled = it.face != null;
                }
            }
            if (panel != null) panel.SetActive(true);
        }

        private void Continue()
        {
            Sfx.Play("tik", 0.7f);
            if (panel != null) panel.SetActive(false);
            var cb = onContinue;
            onContinue = null;
            cb?.Invoke();
        }
    }
}
