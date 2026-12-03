// ============================================================================
// Muhtar Bey: Mahalle Kararları · GameOverView.cs
// Mekanik: Oyun bitti ekranı: bir gösterge 0'a düşünce sonun başlığını, metnini ve yeniden başla
//          butonunu gösterir.
// Neden:   Oyuncuya kaybetme sebebini net göstermek için.
// ============================================================================

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>Bir gösterge 0'a düşünce açılan son ekranı.</summary>
    public class GameOverView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button restartButton;

        private Action onRestart;

        private void Awake()
        {
            if (restartButton != null) restartButton.onClick.AddListener(() => onRestart?.Invoke());
        }

        public void Show(string titleText, string bodyText, Action restart)
        {
            onRestart = restart;
            if (title != null) title.text = L.T(titleText);
            if (body != null) body.text = L.T(bodyText);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
