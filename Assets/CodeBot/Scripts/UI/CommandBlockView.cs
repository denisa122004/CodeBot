using System;
using CodeBot.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>Un rând din lista programului: număr, simbol, nume și (pentru Repetă) numărul de repetări.</summary>
    public class CommandBlockView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private Image groupBar;
        [SerializeField] private Image highlight;
        [SerializeField] private TMP_Text indexText;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text repeatText;
        [SerializeField] private Button selectButton;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;
        [SerializeField] private LayoutElement layoutElement;
        [SerializeField] private RectTransform content;

        public int Index { get; private set; }

        private Action<int> _onSelect;
        private Action<int, int> _onRepeatDelta;

        private void Awake()
        {
            if (selectButton != null) selectButton.onClick.AddListener(() => _onSelect?.Invoke(Index));
            if (minusButton != null) minusButton.onClick.AddListener(() => _onRepeatDelta?.Invoke(Index, -1));
            if (plusButton != null) plusButton.onClick.AddListener(() => _onRepeatDelta?.Invoke(Index, +1));
        }

        public void Bind(int index, ProgramBlock block, int indent, UISkin skin, Action<int> onSelect, Action<int, int> onRepeatDelta)
        {
            Index = index;
            _onSelect = onSelect;
            _onRepeatDelta = onRepeatDelta;
            var style = skin != null ? skin.Style(block.Type) : default;

            if (indexText != null) indexText.text = (index + 1).ToString();
            if (icon != null)
            {
                icon.sprite = style.icon;
                icon.enabled = style.icon != null;
                icon.color = Color.white;
            }
            if (background != null) background.color = Color.Lerp(style.color, new Color(0.08f, 0.1f, 0.14f), 0.55f);
            if (groupBar != null)
            {
                bool grouped = indent > 0 || block.Type == CommandType.RepeatStart || block.Type == CommandType.RepeatEnd;
                groupBar.enabled = grouped;
                if (skin != null) groupBar.color = skin.Style(CommandType.RepeatStart).color;
            }
            if (content != null) content.offsetMin = new Vector2(indent > 0 ? 34f : 8f, content.offsetMin.y);

            bool isRepeat = block.Type == CommandType.RepeatStart;
            if (labelText != null)
            {
                labelText.text = block.Type == CommandType.RepeatEnd ? "Sfârșit repetare" : CommandInfo.Label(block.Type);
            }
            if (repeatText != null)
            {
                repeatText.gameObject.SetActive(isRepeat);
                repeatText.text = $"× {block.RepeatCount}";
            }
            if (minusButton != null) minusButton.gameObject.SetActive(isRepeat);
            if (plusButton != null) plusButton.gameObject.SetActive(isRepeat);
            SetHighlight(Color.clear);
        }

        /// <summary>Contur colorat: selectat (alb), în execuție (galben), eroare (roșu).</summary>
        public void SetHighlight(Color c)
        {
            if (highlight == null) return;
            highlight.enabled = c.a > 0.01f;
            highlight.color = c;
        }

        public void SetRepeatProgress(int iteration, int total, int count)
        {
            if (repeatText == null) return;
            repeatText.text = iteration > 0 ? $"{iteration}/{total}" : $"× {count}";
        }

        public void SetEditable(bool editable)
        {
            if (minusButton != null) minusButton.interactable = editable;
            if (plusButton != null) plusButton.interactable = editable;
            if (selectButton != null) selectButton.interactable = editable;
        }
    }
}
