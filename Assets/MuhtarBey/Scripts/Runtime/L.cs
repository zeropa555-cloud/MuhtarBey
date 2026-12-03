// ============================================================================
// Muhtar Bey: Mahalle Kararları · L.cs
// Mekanik: Dil sistemi: ekrana çıkan her yazı L.T(...) ile çevrilir; İngilizcesi
//          Resources/Lang/en.txt dosyasında.
// Neden:   Türkçe metni anahtar olarak kullanıp kod yazmadan yeni dil ekleyebilmek için; eksik
//          çeviri editörde uyarı verir.
// ============================================================================

using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MuhtarBey
{
    /// <summary>
    /// Dil sistemi. Oyundaki her yazı ekrana çıkmadan önce L.T(...) ile çevrilir.
    /// Anahtar Türkçe metnin kendisi; İngilizcesi Resources/Lang/en.txt dosyasında (sekmeyle ayrılmış: Türkçe [TAB] İngilizce).
    /// İçinde {0} {1} geçen satırlar kalıptır: "{0} hafta" → "{0} weeks". Sayılar ve isimler yerinde kalır, parçalar da ayrıca çevrilir.
    /// Türkçe metin değişirse İngilizcesi bulunamaz ve Türkçe görünür; editörde Console'a "[Çeviri eksik]" yazar.
    /// </summary>
    public static class L
    {
        private const string Key = "MuhtarBey.Dil";
        private static int lang = -1; // 0 tr, 1 en
        private static Dictionary<string, string> exact;
        private static List<(Regex re, string en)> patterns;
        private static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        private static readonly HashSet<string> missing = new HashSet<string>();
        private static readonly HashSet<string> enValues = new HashSet<string>();

        /// <summary>İngilizce mi? İlk açılışta telefonun dili Türkçe değilse İngilizce başlar.</summary>
        public static bool En
        {
            get
            {
                if (lang < 0)
                    lang = PlayerPrefs.GetInt(Key, Application.systemLanguage == SystemLanguage.Turkish ? 0 : 1);
                return lang == 1;
            }
            set
            {
                lang = value ? 1 : 0;
                PlayerPrefs.SetInt(Key, lang);
                PlayerPrefs.Save();
                cache.Clear();
            }
        }

        public static string LanguageName => En ? "English" : "Türkçe";

        /// <summary>Türkçe metni seçili dile çevirir. Bulamazsa olduğu gibi bırakır.</summary>
        public static string T(string tr)
        {
            if (string.IsNullOrEmpty(tr) || !En) return tr;
            if (cache.TryGetValue(tr, out var hit)) return hit;
            Load();
            if (enValues.Contains(tr)) return tr; // zaten İngilizce (iki kez çevrilmesin)
            string res = Lookup(tr, 0);
            if (cache.Count > 4000) cache.Clear();
            cache[tr] = res;
            cache[res] = res;
            return res;
        }

        /// <summary>"3 yıl 5 hafta" / "3 yr 5 wk" gibi süre yazısı.</summary>
        public static string Weeks(int y, int w)
        {
            if (!En)
            {
                if (y > 0 && w > 0) return $"{y} yıl {w} hafta";
                if (y > 0) return $"{y} yıl";
                return $"{w} hafta";
            }
            string ys = y == 1 ? "1 year" : $"{y} years";
            string ws = w == 1 ? "1 week" : $"{w} weeks";
            if (y > 0 && w > 0) return ys + " " + ws;
            if (y > 0) return ys;
            return ws;
        }

        private static string Lookup(string s, int depth)
        {
            if (exact.TryGetValue(s, out var en)) return en;
            string trimmed = s.Trim();
            if (trimmed.Length != s.Length && trimmed.Length > 0 && exact.TryGetValue(trimmed, out en))
                return s.Replace(trimmed, en);
            if (depth < 4)
            {
                foreach (var (re, fmt) in patterns)
                {
                    var m = re.Match(s);
                    if (!m.Success) continue;
                    var sb = new StringBuilder(fmt);
                    for (int g = 1; g < m.Groups.Count; g++)
                        sb.Replace("{" + (g - 1) + "}", Lookup(m.Groups[g].Value, depth + 1));
                    return sb.ToString();
                }
            }
            Missing(s);
            return s;
        }

        private static void Missing(string s)
        {
#if UNITY_EDITOR
            if (missing.Count > 500 || !HasLetter(s) || !missing.Add(s)) return;
            Debug.LogWarning("[Çeviri eksik] " + s.Replace("\n", "\\n"));
#endif
        }

        private static bool HasLetter(string s)
        {
            foreach (char c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        private static void Load()
        {
            if (exact != null) return;
            exact = new Dictionary<string, string>();
            var pats = new List<(Regex, string, int)>();
            var ta = Resources.Load<TextAsset>("Lang/en");
            if (ta == null) { Debug.LogWarning("[Muhtar Bey] Resources/Lang/en.txt bulunamadı."); patterns = new List<(Regex, string)>(); return; }
            foreach (var raw in ta.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string tr = Unescape(line.Substring(0, tab));
                string en = Unescape(line.Substring(tab + 1));
                if (en.Length == 0) continue;
                if (tr.Contains("{0}"))
                {
                    string rx = "^" + Regex.Escape(tr).Replace("\\{", "{") + "$";
                    rx = Regex.Replace(rx, @"\{(\d)\}", "(.*?)");
                    pats.Add((new Regex(rx, RegexOptions.Singleline | RegexOptions.CultureInvariant), en, tr.Length));
                }
                else { exact[tr] = en; enValues.Add(en); }
            }
            pats.Sort((a, b) => b.Item3.CompareTo(a.Item3)); // uzun (daha belirgin) kalıp önce
            patterns = new List<(Regex, string)>();
            foreach (var p in pats) patterns.Add((p.Item1, p.Item2));
        }

        private static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\t", "\t");

        // Sahnedeki sabit yazılar (buton etiketleri vb.) sahne açılırken bir kez çevrilir.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!En) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                    if (!string.IsNullOrEmpty(t.text)) t.text = T(t.text);
        }

        /// <summary>Dili değiştirir ve sahneyi yeniden açar (sadece menüdeyken çağır).</summary>
        public static void Switch(bool en)
        {
            if (En == en) return;
            En = en;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
