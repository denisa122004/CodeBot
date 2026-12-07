using System.Collections.Generic;
using CodeBot.Core;
using CodeBot.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>
    /// „Ritm lasere”: pentru fiecare grup de lasere afișează starea în pașii următori
    /// (prima căsuță = acum). Ajută la planificarea comenzilor Așteaptă fără a da soluția.
    /// </summary>
    public class LaserTimelineUI : MonoBehaviour
    {
        [SerializeField] private RectTransform rowsParent;
        [SerializeField] private GameObject rowTemplate;
        [SerializeField] private int steps = 12;
        [SerializeField] private Color onColor = new Color(1f, 0.2f, 0.15f);
        [SerializeField] private Color offColor = new Color(0.2f, 0.3f, 0.35f);
        [SerializeField] private Color nowOutline = Color.white;

        private LevelController _ctrl;
        private readonly List<List<Image>> _cells = new List<List<Image>>();
        private readonly List<TMP_Text> _labels = new List<TMP_Text>();

        public void Bind(LevelController ctrl)
        {
            _ctrl = ctrl;
            var lasers = ctrl.Layout.Lasers;
            gameObject.SetActive(lasers.Count > 0);
            if (lasers.Count == 0) return;
            rowTemplate.SetActive(false);
            foreach (var l in lasers)
            {
                var row = Instantiate(rowTemplate, rowsParent);
                row.SetActive(true);
                var label = row.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = $"Laser {l.Key}";
                _labels.Add(label);
                var cellParent = row.transform.Find("Cells");
                var template = cellParent.GetChild(0).gameObject;
                var list = new List<Image>();
                for (int i = 0; i < steps; i++)
                {
                    var c = i == 0 ? template : Instantiate(template, cellParent);
                    list.Add(c.GetComponent<Image>());
                }
                _cells.Add(list);
            }
            ctrl.StepStarted += _ => Refresh();
            ctrl.WorldReset += Refresh;
            Refresh();
        }

        private void Update()
        {
            // starea se schimbă la finalul fiecărui pas; o verificare ieftină pe cadru e suficientă
            if (_ctrl != null && _ctrl.SimTime != _lastTime) Refresh();
        }

        private int _lastTime = -1;

        private void Refresh()
        {
            if (_ctrl == null) return;
            int t = _ctrl.SimTime;
            _lastTime = t;
            var lasers = _ctrl.Layout.Lasers;
            for (int r = 0; r < lasers.Count && r < _cells.Count; r++)
            {
                for (int i = 0; i < _cells[r].Count; i++)
                {
                    bool on = lasers[r].IsActiveAt(t + i);
                    var img = _cells[r][i];
                    img.color = on ? onColor : offColor;
                    var outline = img.GetComponent<Outline>();
                    if (outline != null) outline.enabled = i == 0;
                }
            }
        }
    }
}
