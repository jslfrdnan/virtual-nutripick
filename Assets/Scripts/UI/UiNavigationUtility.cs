using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NutriPick.UI
{
    public static class UiNavigationUtility
    {
        public static void EnsureFocusHighlight(Button button)
        {
            if (button == null)
                return;

            if (button.GetComponent<SelectableFocusHighlight>() == null)
                button.gameObject.AddComponent<SelectableFocusHighlight>();
        }

        public static void Select(Selectable target)
        {
            if (EventSystem.current == null || target == null)
                return;

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        public static void SelectFirstActive(IEnumerable<Button> buttons)
        {
            if (EventSystem.current == null || buttons == null)
                return;

            foreach (var button in buttons)
            {
                if (button == null || !button.gameObject.activeSelf)
                    continue;

                Select(button);
                return;
            }
        }

        public static void ClearSelectionIf(params GameObject[] targets)
        {
            if (EventSystem.current == null || targets == null)
                return;

            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null)
                return;

            foreach (var target in targets)
            {
                if (target != null && selected == target)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    return;
                }
            }
        }

        public static void ConfigureVerticalNavigation(params Button[] buttons)
        {
            if (buttons == null)
                return;

            var active = CollectActiveButtons(buttons);
            for (int i = 0; i < active.Count; i++)
            {
                var target = active[i];
                var navigation = target.navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = i > 0 ? active[i - 1] : target;
                navigation.selectOnDown = i < active.Count - 1 ? active[i + 1] : target;
                navigation.selectOnLeft = null;
                navigation.selectOnRight = null;
                target.navigation = navigation;
            }
        }

        public static void ConfigureHorizontalNavigation(params Button[] buttons)
        {
            if (buttons == null)
                return;

            var active = CollectActiveButtons(buttons);
            for (int i = 0; i < active.Count; i++)
            {
                var target = active[i];
                var navigation = target.navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnLeft = i > 0 ? active[i - 1] : null;
                navigation.selectOnRight = i < active.Count - 1 ? active[i + 1] : null;
                navigation.selectOnUp = null;
                navigation.selectOnDown = null;
                target.navigation = navigation;
            }
        }

        public static void SetButtonLabel(Button button, string value)
        {
            if (button == null)
                return;

            var label = button.transform.Find("Label");
            if (label == null)
                return;

            var text = label.GetComponent<TMP_Text>();
            if (text != null)
                text.text = value;
        }

        public static TMP_Text EnsureInputHint(
            Transform root,
            TMP_Text existingField,
            string hint,
            TMP_Text fontSource,
            Vector2 anchoredPosition,
            bool createIfMissing = false)
        {
            if (root == null)
                return existingField;

            var target = existingField;
            if (target == null)
            {
                var existing = root.Find("InputHint");
                if (existing != null)
                    target = existing.GetComponent<TMP_Text>();
            }

            if (target == null && createIfMissing)
            {
                var go = new GameObject("InputHint", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(root, false);

                var rect = go.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = anchoredPosition;
                rect.sizeDelta = new Vector2(900f, 24f);

                var text = go.GetComponent<TextMeshProUGUI>();
                text.alignment = TextAlignmentOptions.Center;
                text.fontSize = 16f;
                text.color = new Color(0.78f, 0.82f, 0.84f, 1f);
                text.raycastTarget = false;
                if (fontSource != null)
                    text.font = fontSource.font;

                target = text;
            }

            if (target != null)
            {
                target.text = hint;
                target.gameObject.SetActive(true);
            }

            return target;
        }

        private static List<Button> CollectActiveButtons(Button[] buttons)
        {
            var result = new List<Button>(buttons.Length);
            foreach (var button in buttons)
            {
                if (button != null && button.gameObject.activeSelf)
                    result.Add(button);
            }

            return result;
        }
    }
}
