using NUnit.Framework;
using UnityEngine;
using NutriPick.Interaction;
using NutriPick.Nutrition;
using NutriPick.Quests;
using NutriPick.Utilities;

namespace NutriPick.Tests
{
    public class RefactorFoundationTests
    {
        private FoodData CreateFood(string id, FoodCompositionCategory category, float protein = 5f, float fiber = 2f, float sodium = 100f)
        {
            var food = ScriptableObject.CreateInstance<FoodData>();
            food.id = id;
            food.displayName = id;
            food.description = "test";
            food.composition = category;
            food.processing = ProcessingLevel.Minimal;
            food.calories = 150;
            food.protein = protein;
            food.carbs = 20f;
            food.fat = 3f;
            food.fiber = fiber;
            food.addedSugar = 0f;
            food.sodium = sodium;
            food.vitaminA = 10f;
            food.vitaminC = 20f;
            food.vitaminD = 1.5f;
            food.calcium = 50f;
            food.iron = 2.5f;
            food.portionLabel = "100 g";
            return food;
        }

        [Test]
        public void NutrientDisplayCoversAllTwelveNutrientsAndLabels()
        {
            Assert.AreEqual(12, NutrientDisplay.AllNutrients.Length);
            Assert.AreEqual("KARBO", NutrientDisplay.CategoryLabel(FoodCompositionCategory.Carbohydrate, false));
            Assert.AreEqual("KARBOHIDRAT", NutrientDisplay.CategoryLabel(FoodCompositionCategory.Carbohydrate, true));

            var food = CreateFood("test_food", FoodCompositionCategory.Protein, protein: 12.5f);
            try
            {
                Assert.AreEqual(150f, food.GetNutrient(NutrientType.Calories));
                Assert.AreEqual(12.5f, food.GetNutrient(NutrientType.Protein));
                Assert.AreEqual(1.5f, food.GetNutrient(NutrientType.VitaminD));
                Assert.AreEqual(50f, food.GetNutrient(NutrientType.Calcium));
                Assert.AreEqual("12,5 g", NutrientDisplay.FormatAmount(12.5f, NutrientType.Protein));
                Assert.AreEqual("150 kkal", NutrientDisplay.FormatValue(NutrientType.Calories, 150f));
                Assert.AreEqual("50 mg", NutrientDisplay.FormatValue(NutrientType.Calcium, 50f));
            }
            finally
            {
                Object.DestroyImmediate(food);
            }
        }

        [Test]
        public void FoodClassifierUsesDefaultThresholdsWhenRulesIsNull()
        {
            var healthy = CreateFood("healthy", FoodCompositionCategory.Vegetable, sodium: 100f);
            var salty = CreateFood("salty", FoodCompositionCategory.Vegetable, sodium: 900f);
            try
            {
                Assert.AreEqual(FoodHealthLabel.Healthy, FoodClassifier.Resolve(healthy, null));
                Assert.AreEqual(FoodHealthLabel.LessHealthy, FoodClassifier.Resolve(salty, null));
            }
            finally
            {
                Object.DestroyImmediate(healthy);
                Object.DestroyImmediate(salty);
            }
        }

        [Test]
        public void QuestSummaryFormatterHandlesNullAndValidQuest()
        {
            StringAssert.Contains("QUEST", QuestSummaryFormatter.Build(null, 1));

            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.displayName = "Anak";
            quest.ageRange = "6-12";
            quest.levels = new[]
            {
                new QuestLevelTasks
                {
                    label = "Sarapan",
                    requiredA = FoodCompositionCategory.Protein,
                    requiredB = FoodCompositionCategory.Fruit,
                    targetA = new QuestNutrientTarget { nutrient = NutrientType.Protein, minimum = 15f },
                    targetB = new QuestNutrientTarget { nutrient = NutrientType.Calcium, minimum = 330f }
                }
            };
            try
            {
                string summary = QuestSummaryFormatter.Build(quest, 1);
                StringAssert.Contains("QUEST AKTIF", summary);
                StringAssert.Contains("PROTEIN + BUAH", summary);
                StringAssert.Contains("15 g", summary);
                StringAssert.Contains("330 mg", summary);
            }
            finally
            {
                Object.DestroyImmediate(quest);
            }
        }

        [Test]
        public void TransformFindDeepChildLocatesNestedInactiveObject()
        {
            var root = new GameObject("Root");
            var mid = new GameObject("Mid");
            var leaf = new GameObject("Leaf");
            mid.transform.SetParent(root.transform, false);
            leaf.transform.SetParent(mid.transform, false);
            leaf.SetActive(false);

            try
            {
                Assert.AreEqual(leaf.transform, root.transform.FindDeepChild("Leaf"));
                Assert.IsNull(root.transform.FindDeepChild("Missing"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PlateControllerCachesFoodsAndValidatesCount()
        {
            var plateGo = new GameObject("Plate");
            var plate = plateGo.AddComponent<PlateController>();
            var slot1Go = new GameObject("Slot1");
            var slot2Go = new GameObject("Slot2");
            slot1Go.transform.SetParent(plateGo.transform, false);
            slot2Go.transform.SetParent(plateGo.transform, false);
            var slot1 = slot1Go.AddComponent<PlateSlot>();
            var slot2 = slot2Go.AddComponent<PlateSlot>();
            plate.slots = new[] { slot1, slot2 };
            plate.BindSlots();
            plate.ConfigureQuest(null, 1, 2, false);

            var foodData = CreateFood("nasi", FoodCompositionCategory.Carbohydrate);
            var foodGo = new GameObject("Nasi");
            var item = foodGo.AddComponent<FoodItem>();
            item.data = foodData;

            try
            {
                Assert.IsFalse(plate.CanServe(out var reason));
                StringAssert.Contains("2", reason);
                Assert.IsTrue(slot1.TryPlace(item));
                Assert.AreEqual(1, plate.Count);
                Assert.AreSame(plate.Foods, plate.Foods, "Cached Foods list should be reused when clean.");
                Assert.IsFalse(plate.CanServe(out reason));
                StringAssert.Contains("1", reason);
            }
            finally
            {
                Object.DestroyImmediate(foodGo);
                Object.DestroyImmediate(foodData);
                Object.DestroyImmediate(plateGo);
            }
        }
    }
}
