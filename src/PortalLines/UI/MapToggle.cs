using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PortalLines.UI
{
    /// <summary>
    /// A "Portal lines" toggle cloned from the cartography row on the large map.
    /// </summary>
    internal sealed class MapToggle
    {
        private GameObject _row;
        private Toggle _toggle;
        private bool _syncing;

        public bool Created => _toggle != null;

        public void Create(Minimap map)
        {
            if (_toggle != null || map == null || map.m_sharedMapHint == null || map.m_largeRoot == null)
                return;

            GameObject panel = map.m_sharedMapHint;
            Toggle template = panel.GetComponentInChildren<Toggle>(true);
            if (template == null)
                return;

            var templateRt = template.transform as RectTransform;
            RectTransform parent = panel.transform.parent as RectTransform;
            if (templateRt == null || parent == null)
                return;

            // Every toggle on the large map in the same column as the template, measured in the
            // template parent's local space so hierarchy differences do not matter.
            float templateX = parent.InverseTransformPoint(templateRt.position).x;
            float templateY = parent.InverseTransformPoint(templateRt.position).y;
            float halfWidth = Mathf.Max(40f, templateRt.rect.width * 0.5f);
            var ys = new List<float>();
            var sb = new StringBuilder("map toggles: ");
            foreach (Toggle t in map.m_largeRoot.GetComponentsInChildren<Toggle>(true))
            {
                Vector3 local = parent.InverseTransformPoint(t.transform.position);
                bool sameColumn = Mathf.Abs(local.x - templateX) <= halfWidth;
                sb.Append(t.name).Append('@').Append(local.y.ToString("0")).Append(sameColumn ? "* " : " ");
                if (sameColumn)
                    ys.Add(local.y);
            }

            float top = templateY;
            float bottom = templateY;
            for (int i = 0; i < ys.Count; i++)
            {
                if (ys[i] > top) top = ys[i];
                if (ys[i] < bottom) bottom = ys[i];
            }
            float spacing = ys.Count >= 2 ? (top - bottom) / (ys.Count - 1) : templateRt.rect.height + 6f;

            _row = Object.Instantiate(panel, parent);
            _row.name = "PortalLinesToggle";
            var rt = _row.transform as RectTransform;
            rt.anchoredPosition += new Vector2(0f, (top - templateY) + spacing);

            // The template's label re-localizes itself on language change; ours must not.
            foreach (Component c in _row.GetComponentsInChildren<Component>(true))
                if (c != null && (c.GetType().Name == "Localize" || c is UITooltip))
                    Object.Destroy(c);

            TMP_Text label = _row.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = "Portal lines";

            _toggle = _row.GetComponentInChildren<Toggle>(true);
            _toggle.onValueChanged = new Toggle.ToggleEvent(); // drops the prefab's persistent call
            _toggle.SetIsOnWithoutNotify(PluginConfig.LinesEnabled.Value);
            _toggle.onValueChanged.AddListener(OnToggled);
            _row.SetActive(true);

            PortalLinesPlugin.Log.LogInfo(sb.Append("-> placed at ").Append(rt.anchoredPosition.ToString("0")).ToString());
        }

        public void SetVisible(bool visible)
        {
            if (_row != null && _row.activeSelf != visible)
                _row.SetActive(visible);
        }

        /// <summary>Config changed elsewhere (hotkey, ConfigurationManager): mirror it.</summary>
        public void Sync()
        {
            if (_toggle == null || _syncing)
                return;
            _syncing = true;
            _toggle.SetIsOnWithoutNotify(PluginConfig.LinesEnabled.Value);
            _syncing = false;
        }

        public void Destroy()
        {
            if (_row != null)
                Object.Destroy(_row);
            _row = null;
            _toggle = null;
        }

        private void OnToggled(bool on)
        {
            if (_syncing)
                return;
            _syncing = true;
            PluginConfig.LinesEnabled.Value = on;
            _syncing = false;
        }
    }
}
