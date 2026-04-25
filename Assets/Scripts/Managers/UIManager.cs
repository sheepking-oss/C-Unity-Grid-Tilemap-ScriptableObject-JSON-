using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Managers;
using CityBuilder.Systems;
using CityBuilder.ScriptableObjects;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Managers
{
    public class UIManager : MonoBehaviour
    {
        [Header("System References")]
        public GameManager gameManager;
        public TimeSystem timeSystem;
        public EconomySystem economySystem;
        public PopulationSystem populationSystem;
        public PollutionSystem pollutionSystem;
        public HappinessSystem happinessSystem;
        public EventSystem eventSystem;
        public StatisticsSystem statisticsSystem;
        public SaveLoadSystem saveLoadSystem;

        [Header("UI Elements")]
        public GameObject buildMenuPanel;
        public GameObject infoPanel;
        public GameObject eventNotification;
        public GameObject pauseOverlay;

        [Header("Text Elements")]
        public TMPro.TMP_Text dateText;
        public TMPro.TMP_Text moneyText;
        public TMPro.TMP_Text populationText;
        public TMPro.TMP_Text happinessText;
        public TMPro.TMP_Text pollutionText;
        public TMPro.TMP_Text speedText;
        public TMPro.TMP_Text pauseText;

        [Header("Building Selection")]
        public BuildingData selectedBuilding;
        public TMPro.TMP_Text selectedBuildingText;

        private Dictionary<BuildingType, List<BuildingData>> buildingsByType;

        private void Start()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            InitializeBuildingLists();
            SubscribeToEvents();
            UpdateUI();
        }

        private void InitializeBuildingLists()
        {
            buildingsByType = new Dictionary<BuildingType, List<BuildingData>>();

            foreach (BuildingType type in System.Enum.GetValues(typeof(BuildingType)))
            {
                if (gameManager != null)
                {
                    List<BuildingData> buildings = gameManager.GetBuildingsByType(type);
                    if (buildings.Count > 0)
                    {
                        buildingsByType[type] = buildings;
                    }
                }
            }
        }

        private void SubscribeToEvents()
        {
            if (timeSystem != null)
            {
                timeSystem.OnDayChanged += OnDayChanged;
                timeSystem.OnMonthChanged += OnMonthChanged;
                timeSystem.OnPauseStateChanged += OnPauseStateChanged;
                timeSystem.OnTimeSpeedChanged += OnTimeSpeedChanged;
            }

            if (economySystem != null)
            {
                economySystem.OnMoneyChanged += OnMoneyChanged;
            }

            if (eventSystem != null)
            {
                eventSystem.OnEventTriggered += OnEventTriggered;
            }
        }

        private void OnDayChanged()
        {
            UpdateUI();
        }

        private void OnMonthChanged()
        {
            UpdateStats();
        }

        private void OnPauseStateChanged(bool isPaused)
        {
            UpdatePauseUI(isPaused);
        }

        private void OnTimeSpeedChanged(float speed)
        {
            UpdateSpeedUI(speed);
        }

        private void OnMoneyChanged(float money)
        {
            UpdateMoneyUI(money);
        }

        private void OnEventTriggered(EventData evt)
        {
            ShowEventNotification(evt);
        }

        public void UpdateUI()
        {
            UpdateDateUI();
            UpdateMoneyUI(economySystem?.GetCurrentMoney() ?? 0f);
            UpdatePopulationUI();
            UpdateHappinessUI();
            UpdatePollutionUI();
            UpdatePauseUI(timeSystem?.isPaused ?? false);
            UpdateSpeedUI(timeSystem?.timeSpeed ?? 1f);
        }

        private void UpdateDateUI()
        {
            if (dateText != null && timeSystem != null)
            {
                dateText.text = timeSystem.GetDateString();
            }
        }

        private void UpdateMoneyUI(float money)
        {
            if (moneyText != null)
            {
                moneyText.text = $"${money:N0}";
                moneyText.color = money >= 0 ? Color.green : Color.red;
            }
        }

        private void UpdatePopulationUI()
        {
            if (populationText != null && populationSystem != null)
            {
                int population = populationSystem.GetTotalPopulation();
                int employed = populationSystem.GetTotalEmployed();
                populationText.text = $"人口: {population} (就业: {employed})";
            }
        }

        private void UpdateHappinessUI()
        {
            if (happinessText != null && happinessSystem != null)
            {
                float happiness = happinessSystem.GetAverageHappiness();
                happinessText.text = $"幸福度: {happiness:F1}%";

                if (happiness >= 70f)
                    happinessText.color = Color.green;
                else if (happiness >= 50f)
                    happinessText.color = Color.yellow;
                else
                    happinessText.color = Color.red;
            }
        }

        private void UpdatePollutionUI()
        {
            if (pollutionText != null && pollutionSystem != null)
            {
                float pollution = pollutionSystem.GetAveragePollution();
                pollutionText.text = $"污染: {pollution:F1}";

                if (pollution <= 20f)
                    pollutionText.color = Color.green;
                else if (pollution <= 50f)
                    pollutionText.color = Color.yellow;
                else
                    pollutionText.color = Color.red;
            }
        }

        private void UpdatePauseUI(bool isPaused)
        {
            if (pauseText != null)
            {
                pauseText.text = isPaused ? "已暂停" : "运行中";
                pauseText.color = isPaused ? Color.yellow : Color.green;
            }

            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(isPaused);
            }
        }

        private void UpdateSpeedUI(float speed)
        {
            if (speedText != null)
            {
                speedText.text = $"速度: {speed}x";
            }
        }

        private void UpdateStats()
        {
            if (statisticsSystem == null)
                return;

            float populationGrowth = statisticsSystem.GetPopulationGrowthRate() * 100;
            float moneyGrowth = statisticsSystem.GetMoneyGrowthRate() * 100;

            Debug.Log($"月度统计 - 人口增长率: {populationGrowth:F1}%, 资金增长率: {moneyGrowth:F1}%");
        }

        private void ShowEventNotification(EventData evt)
        {
            if (eventNotification == null)
                return;

            eventNotification.SetActive(true);

            TMPro.TMP_Text[] texts = eventNotification.GetComponentsInChildren<TMPro.TMP_Text>();
            foreach (var text in texts)
            {
                if (text.name == "Title")
                    text.text = evt.title;
                else if (text.name == "Description")
                    text.text = evt.description;
            }

            CancelInvoke("HideEventNotification");
            Invoke("HideEventNotification", 5f);
        }

        private void HideEventNotification()
        {
            if (eventNotification != null)
            {
                eventNotification.SetActive(false);
            }
        }

        public void SetSelectedBuilding(BuildingData building)
        {
            selectedBuilding = building;

            if (selectedBuildingText != null && building != null)
            {
                selectedBuildingText.text = $"选中: {building.buildingName}";
            }
            else if (selectedBuildingText != null)
            {
                selectedBuildingText.text = "未选中建筑";
            }
        }

        public void ToggleBuildMenu()
        {
            if (buildMenuPanel != null)
            {
                buildMenuPanel.SetActive(!buildMenuPanel.activeSelf);
            }
        }

        public void ToggleInfoPanel()
        {
            if (infoPanel != null)
            {
                infoPanel.SetActive(!infoPanel.activeSelf);
            }
        }

        public void OnPauseButtonClicked()
        {
            timeSystem?.TogglePause();
        }

        public void OnSpeedUpButtonClicked()
        {
            timeSystem?.SpeedUp();
        }

        public void OnSlowDownButtonClicked()
        {
            timeSystem?.SlowDown();
        }

        public void OnSaveButtonClicked()
        {
            saveLoadSystem?.SaveGame("autosave");
        }

        public void OnLoadButtonClicked()
        {
            saveLoadSystem?.LoadGame("autosave");
        }

        public void OnNewGameButtonClicked()
        {
            gameManager?.NewGame();
            UpdateUI();
        }

        public void ShowBuildingInfo(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return;

            BuildingData data = building.BuildingData;
            BuildingStats stats = building.GetStats();

            Debug.Log($"=== 建筑信息 ===");
            Debug.Log($"名称: {data.buildingName}");
            Debug.Log($"等级: {building.currentLevel}");
            Debug.Log($"位置: {building.position}");
            Debug.Log($"人口: {building.currentPopulation}/{stats.populationCapacity}");
            Debug.Log($"工人: {building.currentWorkers}/{stats.jobsProvided}");
            Debug.Log($"幸福度: {building.happiness:F1}");
            Debug.Log($"污染: {building.localPollution:F1}");
            Debug.Log($"功能状态: {(building.IsFunctional() ? "正常" : "停用")}");
            Debug.Log($"道路连接: {(building.isConnectedToRoad ? "是" : "否")}");
            Debug.Log($"电力供应: {(building.hasElectricity ? "是" : "否")}");
            Debug.Log($"供水: {(building.hasWater ? "是" : "否")}");
            Debug.Log($"建成天数: {building.ageInDays}");
        }
    }
}
