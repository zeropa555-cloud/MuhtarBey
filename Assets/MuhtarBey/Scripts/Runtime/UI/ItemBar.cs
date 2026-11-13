using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuhtarBey.UI
{
    /// <summary>
    /// Göstergelerin altındaki eşya çubuğu: her yuva bir eşya, sağ altta adedi.
    /// Dokununca GameManager eşyayı kullanmayı dener. Yerleşimi sahnede elle ayarlanabilir.
    /// </summary>
    public class ItemBar : MonoBehaviour
    {
        [Serializable]
        public class Slot
        {
            public ItemType type;
            public Button button;
            public Image icon;
            public TMP_Text count;
            public GameObject badge;
        }

        [SerializeField] private Slot[] slots = new Slot[0];
        [Range(0f, 1f)] [SerializeField] private float emptyAlpha = 0.35f;

        public event Action<ItemType> Clicked;

        private void Awake()
        {
            Inventory.EnsureStarterPack();
            foreach (var s in slots)
            {
                if (s?.button == null) continue;
                var t = s.type;
                s.button.onClick.AddListener(() => Clicked?.Invoke(t));
            }
        }

        private void OnEnable() { Inventory.Changed += Refresh; Refresh(); }
        private void OnDisable() { Inventory.Changed -= Refresh; }

        public void Refresh()
        {
            foreach (var s in slots)
            {
                if (s == null) continue;
                int n = Inventory.Count(s.type);
                if (s.count != null) s.count.text = n.ToString();
                if (s.badge != null) s.badge.SetActive(n > 0);
                if (s.icon != null) { var c = s.icon.color; c.a = n > 0 ? 1f : emptyAlpha; s.icon.color = c; }
            }
        }

        /// <summary>Kullanılan eşyanın yuvası kısa zıplar.</summary>
        public void Pulse(ItemType t)
        {
            foreach (var s in slots)
                if (s != null && s.type == t && s.button != null) StartCoroutine(PulseRoutine(s.button.transform));
        }

        private System.Collections.IEnumerator PulseRoutine(Transform tr)
        {
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.25f)
            {
                tr.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            tr.localScale = Vector3.one;
        }
    }
}
