using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using NutriPick.Content;
using NutriPick.Interaction;
using NutriPick.Nutrition;
using NutriPick.Player;
using NutriPick.Quests;
using NutriPick.UI;
using NutriPick.Utilities;

namespace NutriPick.Flow
{
    public class LevelFlowController : MonoBehaviour
    {
        public LevelDefinition level;
        public string firstSceneName = "MainVR";
        public NutritionRules rules;
        public PlateController plate;
        public FoodStand[] stands;
        public ServeStation serveStation;
        public FirstPersonController player;
        public ReticleInteractor reticle;
        public HeldFoodCarrier carrier;
        public GamepadInput input;
        public HudRoot hud;
        public QuestDefinition quest;
        public QuestDefinition[] questOptions;

        public InteractionPrompt prompt => hud != null ? hud.prompt : null;
        public FoodInfoCardPresenter infoCard => hud != null ? hud.infoCard : null;
        public FoodCardGridPresenter foodCards => hud != null ? hud.foodCards : null;
        public MealStatusBarPresenter mealStatus => hud != null ? hud.mealStatus : null;
        public FinalResultPresenter finalResult => hud != null ? hud.finalResult : null;
        public StartGuidePresenter startGuide => hud != null ? hud.startGuide : null;
        public QuestSelectPresenter questSelect => hud != null ? hud.questSelect : null;
        public CampaignSummaryPresenter campaignSummary => hud != null ? hud.campaignSummary : null;
        public PauseMenuPresenter pauseMenu => hud != null ? hud.pauseMenu : null;

        public bool IsPaused { get; private set; }
        public bool IsReportOpen { get; private set; }
        public bool IsLevelStarted => levelStarted;
        public GamepadInput Input => input;
        public QuestDefinition Quest => quest;

        private readonly List<FoodData> previewBuffer = new List<FoodData>(8);
        private string lastPauseMessage = "Permainan dijeda";
        private bool introFromPause;
        private bool isServing;
        private bool disconnectPaused;
        private bool levelStarted;
        private string serveHint;
        private bool serveHintDirty = true;

        private void Start()
        {
            if (level == null)
            {
                Debug.LogError("[NutriPick] LevelFlowController has no LevelDefinition.");
                enabled = false;
                return;
            }

            ResolveSceneReferences();

            var session = GameSession.EnsureExists();
            session.BeginLevel(level.levelIndex);

            if (session.HasQuest)
                quest = session.quest;
            if (quest == null && level.levelIndex != 1)
                quest = ResolveDefaultQuest();
            if (quest != null)
                session.SelectQuest(quest);

            ApplyQuestToPlate();

            if (carrier != null)
                carrier.Changed += RefreshPreview;
            if (plate != null)
                plate.PlateChanged += OnPlateChanged;
            if (serveStation != null)
                serveStation.onServe.AddListener(TryServe);

            hud?.HideAllOverlays();

            if (level.levelIndex == 1 && startGuide != null && !session.HasSeenIntro)
                OpenStartGuide(false);
            else if (!session.HasQuest && questSelect != null)
                OpenQuestSelect();
            else
                StartLevel();
        }

        private void ResolveSceneReferences()
        {
            if (player == null)
                player = FindAnyObjectByType<FirstPersonController>();
            if (input == null && player != null)
                input = player.GetComponent<GamepadInput>();
            if (reticle == null)
                reticle = FindAnyObjectByType<ReticleInteractor>();
            if (carrier == null && player != null)
                carrier = player.GetComponent<HeldFoodCarrier>();
            if (carrier == null)
                carrier = FindAnyObjectByType<HeldFoodCarrier>();
            if (plate == null)
                plate = FindAnyObjectByType<PlateController>();
            if (serveStation == null)
                serveStation = FindAnyObjectByType<ServeStation>();
            if (hud == null)
                hud = FindFirstObjectByType<HudRoot>(FindObjectsInactive.Include);
            hud?.ResolveMissingReferences();
        }

        public void StartLevel()
        {
            if (levelStarted || level == null)
                return;

            if (quest == null)
                quest = ResolveDefaultQuest();
            ApplyQuestToPlate();

            if (questSelect != null && questSelect.IsOpen)
                questSelect.Hide();

            levelStarted = true;
            SetInteractionEnabled(true);

            foodCards?.Bind(level.foodPool, rules);
            mealStatus?.SetNeutral(quest, level.levelIndex);
            hud?.SetGameplayHudVisible(true);

            OnPlateChanged();
        }

        public void RebindLevel(LevelDefinition definition)
        {
            if (definition == null)
                return;

            level = definition;
            ApplyQuestToPlate();
            foodCards?.Bind(definition.foodPool, rules);
            mealStatus?.SetNeutral(quest, definition.levelIndex);
            OnPlateChanged();
        }

        public void TryServe()
        {
            if (!levelStarted)
                return;

            ServeInternal();
        }

        public void Pause(bool force, string message)
        {
            if (IsPaused && !force)
                return;

            IsPaused = true;
            lastPauseMessage = message;
            SetInteractionEnabled(false);
            prompt?.Hide();
            hud?.SetSprintVisible(false);
            pauseMenu?.Show(message, Resume, ShowGuideFromPause, Quit);
        }

        public void Resume()
        {
            IsPaused = false;
            pauseMenu?.Hide();
            SetInteractionEnabled(true);
            hud?.SetGameplayHudVisible(true);
        }

        public string GetServeReason()
        {
            if (plate == null)
                return "A: Sajikan";

            if (plate.CanServe(out var reason))
            {
                InvalidateServeHint();
                return "A: Sajikan";
            }

            if (serveHintDirty || string.IsNullOrEmpty(serveHint))
            {
                serveHint = QuestHintBuilder.Build(
                    plate.Evaluation, level, plate.Foods, plate.RequiredItems);
                if (string.IsNullOrWhiteSpace(serveHint))
                    serveHint = reason;
                serveHintDirty = false;
            }

            return serveHint;
        }

        private void Update()
        {
            hud?.SetSprintVisible(
                levelStarted && !IsPaused && !IsReportOpen && player != null && player.IsSprinting);

            if (!levelStarted || input == null)
                return;

            if (IsPaused)
            {
                if (input.PausePressed)
                    Resume();
                return;
            }

            if (IsReportOpen)
                return;

            if (input.PausePressed)
            {
                Pause(false, "Permainan dijeda");
                return;
            }

            if (input.GamepadConnected)
            {
                disconnectPaused = false;
            }
            else if (input.HadGamepad && !disconnectPaused)
            {
                disconnectPaused = true;
                Pause(true, "Controller terputus. Sambungkan kembali atau gunakan keyboard.");
                return;
            }

            if (input.ServePressed)
                TryServe();
        }

        private void OnDestroy()
        {
            if (plate != null)
                plate.PlateChanged -= OnPlateChanged;
            if (carrier != null)
                carrier.Changed -= RefreshPreview;
            if (serveStation != null)
                serveStation.onServe.RemoveListener(TryServe);
        }

        private void ApplyQuestToPlate()
        {
            if (plate == null)
                return;

            plate.ConfigureQuest(
                quest,
                level != null ? level.levelIndex : 1,
                ResolvePlateMinItems(),
                level != null && level.requiresDrink);
            plate.SetVisualScale(quest != null ? quest.plateScale : 1f);
            InvalidateServeHint();
        }

        private int ResolvePlateMinItems()
        {
            if (quest != null && quest.plateMinItems > 0)
                return quest.plateMinItems;

            return level != null ? level.minItems : 5;
        }

        private void InvalidateServeHint()
        {
            serveHintDirty = true;
            serveHint = null;
        }

        private QuestDefinition ResolveDefaultQuest()
        {
            var session = GameSession.Instance;
            if (session != null && session.HasQuest)
                return session.quest;

            if (quest != null)
                return quest;

            if (questOptions != null)
            {
                foreach (var option in questOptions)
                {
                    if (option != null)
                        return option;
                }
            }

            return null;
        }

        private QuestDefinition ResolveQuestForDisplay()
        {
            if (quest != null)
                return quest;
            if (GameSession.Instance != null && GameSession.Instance.HasQuest)
                return GameSession.Instance.quest;
            return ResolveDefaultQuest();
        }

        private void SetInteractionEnabled(bool enabled)
        {
            if (player != null)
                player.SetControlEnabled(enabled);
            if (reticle != null)
                reticle.enabled = enabled;
        }

        private void OpenStartGuide(bool fromPause)
        {
            if (startGuide == null)
            {
                if (fromPause)
                    Resume();
                else
                    StartLevel();
                return;
            }

            introFromPause = fromPause;
            pauseMenu?.Hide();
            SetInteractionEnabled(false);
            prompt?.Hide();
            hud?.SetGameplayHudVisible(false);

            startGuide.SetQuestSummary(QuestSummaryFormatter.Build(ResolveQuestForDisplay(), level.levelIndex));
            startGuide.Show(OnStartGuideClosed);
        }

        private void ShowGuideFromPause()
        {
            if (!IsPaused || startGuide == null)
                return;

            OpenStartGuide(true);
        }

        private void OnStartGuideClosed()
        {
            if (introFromPause)
            {
                introFromPause = false;
                pauseMenu?.Show(lastPauseMessage, Resume, ShowGuideFromPause, Quit);
                return;
            }

            GameSession.Instance?.MarkIntroSeen();
            if (GameSession.Instance != null && !GameSession.Instance.HasQuest && questSelect != null)
                OpenQuestSelect();
            else
                StartLevel();
        }

        private void OpenQuestSelect()
        {
            if (questSelect == null)
            {
                StartLevel();
                return;
            }

            SetInteractionEnabled(false);
            prompt?.Hide();
            hud?.SetGameplayHudVisible(false);
            questSelect.Show(questOptions, OnQuestChosen);
        }

        private void OnQuestChosen(QuestDefinition chosen)
        {
            if (chosen == null)
                return;

            quest = chosen;
            GameSession.Instance?.SelectQuest(chosen);
            ApplyQuestToPlate();
            StartLevel();
        }

        private void OnPlateChanged()
        {
            InvalidateServeHint();
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (level == null)
                return;

            previewBuffer.Clear();
            if (plate != null)
            {
                var plated = plate.Foods;
                for (int i = 0; i < plated.Count; i++)
                    previewBuffer.Add(plated[i]);
            }

            bool hasRoom = plate == null || plate.Count < plate.Capacity;
            if (hasRoom && carrier != null && carrier.Current != null && carrier.Current.data != null)
                previewBuffer.Add(carrier.Current.data);

            var evaluation = QuestEvaluator.Evaluate(previewBuffer, quest, level.levelIndex);
            mealStatus?.SetEvaluation(evaluation);
        }

        private void ServeInternal()
        {
            if (isServing || IsReportOpen || plate == null)
                return;

            if (!plate.CanServe(out _))
            {
                prompt?.Show(GetServeReason());
                return;
            }

            isServing = true;
            plate.Lock();
            serveStation?.SetEnabled(false);
            prompt?.Hide();
            infoCard?.Hide();

            SfxPlayer.Instance?.PlayServe();

            var evaluation = QuestEvaluator.Evaluate(plate.Foods, quest, level.levelIndex);
            GameSession.Instance.RecordResult(level.levelIndex, evaluation);
            mealStatus?.SetEvaluation(evaluation);

            StartCoroutine(ShowReportAfterDelay(evaluation));
        }

        private IEnumerator ShowReportAfterDelay(QuestEvaluation evaluation)
        {
            yield return new WaitForSeconds(1.0f);

            IsReportOpen = true;
            SetInteractionEnabled(false);
            finalResult?.Show(evaluation, level, Retry, Next);
            SfxPlayer.Instance?.PlayReport();
        }

        private void Retry()
        {
            SceneLoader.Load(SceneManager.GetActiveScene().name);
        }

        private void Next()
        {
            if (level.isFinalLevel)
            {
                ShowCampaignSummary();
                return;
            }

            if (!string.IsNullOrWhiteSpace(level.nextSceneName))
                SceneLoader.Load(level.nextSceneName);
            else
                Restart();
        }

        private void ShowCampaignSummary()
        {
            var session = GameSession.Instance;
            if (campaignSummary == null || session == null)
            {
                Restart();
                return;
            }

            finalResult?.Hide();
            IsReportOpen = true;
            campaignSummary.Show(quest, session.results, session.TotalNutrition(), Restart);
        }

        private void Restart()
        {
            GameSession.Instance?.ResetSession();
            SceneLoader.Load(firstSceneName);
        }

        private void Quit()
        {
            Application.Quit();
        }
    }
}
