using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using NutriPick.Nutrition;

namespace NutriPick.Tests
{
    public class Scene1DataTests
    {
        private readonly List<FoodData> created = new List<FoodData>();

        [TearDown]
        public void TearDown()
        {
            foreach (var food in created)
            {
                if (food != null)
                    Object.DestroyImmediate(food);
            }
            created.Clear();
        }

        private FoodData Food(
            string id,
            FoodCompositionCategory composition,
            int calories,
            float protein,
            float fiber,
            float sugar,
            float sodium,
            ProteinType proteinType = ProteinType.Nabati)
        {
            var food = ScriptableObject.CreateInstance<FoodData>();
            food.id = id;
            food.displayName = id;
            food.description = "Test";
            food.composition = composition;
            food.processing = ProcessingLevel.Minimal;
            food.isFried = false;
            food.isDrink = false;
            food.calories = calories;
            food.protein = protein;
            food.carbs = 10f;
            food.fat = 2f;
            food.fiber = fiber;
            food.addedSugar = sugar;
            food.sodium = sodium;
            food.portionLabel = "100 g";
            food.hasProteinType = true;
            food.proteinType = proteinType;
            created.Add(food);
            return food;
        }

        [Test]
        public void ProteinTypeCanBeAssigned()
        {
            var food = Food("tempe", FoodCompositionCategory.Protein, 100, 9f, 1.5f, 0f, 120f, ProteinType.Nabati);
            Assert.IsTrue(food.hasProteinType);
            Assert.AreEqual(ProteinType.Nabati, food.proteinType);
        }
    }
}
