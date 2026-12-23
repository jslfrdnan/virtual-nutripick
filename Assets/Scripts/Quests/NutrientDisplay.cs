using System.Globalization;
using NutriPick.Nutrition;

namespace NutriPick.Quests
{
    public static class NutrientDisplay
    {
        public static readonly NutrientType[] AllNutrients =
        {
            NutrientType.Calories,
            NutrientType.Protein,
            NutrientType.Carbohydrate,
            NutrientType.Fat,
            NutrientType.Fiber,
            NutrientType.AddedSugar,
            NutrientType.Sodium,
            NutrientType.VitaminA,
            NutrientType.VitaminC,
            NutrientType.VitaminD,
            NutrientType.Calcium,
            NutrientType.Iron
        };

        public static readonly NutrientType[] PlateSummaryNutrients =
        {
            NutrientType.Calories,
            NutrientType.Protein,
            NutrientType.Carbohydrate,
            NutrientType.Fat,
            NutrientType.Fiber,
            NutrientType.Sodium,
            NutrientType.AddedSugar
        };

        public static float GetNutrient(this FoodData food, NutrientType nutrient)
        {
            if (food == null)
                return 0f;

            return nutrient switch
            {
                NutrientType.Calories => food.calories,
                NutrientType.Protein => food.protein,
                NutrientType.Carbohydrate => food.carbs,
                NutrientType.Fat => food.fat,
                NutrientType.Fiber => food.fiber,
                NutrientType.AddedSugar => food.addedSugar,
                NutrientType.Sodium => food.sodium,
                NutrientType.VitaminA => food.vitaminA,
                NutrientType.VitaminC => food.vitaminC,
                NutrientType.VitaminD => food.vitaminD,
                NutrientType.Calcium => food.calcium,
                NutrientType.Iron => food.iron,
                _ => 0f
            };
        }

        public static string CategoryLabel(FoodCompositionCategory category, bool fullName = false)
        {
            return category switch
            {
                FoodCompositionCategory.Carbohydrate => fullName ? "KARBOHIDRAT" : "KARBO",
                FoodCompositionCategory.Protein => "PROTEIN",
                FoodCompositionCategory.Vegetable => "SAYUR",
                FoodCompositionCategory.Fruit => "BUAH",
                FoodCompositionCategory.Snack => "CAMILAN",
                FoodCompositionCategory.Drink => "MINUMAN",
                _ => fullName ? "CAMPURAN" : "MAKANAN"
            };
        }

        public static string NutrientLabel(NutrientType nutrient)
        {
            return nutrient switch
            {
                NutrientType.Calories => "ENERGI",
                NutrientType.Protein => "PROTEIN",
                NutrientType.Carbohydrate => "KARBO",
                NutrientType.Fat => "LEMAK",
                NutrientType.Fiber => "SERAT",
                NutrientType.AddedSugar => "GULA",
                NutrientType.Sodium => "NATRIUM",
                NutrientType.VitaminA => "VIT A",
                NutrientType.VitaminC => "VIT C",
                NutrientType.VitaminD => "VIT D",
                NutrientType.Calcium => "KALSIUM",
                NutrientType.Iron => "BESI",
                _ => "GIZI"
            };
        }

        public static string Unit(NutrientType nutrient)
        {
            return nutrient switch
            {
                NutrientType.Calories => "kkal",
                NutrientType.VitaminA => "µg",
                NutrientType.VitaminD => "µg",
                NutrientType.VitaminC => "mg",
                NutrientType.Sodium => "mg",
                NutrientType.Calcium => "mg",
                NutrientType.Iron => "mg",
                _ => "g"
            };
        }

        public static string FormatValue(NutrientType nutrient, float value)
        {
            string unit = Unit(nutrient);
            string pattern = nutrient == NutrientType.Calories || unit == "mg" ? "0" : "0.#";
            return value.ToString(pattern, CultureInfo.InvariantCulture) + " " + unit;
        }

        public static string FormatAmount(float value, NutrientType nutrient = NutrientType.Protein)
        {
            return FormatValue(nutrient, value).Replace('.', ',');
        }
    }
}
