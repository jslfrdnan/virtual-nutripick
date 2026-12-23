using System;
using System.Collections.Generic;
using UnityEngine;
using NutriPick.Nutrition;
using NutriPick.Quests;

namespace NutriPick.Interaction
{
    public class PlateController : MonoBehaviour
    {
        public PlateSlot[] slots;
        public int minItems = 5;
        public bool requiresDrink;
        public QuestDefinition quest;
        public int questLevelIndex = 1;
        public bool IsLocked { get; private set; }

        public int Capacity => slots != null ? slots.Length : 0;

        public int RequiredItems
        {
            get
            {
                if (slots != null && slots.Length > 0)
                    return Mathf.Clamp(minItems, 1, slots.Length);

                return Mathf.Max(1, minItems);
            }
        }

        public float VisualScale { get; private set; } = 1f;

        public event Action PlateChanged;

        private readonly List<FoodData> cachedFoods = new List<FoodData>(6);
        private bool foodsDirty = true;
        private QuestEvaluation cachedEvaluation;
        private bool evaluationDirty = true;
        private Transform plateVisual;
        private Vector3 plateVisualBaseScale;

        public IReadOnlyList<FoodData> Foods
        {
            get
            {
                if (foodsDirty)
                {
                    cachedFoods.Clear();
                    if (slots != null)
                    {
                        foreach (var slot in slots)
                        {
                            if (slot != null && slot.Current != null && slot.Current.data != null)
                                cachedFoods.Add(slot.Current.data);
                        }
                    }
                    foodsDirty = false;
                }

                return cachedFoods;
            }
        }

        public int Count => Foods.Count;

        public QuestEvaluation Evaluation
        {
            get
            {
                if (evaluationDirty ||
                    foodsDirty ||
                    cachedEvaluation == null ||
                    cachedEvaluation.quest != quest ||
                    cachedEvaluation.levelIndex != questLevelIndex)
                {
                    cachedEvaluation = QuestEvaluator.Evaluate(Foods, quest, questLevelIndex);
                    evaluationDirty = false;
                }

                return cachedEvaluation;
            }
        }

        private void Awake()
        {
            BindSlots();
        }

        public void BindSlots()
        {
            if (slots == null || slots.Length == 0)
                slots = GetComponentsInChildren<PlateSlot>(true);

            plateVisual = transform.Find("PlateVisual");
            if (plateVisual != null)
                plateVisualBaseScale = plateVisual.localScale;

            foreach (var slot in slots)
            {
                if (slot == null)
                    continue;

                slot.plate = this;
                slot.Changed -= OnSlotChanged;
                slot.Changed += OnSlotChanged;
            }

            InvalidateCache();
        }

        public void ConfigureQuest(QuestDefinition activeQuest, int levelIndex, int minimumItems, bool drinkRequired)
        {
            quest = activeQuest;
            questLevelIndex = levelIndex;
            minItems = minimumItems;
            requiresDrink = drinkRequired;
            evaluationDirty = true;
        }

        public void SetVisualScale(float scale)
        {
            if (scale <= 0f)
                scale = 1f;

            VisualScale = scale;
            if (plateVisual != null && plateVisualBaseScale != Vector3.zero)
                plateVisual.localScale = plateVisualBaseScale * scale;
        }

        private void OnDestroy()
        {
            if (slots == null)
                return;

            foreach (var slot in slots)
            {
                if (slot != null)
                    slot.Changed -= OnSlotChanged;
            }
        }

        private void OnSlotChanged(PlateSlot slot)
        {
            InvalidateCache();
            PlateChanged?.Invoke();
        }

        private void InvalidateCache()
        {
            foodsDirty = true;
            evaluationDirty = true;
        }

        public bool CanServe(out string reason)
        {
            if (IsLocked)
            {
                reason = "Piring sudah disajikan.";
                return false;
            }

            int required = RequiredItems;
            if (Count < required)
            {
                reason = $"Tambahkan {required - Count} makanan lagi";
                return false;
            }

            if (quest != null)
            {
                var evaluation = Evaluation;
                if (!evaluation.AllPassed)
                {
                    reason = evaluation.MissingReason;
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }

        public void Lock()
        {
            IsLocked = true;
            if (slots == null)
                return;

            foreach (var slot in slots)
            {
                if (slot == null)
                    continue;

                slot.Locked = true;
                if (slot.Current != null)
                    slot.Current.InteractionLocked = true;
            }
        }

        public void Clear()
        {
            if (slots != null)
            {
                foreach (var slot in slots)
                {
                    if (slot != null && slot.Current != null)
                        slot.Remove(slot.Current);
                }
            }

            IsLocked = false;
            InvalidateCache();
        }
    }
}
