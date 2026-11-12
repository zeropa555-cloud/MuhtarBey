using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>Ekrandaki kartın görünümü: portre, isim, istek metni ve kaydırırken çıkan cevap.</summary>
    public class CardView : MonoBehaviour
    {
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private GameObject answerBanner;
        [SerializeField] private TMP_Text answerText;

        public RectTransform Rect => (RectTransform)transform;

        private void Awake()
        {
            HideAnswer();
        }

        public void Show(string characterName, string body, Sprite portraitSprite)
        {
            if (nameText != null) nameText.text = characterName;
            if (bodyText != null) bodyText.text = body;
            if (portrait != null && portraitSprite != null) portrait.sprite = portraitSprite;
            HideAnswer();
        }

        public void ShowAnswer(string text)
        {
            if (answerBanner == null) return;
            answerBanner.SetActive(true);
            if (answerText != null) answerText.text = text;
        }

        public void HideAnswer()
        {
            if (answerBanner != null) answerBanner.SetActive(false);
        }
    }
}
