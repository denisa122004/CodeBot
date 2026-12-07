using System;
using CodeBot.Core;
using UnityEngine;

namespace CodeBot.UI
{
    /// <summary>Iconițele și culorile blocurilor de comandă (asset generat).</summary>
    [CreateAssetMenu(menuName = "CodeBot/UI Skin", fileName = "UISkin")]
    public class UISkin : ScriptableObject
    {
        [Serializable]
        public struct CommandStyle
        {
            public CommandType type;
            public Sprite icon;
            public Color color;
            [Tooltip("Tasta afișată pe buton")]
            public string shortcut;
        }

        public CommandStyle[] commands = new CommandStyle[0];
        public Sprite rounded;
        public Sprite lockIcon;
        public Sprite starIcon;
        public Sprite checkIcon;

        public Color panelColor = new Color(0.07f, 0.1f, 0.15f, 0.92f);
        public Color selectedColor = new Color(1f, 1f, 1f, 0.9f);
        public Color runningColor = new Color(1f, 0.78f, 0.2f, 1f);
        public Color errorColor = new Color(1f, 0.3f, 0.25f, 1f);

        public CommandStyle Style(CommandType t)
        {
            foreach (var c in commands) if (c.type == t) return c;
            return new CommandStyle { type = t, color = Color.gray, shortcut = "" };
        }
    }
}
