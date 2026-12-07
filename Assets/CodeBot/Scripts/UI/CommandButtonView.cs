using CodeBot.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>Buton din paleta de comenzi (adaugă comanda în program).</summary>
    public class CommandButtonView : MonoBehaviour
    {
        [SerializeField] private CommandType command;
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text shortcut;
        [SerializeField] private GameObject newBadge;

        public CommandType Command => command;
        public Button Button => button;

        public void Apply(UISkin skin)
        {
            if (skin == null) return;
            var s = skin.Style(command);
            if (icon != null) { icon.sprite = s.icon; icon.enabled = s.icon != null; }
            if (background != null) background.color = Color.Lerp(s.color, Color.black, 0.25f);
            if (label != null) label.text = CommandInfo.Label(command);
            if (shortcut != null) shortcut.text = s.shortcut;
        }

        public void SetNew(bool isNew)
        {
            if (newBadge != null) newBadge.SetActive(isNew);
        }
    }
}
