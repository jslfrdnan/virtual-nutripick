using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutriPick.UI
{
    public class PauseMenuPresenter : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text messageText;
        public Button resumeButton;
        public Button helpButton;
        public Button quitButton;

        public bool IsOpen => root != null && root.activeSelf;

        public void Show(string message, Action onResume, Action onHelp, Action onQuit)
        {
            if (root == null)
                root = gameObject;

            root.SetActive(true);
            if (messageText != null)
                messageText.text = message;

            BindButton(resumeButton, onResume);
            BindButton(helpButton, onHelp);
            BindButton(quitButton, onQuit);

            FocusResume();
        }

        public void FocusResume()
        {
            UiNavigationUtility.EnsureFocusHighlight(resumeButton);
            UiNavigationUtility.EnsureFocusHighlight(helpButton);
            UiNavigationUtility.EnsureFocusHighlight(quitButton);
            UiNavigationUtility.ConfigureVerticalNavigation(resumeButton, helpButton, quitButton);
            UiNavigationUtility.Select(resumeButton);
        }

        public void Hide()
        {
            UiNavigationUtility.ClearSelectionIf(
                resumeButton != null ? resumeButton.gameObject : null,
                helpButton != null ? helpButton.gameObject : null,
                quitButton != null ? quitButton.gameObject : null);

            if (root != null)
                root.SetActive(false);
        }

        private static void BindButton(Button button, Action handler)
        {
            if (button == null)
                return;

            button.onClick.RemoveAllListeners();
            if (handler != null)
                button.onClick.AddListener(() => handler());
        }
    }
}
