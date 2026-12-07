using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>Butonul unui nivel în ecranul de selectare (număr, titlu, stare: blocat / deblocat / terminat).</summary>
    public class LevelButtonView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Image lockIcon;
        [SerializeField] private Image checkIcon;

        public Button Button => button;

        public void Set(int number, string title, bool unlocked, bool completed, int bestBlocks, Color zoneColor)
        {
            numberText.text = number.ToString();
            titleText.text = unlocked ? title : "Blocat";
            infoText.text = completed ? $"Terminat · {bestBlocks} blocuri" : (unlocked ? "Disponibil" : "Termină nivelul anterior");
            button.interactable = unlocked;
            if (lockIcon != null) lockIcon.enabled = !unlocked;
            if (checkIcon != null) checkIcon.enabled = completed;
            if (background != null)
                background.color = unlocked ? Color.Lerp(zoneColor, new Color(0.08f, 0.1f, 0.14f), completed ? 0.35f : 0.55f) : new Color(0.15f, 0.16f, 0.19f);
        }
    }
}
