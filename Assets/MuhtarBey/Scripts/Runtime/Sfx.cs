// ============================================================================
// Muhtar Bey: Mahalle Kararları · Sfx.cs
// Mekanik: Kısa ses efektleri ve Reigns tarzı karakter mırıltıları; sesler Resources/Sounds'tan
//          adıyla yüklenir.
// Neden:   Sahneye kurulum yapmadan her scriptten tek satırla ses çalabilmek için
//          (Sfx.Play("kart_at")).
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Kısa ses efektleri. Sesler Resources/Sounds klasöründen adıyla yüklenir: Sfx.Play("kart_at").
    /// Sahneye bir şey eklemeye gerek yok, ilk çağrıda kendini kurar.
    /// </summary>
    public static class Sfx
    {
        private const string PrefKey = "MuhtarBey.Ses";
        private static AudioSource source;
        private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        /// <summary>Ses açık mı (ayarlarda kapatılabilir, kaydedilir).</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Efekt sesi seviyesi 0-1 (Ayarlar'dan değişir, kaydedilir).</summary>
        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("MuhtarBey.SesEfekt", 0.9f);
            set { PlayerPrefs.SetFloat("MuhtarBey.SesEfekt", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Karakter mırıltıları açık mı (Ayarlar).</summary>
        public static bool VoiceEnabled
        {
            get => PlayerPrefs.GetInt("MuhtarBey.SesKarakter", 1) == 1;
            set { PlayerPrefs.SetInt("MuhtarBey.SesKarakter", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Açılış ekranında true: hiçbir ses çalmaz (oyuncu dokunana kadar sessiz).</summary>
        public static bool Hold;

        /// <param name="pitchJitter">Tekrar eden seslerde tonu hafifçe değiştirir, kulağa doğal gelir.</param>
        public static void Play(string name, float volume = 1f, float pitchJitter = 0.04f)
        {
            if (!Enabled || Hold || string.IsNullOrEmpty(name)) return;
            var clip = Load(name);
            if (clip == null) return;
            var src = Source();
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.PlayOneShot(clip, volume * MasterVolume);
        }

        // ───── Karakter sesleri (Reigns tarzı mırıltı) ─────
        private static AudioSource voiceSource;
        private static readonly Dictionary<string, List<AudioClip>> voices = new Dictionary<string, List<AudioClip>>();
        private static AudioClip lastVoice;
        public static float VoiceVolume = 0.75f;

        /// <summary>Kart gelince karakterin kısa mırıltısı. Dosyalar: Resources/Sounds/Voices/ses_{KarakterAdı}_1..3.wav</summary>
        public static void PlayVoice(string displayName)
        {
            if (!Enabled || Hold || !VoiceEnabled || string.IsNullOrEmpty(displayName)) return;
            string slug = Slug(displayName);
            if (!voices.TryGetValue(slug, out var list))
            {
                list = new List<AudioClip>();
                for (int i = 1; i <= 5; i++)
                {
                    var c = Resources.Load<AudioClip>($"Sounds/Voices/ses_{slug}_{i}");
                    if (c != null) list.Add(c);
                }
                voices[slug] = list;
            }
            if (list.Count == 0) return;
            var clip = list[Random.Range(0, list.Count)];
            if (clip == lastVoice && list.Count > 1) clip = list[(list.IndexOf(clip) + 1) % list.Count];
            lastVoice = clip;

            EnsureVoiceSource();
            voiceSource.Stop(); // önceki karakter susar
            voiceSource.pitch = 1f + Random.Range(-0.03f, 0.03f);
            voiceSource.volume = VoiceVolume * MasterVolume;
            voiceSource.clip = clip;
            voiceSource.Play();
        }

        private static readonly Dictionary<string, AudioClip> moods = new Dictionary<string, AudioClip>();

        /// <summary>Kart sürüklenirken tepki: mood &gt; 0 neşeli (ses_X_mutlu), &lt; 0 kızgın (ses_X_kizgin).</summary>
        public static void PlayMood(string displayName, int mood)
        {
            if (!Enabled || Hold || !VoiceEnabled || string.IsNullOrEmpty(displayName) || mood == 0) return;
            string key = $"ses_{Slug(displayName)}_{(mood > 0 ? "mutlu" : "kizgin")}";
            if (!moods.TryGetValue(key, out var clip))
            {
                clip = Resources.Load<AudioClip>("Sounds/Voices/" + key);
                moods[key] = clip;
            }
            if (clip == null) return;
            EnsureVoiceSource();
            voiceSource.Stop();
            voiceSource.pitch = 1f + Random.Range(-0.04f, 0.04f);
            voiceSource.volume = VoiceVolume * MasterVolume;
            voiceSource.clip = clip;
            voiceSource.Play();
        }

        private static void EnsureVoiceSource()
        {
            if (voiceSource != null) return;
            voiceSource = Source().gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0f;
        }

        /// <summary>Portre klasörüyle aynı ad: "Kapıcı Rasim" → "KapiciRasim".</summary>
        public static string Slug(string s)
        {
            var sb = new System.Text.StringBuilder();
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

        private static AudioClip Load(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Sounds/" + name);
            if (c == null) Debug.LogWarning("[Muhtar Bey] Ses bulunamadı: Resources/Sounds/" + name);
            cache[name] = c;
            return c;
        }

        private static AudioSource Source()
        {
            if (source != null) return source;
            var go = new GameObject("MuhtarBey_Ses");
            Object.DontDestroyOnLoad(go);
            // Sahnede kulak (AudioListener) yoksa ses hiç duyulmaz: yoksa ekle
            if (Object.FindFirstObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
