using TMPro;
using UnityEngine;
using NutriPick.Utilities;

namespace NutriPick.UI
{
    public class HudRoot : MonoBehaviour
    {
        public FoodCardGridPresenter foodCards;
        public MealStatusBarPresenter mealStatus;
        public InteractionPrompt prompt;
        public FoodInfoCardPresenter infoCard;
        public FinalResultPresenter finalResult;
        public StartGuidePresenter startGuide;
        public QuestSelectPresenter questSelect;
        public CampaignSummaryPresenter campaignSummary;
        public PauseMenuPresenter pauseMenu;
        public TMP_Text sprintIndicator;

        public void ResolveMissingReferences()
        {
            if (foodCards == null)
                foodCards = GetComponentInChildren<FoodCardGridPresenter>(true);
            if (mealStatus == null)
                mealStatus = GetComponentInChildren<MealStatusBarPresenter>(true);
            if (prompt == null)
                prompt = GetComponentInChildren<InteractionPrompt>(true);
            if (infoCard == null)
                infoCard = GetComponentInChildren<FoodInfoCardPresenter>(true);
            if (finalResult == null)
                finalResult = GetComponentInChildren<FinalResultPresenter>(true);
            if (startGuide == null)
                startGuide = GetComponentInChildren<StartGuidePresenter>(true);
            if (questSelect == null)
                questSelect = GetComponentInChildren<QuestSelectPresenter>(true);
            if (campaignSummary == null)
                campaignSummary = GetComponentInChildren<CampaignSummaryPresenter>(true);
            if (pauseMenu == null)
                pauseMenu = GetComponentInChildren<PauseMenuPresenter>(true);
            if (sprintIndicator == null)
                sprintIndicator = transform.FindDeepChild("SprintIndicator")?.GetComponent<TMP_Text>();
        }

        public void HideAllOverlays()
        {
            pauseMenu?.Hide();
            finalResult?.Hide();
            infoCard?.Hide();
            prompt?.Hide();
            questSelect?.Hide();
            campaignSummary?.Hide();
            startGuide?.Hide();
            SetSprintVisible(false);
        }

        public void SetGameplayHudVisible(bool visible)
        {
            if (foodCards != null)
                foodCards.gameObject.SetActive(visible);
            if (mealStatus != null)
                mealStatus.gameObject.SetActive(visible);
            if (prompt != null)
                prompt.gameObject.SetActive(visible);
            if (infoCard != null)
                infoCard.gameObject.SetActive(visible);
        }

        public void SetSprintVisible(bool visible)
        {
            if (sprintIndicator != null)
                sprintIndicator.gameObject.SetActive(visible);
        }
    }
}
