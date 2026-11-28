using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PortalLines.UI
{
    /// <summary>
    /// A "Portal lines" toggle styled like the cartography control, one row above the map toggles.
    /// </summary>
    internal sealed class MapToggle
    {
        private GameObject _row;
        private Toggle _toggle;
        private bool _syncing;

        public bool Created => _toggle != null;

        public void Create(Minimap map)
        {
            if (_toggle != null || map == null || map.m_publicPosition == null || map.m_largeRoot == null)
                return;

            Toggle template = map.m_publicPosition;
            var templateRt = template.transform as RectTransform;
            RectTransform parent = template.transform.parent as RectTransform;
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

            Toggle style = FindCartographyToggle(map) ?? template;
            GameObject rowTemplate = FindRow(map, style);
            _row = Object.Instantiate(rowTemplate, parent);
            _row.name = "PortalLinesToggle";
            _row.SetActive(false);
            _toggle = _row.GetComponentInChildren<Toggle>(true);
            _toggle.group = null;
            _toggle.onValueChanged = new Toggle.ToggleEvent();
            _toggle.interactable = true;
            _toggle.gameObject.SetActive(true);

            // Align the indicator even when the background and label live on a wrapper.
            var rt = (RectTransform)_row.transform;
            Vector3 button = parent.InverseTransformPoint(_toggle.transform.position);
            rt.anchoredPosition += new Vector2(templateX - button.x, top + spacing - button.y);

            foreach (Behaviour behaviour in _row.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour == null)
                    continue;
                string type = behaviour.GetType().Name;
                if (type == "Localize" || type == "UITooltip")
                {
                    behaviour.enabled = false;
                    Object.Destroy(behaviour);
                }
            }

            TMP_Text label = _row.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = "Portal lines";

            _toggle.SetIsOnWithoutNotify(PluginConfig.LinesEnabled.Value);
            _toggle.onValueChanged.AddListener(OnToggled);
            _row.SetActive(true);

            PortalLinesPlugin.Log.LogInfo(sb.Append("-> placed at ").Append(rt.anchoredPosition.ToString("0")).ToString());
        }

        private static Toggle FindCartographyToggle(Minimap map)
        {
            foreach (Toggle control in map.m_largeRoot.GetComponentsInChildren<Toggle>(true))
            {
                var changed = control.onValueChanged;
                for (int i = 0; i < changed.GetPersistentEventCount(); i++)
                    if (changed.GetPersistentTarget(i) == map &&
                        changed.GetPersistentMethodName(i) == "OnToggleSharedMapData")
                        return control;
            }

            var hint = map.m_sharedMapHint;
            return hint == null ? null : hint.GetComponentInChildren<Toggle>(true)
                ?? hint.GetComponentInParent<Toggle>(true);
        }

        private static GameObject FindRow(Minimap map, Toggle control)
        {
            // The backing image can be a sibling of the Toggle. Stop before any shared container.
            var hint = map.m_sharedMapHint;
            if (hint != null && control.transform.IsChildOf(hint.transform) &&
                hint.GetComponentsInChildren<Toggle>(true).Length == 1)
                return hint;

            for (Transform p = control.transform.parent; p != null && p != map.m_largeRoot.transform; p = p.parent)
            {
                if (p.GetComponentsInChildren<Toggle>(true).Length != 1)
                    break;
                foreach (Image image in p.GetComponentsInChildren<Image>(true))
                    if (!image.transform.IsChildOf(control.transform))
                        return p.gameObject;
            }
            return control.gameObject;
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
