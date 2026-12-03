// ============================================================================
// Muhtar Bey: Mahalle Kararları · Music.cs
// Mekanik: Arka plan müziği: açılışta ve menüde yüksek, oyun sırasında kısık çalar; ayarlardan
//          kapatılabilir.
// Neden:   Müziğin kart metinlerini okumayı bastırmaması ve sahneye bir şey eklemeden her yerden
//          çağrılabilmesi için.
// ============================================================================

using System.Collections;
using UnityEngine;

namespace MuhtarBey
{
    /// <summary>
    /// Arka plan müziği: Resources/Sounds/muzik_tema döngüde çalar.
    /// Açılış ve menüde yüksek, oyun sırasında kısık. Ayarlardaki "Ses" kapalıysa susar.
    /// </summary>
    public static class Music
    {
        public static float MenuVolume = 0.6f;
        public static float GameVolume = 0.18f;

        /// <summary>Ayarlardaki müzik seviyesi 0-1 (menü/oyun seviyesiyle çarpılır).</summary>
        public static float UserVolume
        {
            get => PlayerPrefs.GetFloat("MuhtarBey.SesMuzik", 1f);
            set { PlayerPrefs.SetFloat("MuhtarBey.SesMuzik", Mathf.Clamp01(value)); PlayerPrefs.Save(); Refresh(); }
        }

        private static AudioSource source;
        private static MonoBehaviour runner;
        private static Coroutine fade;
        private static float target;

        private class Runner : MonoBehaviour { }

        private static bool Ensure()
        {
            if (source != null) return true;
            var clip = Resources.Load<AudioClip>("Sounds/muzik_tema");
            if (clip == null) return false;
            var go = new GameObject("Muzik");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.clip = clip; source.loop = true; source.playOnAwake = false;
            source.spatialBlend = 0f; source.volume = 0f;
            runner = go.AddComponent<Runner>();
            return true;
        }

        /// <summary>Müziği başlatır ya da sesini yavaşça değiştirir.</summary>
        public static void To(float volume, float seconds = 1f)
        {
            if (!Ensure()) return;
            target = volume;
            if (!source.isPlaying) source.Play();
            if (fade != null) runner.StopCoroutine(fade);
            fade = runner.StartCoroutine(Fade(Sfx.Enabled ? volume * UserVolume : 0f, seconds));
        }

        public static void Menu() => To(MenuVolume, 1.2f);
        public static void Game() => To(GameVolume, 1.5f);

        /// <summary>Ayarlarda ses açılıp kapanınca çağrılır.</summary>
        public static void Refresh()
        {
            if (source == null) return;
            if (fade != null) runner.StopCoroutine(fade);
            fade = runner.StartCoroutine(Fade(Sfx.Enabled ? target * UserVolume : 0f, 0.3f));
        }

        private static IEnumerator Fade(float to, float seconds)
        {
            float from = source.volume;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                source.volume = Mathf.Lerp(from, to, t);
                yield return null;
            }
            source.volume = to;
        }
    }
}
