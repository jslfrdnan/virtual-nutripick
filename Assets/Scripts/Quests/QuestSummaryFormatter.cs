using System.Text;
using UnityEngine;

namespace NutriPick.Quests
{
    public static class QuestSummaryFormatter
    {
        public static string Build(QuestDefinition activeQuest, int levelIndex)
        {
            if (activeQuest == null || activeQuest.levels == null || activeQuest.levels.Length == 0)
                return "QUEST\nPilih kelompok saat game dimulai.";

            int index = Mathf.Clamp(levelIndex - 1, 0, activeQuest.levels.Length - 1);
            var tasks = activeQuest.levels[index];
            var builder = new StringBuilder();
            builder.Append("QUEST AKTIF\n");
            builder.Append(activeQuest.displayName).Append(" · usia ").Append(activeQuest.ageRange).Append('\n');
            builder.Append(tasks != null ? tasks.label.ToUpperInvariant() : "LEVEL").Append('\n');
            if (tasks != null)
            {
                builder.Append(NutrientDisplay.CategoryLabel(tasks.requiredA)).Append(" + ");
                builder.Append(NutrientDisplay.CategoryLabel(tasks.requiredB)).Append('\n');
                if (tasks.targetA != null)
                {
                    builder.Append(NutrientDisplay.NutrientLabel(tasks.targetA.nutrient)).Append(" ≥ ");
                    builder.Append(NutrientDisplay.FormatAmount(tasks.targetA.minimum, tasks.targetA.nutrient)).Append('\n');
                }
                if (tasks.targetB != null)
                {
                    builder.Append(NutrientDisplay.NutrientLabel(tasks.targetB.nutrient)).Append(" ≥ ");
                    builder.Append(NutrientDisplay.FormatAmount(tasks.targetB.minimum, tasks.targetB.nutrient));
                }
            }

            return builder.ToString();
        }
    }
}
