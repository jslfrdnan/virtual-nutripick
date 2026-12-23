using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NutriPick.Content;
using NutriPick.Quests;

namespace NutriPick.UI
{
    public class FinalResultPresenter : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text subtitleText;
        public TMP_Text taskText;
        public TMP_Text nutritionText;
        public TMP_Text warningText;
        public TMP_Text closingText;
        public TMP_Text disclaimerText;
        public TMP_Text inputHint;
        public Button retryButton;
        public Button nextButton;

        public void Show(QuestEvaluation evaluation, LevelDefinition level, Action onRetry, Action onNext)
        {
            if (root != null)
                root.SetActive(true);

            bool finalLevel = level != null && level.isFinalLevel;
            if (titleText != null)
                titleText.text = finalLevel ? "HASIL AKHIR" : "HASIL LEVEL";
            if (subtitleText != null)
                subtitleText.text = Subtitle(evaluation, level);

            if (taskText != null)
                taskText.text = BuildTasks(evaluation);
            if (nutritionText != null)
                nutritionText.text = BuildNutrition(evaluation);
            if (warningText != null)
            {
                bool hasWarning = evaluation != null && evaluation.warnings != null && evaluation.warnings.Length > 0;
                warningText.text = hasWarning
                    ? string.Join("\n", evaluation.warnings)
                    : "Tidak ada batas makan yang terlampaui.";
                warningText.color = hasWarning
                    ? new Color(0.95f, 0.42f, 0.36f)
                    : new Color(0.30f, 0.69f, 0.31f);
            }

            if (closingText != null)
                closingText.text = "PILIHAN KECIL, DAMPAK BESAR!";
            if (disclaimerText != null)
                disclaimerText.text = "Game edukasi, bukan nasihat medis. Nilai gizi adalah perkiraan.";

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() => onRetry?.Invoke());
            }
            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(() => onNext?.Invoke());
                nextButton.gameObject.SetActive(onNext != null);
            }

            UiNavigationUtility.EnsureFocusHighlight(retryButton);
            UiNavigationUtility.EnsureFocusHighlight(nextButton);
            UiNavigationUtility.ConfigureHorizontalNavigation(retryButton, nextButton);
            UiNavigationUtility.SetButtonLabel(nextButton, finalLevel ? "LIHAT RINGKASAN" : "NEXT LEVEL");
            inputHint = UiNavigationUtility.EnsureInputHint(
                root != null ? root.transform : null,
                inputHint,
                "D-pad / left stick: pilih · A / Enter: konfirmasi",
                titleText,
                new Vector2(0f, -455f),
                createIfMissing: true);

            // After a successful serve, continue is the expected default action.
            // Retry remains reachable by navigating left.
            var initial = nextButton != null && nextButton.gameObject.activeSelf ? nextButton : retryButton;
            UiNavigationUtility.Select(initial);
        }

        public void Hide()
        {
            UiNavigationUtility.ClearSelectionIf(
                retryButton != null ? retryButton.gameObject : null,
                nextButton != null ? nextButton.gameObject : null);

            if (root != null)
                root.SetActive(false);
        }

        private static string Subtitle(QuestEvaluation evaluation, LevelDefinition level)
        {
            string questName = evaluation != null && evaluation.quest != null
                ? evaluation.quest.displayName
                : "Quest";
            string levelName = level != null ? level.displayName : "Level";
            return questName + " · " + levelName;
        }

        private static string BuildTasks(QuestEvaluation evaluation)
        {
            if (evaluation == null || evaluation.tasks.Count == 0)
                return "Tidak ada task.";

            var builder = new StringBuilder();
            builder.Append("TASK");
            foreach (var task in evaluation.tasks)
            {
                builder.Append('\n');
                builder.Append(task.ProgressLabel());
            }

            return builder.ToString();
        }

        private static string BuildNutrition(QuestEvaluation evaluation)
        {
            if (evaluation == null || evaluation.totals == null)
                return "—";

            var totals = evaluation.totals;
            var builder = new StringBuilder();
            builder.Append("GIZI PIRING");
            foreach (var nutrient in NutrientDisplay.PlateSummaryNutrients)
            {
                builder.Append('\n');
                builder.Append(NutrientDisplay.NutrientLabel(nutrient));
                builder.Append(": ");
                builder.Append(NutrientDisplay.FormatValue(nutrient, totals.Get(nutrient)));
            }

            return builder.ToString();
        }
    }
}
