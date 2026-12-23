using UnityEngine;

namespace NutriPick.Nutrition
{
    [CreateAssetMenu(menuName = "NutriPick/Nutrition Rules", fileName = "NutritionRules")]
    public class NutritionRules : ScriptableObject
    {
        public const float DefaultHealthySugarMax = 10f;
        public const float DefaultHealthySodiumMax = 500f;
        public const float DefaultHealthyDrinkSugarMax = 5f;

        [Header("Item health targets")]
        public float fiberTargetGrams = 8f;
        public float proteinTargetGrams = 20f;
        public float sugarTargetGrams = 15f;
        public float sodiumTargetMg = 600f;
        public float fiberWeight = 0.15f;
        public float proteinWeight = 0.15f;
        public float sugarWeight = 0.20f;
        public float sodiumWeight = 0.15f;
        public float processingWeight = 0.10f;
        public float friedWeight = 0.05f;
        public float unsweetenedDrinkBonus = 0.15f;
        [Range(0f, 1f)] public float itemHealthMin = 0.05f;
        [Range(0f, 1f)] public float itemHealthMax = 0.95f;

        [Header("Classification thresholds")]
        public float healthySugarMax = DefaultHealthySugarMax;
        public float healthySodiumMax = DefaultHealthySodiumMax;
        public float healthyDrinkSugarMax = DefaultHealthyDrinkSugarMax;

        public bool IsValid(out string error)
        {
            if (fiberTargetGrams <= 0f || proteinTargetGrams <= 0f || sugarTargetGrams <= 0f || sodiumTargetMg <= 0f)
            {
                error = "nutrition targets must be positive";
                return false;
            }

            if (itemHealthMin > itemHealthMax)
            {
                error = "itemHealthMin must be less than or equal to itemHealthMax";
                return false;
            }

            error = string.Empty;
            return true;
        }
    }
}
