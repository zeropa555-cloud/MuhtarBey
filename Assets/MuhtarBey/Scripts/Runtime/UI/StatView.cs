using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>Üst bardaki tek bir gösterge (ikon, ad, doluluk çubuğu, değişim noktası).</summary>
    public class StatView : MonoBehaviour
    {
        [SerializeField] private Stat stat;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image fill;
        [SerializeField] private GameObject changeDot;

        public Stat Stat => stat;

        /// <summary>0-100 arası değeri çubuğa yansıtır.</summary>
        public void SetValue(int value)
        {
            if (fill != null) fill.fillAmount = Mathf.Clamp01(value / 100f);
        }

        /// <summary>Kart sürüklenirken bu göstergenin değişeceğini işaretler (yönünü değil).</summary>
        public void ShowChangeHint(bool show)
        {
            if (changeDot != null) changeDot.SetActive(show);
        }

        private void Awake()
        {
            ShowChangeHint(false);
        }
    }
}
