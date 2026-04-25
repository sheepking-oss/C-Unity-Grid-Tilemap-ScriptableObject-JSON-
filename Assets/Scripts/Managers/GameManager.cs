using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Systems;
using CityBuilder.Data;
using CityBuilder.ScriptableObjects;
using CityBuilder.Enums;

namespace CityBuilder.Managers
{
    public class GameManager : MonoBehaviour
    {
        [Header("System References")]
        public GridSystem gridSystem;
        public RoadSystem roadSystem;
        public CoverageSystem coverageSystem;
        public BuildingSystem buildingSystem;
        public EconomySystem economySystem;
        public PopulationSystem populationSystem;
        public PollutionSystem pollutionSystem;
        public HappinessSystem happinessSystem;
        public UpgradeSystem upgradeSystem;
        public TimeSystem timeSystem;
        public EventSystem eventSystem;
        public StatisticsSystem statisticsSystem;
        public SaveLoadSystem saveLoadSystem;

        [Header("Game Settings")]
        public int gridWidth = 50;
        public int gridHeight = 50;
        public float startingMoney = 10000f;
        public string cityName = "New City";

        [Header("Building Data References")]
        public List<BuildingData> allBuildingData;

        private Dictionary<string, BuildingData> buildingDataLookup;
        private bool isInitialized = false;

        public static GameManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeBuildingLookup();
        }

        private void InitializeBuildingLookup()
        {
            buildingDataLookup = new Dictionary<string, BuildingData>();
            if (allBuildingData != null)
            {
                foreach (var data in allBuildingData)
                {
                    if (data != null && !buildingDataLookup.ContainsKey(data.buildingName))
                    {
                        buildingDataLookup[data.buildingName] = data;
                    }
                }
            }
        }

        private void Start()
        {
            InitializeGame();
        }

        public void InitializeGame()
        {
            if (isInitialized)
                return;

            gridSystem.Initialize(gridWidth, gridHeight);
            roadSystem.Initialize(gridSystem);
            coverageSystem.Initialize(gridSystem, roadSystem);

            if (timeSystem != null)
            {
                economySystem.Initialize(gridSystem, timeSystem, startingMoney);
            }
            else
            {
                economySystem.Initialize(gridSystem, startingMoney);
                Debug.LogWarning("TimeSystem 为空，EconomySystem 可能无法正确判断结算日期");
            }

            populationSystem.Initialize(gridSystem);
            pollutionSystem.Initialize(gridSystem);
            happinessSystem.Initialize(gridSystem, populationSystem, pollutionSystem);
            buildingSystem.Initialize(gridSystem, populationSystem, pollutionSystem, happinessSystem);
            upgradeSystem.Initialize(gridSystem, economySystem);
            timeSystem.Initialize();
            eventSystem.Initialize(timeSystem, economySystem, populationSystem, happinessSystem);
            statisticsSystem.Initialize(gridSystem, timeSystem, economySystem, populationSystem, pollutionSystem, happinessSystem);

            SubscribeToEvents();

            isInitialized = true;
            Debug.Log("游戏初始化完成！");
        }

        private void SubscribeToEvents()
        {
            timeSystem.OnDayChanged += OnDayChanged;
            timeSystem.OnMonthChanged += OnMonthChanged;
            timeSystem.OnYearChanged += OnYearChanged;

            gridSystem.OnBuildingPlaced += OnBuildingPlaced;
            gridSystem.OnBuildingRemoved += OnBuildingRemoved;

            upgradeSystem.OnBuildingUpgraded += OnBuildingUpgraded;

            eventSystem.OnEventTriggered += OnEventTriggered;
        }

        private void OnDayChanged()
        {
            roadSystem.UpdateRoadConnectionsIfDirty();
            coverageSystem.UpdateAllCoverage();

            buildingSystem.UpdateBuildings();
            populationSystem.UpdatePopulation();
            populationSystem.DistributeWorkers();
            pollutionSystem.UpdatePollution();
            happinessSystem.UpdateHappiness();

            bool settlementSuccess = economySystem.TryDailySettlement();
            if (settlementSuccess)
            {
                Debug.Log($"[GameManager] 日期 {timeSystem.GetDateString()} 结算完成");
            }
            else
            {
                Debug.Log($"[GameManager] 日期 {timeSystem.GetDateString()} 未执行结算（可能已结算）");
            }

            eventSystem.CheckForEvents();

            statisticsSystem.RecordDailyStats();
        }

        private void OnMonthChanged()
        {
            Debug.Log($"新的一个月开始了: {timeSystem.GetDateString()}");
        }

        private void OnYearChanged()
        {
            Debug.Log($"新的一年开始了: {timeSystem.year}年");
        }

        private void OnBuildingPlaced(BuildingInstance building, Vector2IntData position)
        {
            Debug.Log($"建筑已放置: {building.BuildingData?.buildingName} 在 {position}");

            if (building.BuildingData.buildingType == BuildingType.Road)
            {
                roadSystem.MarkDirty();
                roadSystem.UpdateRoadConnections();
            }
            else
            {
                bool wasConnected = building.isConnectedToRoad;
                bool isConnected = roadSystem.IsBuildingAdjacentToRoad(building);
                building.isConnectedToRoad = isConnected;

                if (isConnected != wasConnected)
                {
                    if (isConnected)
                    {
                        Debug.Log($"[GameManager] 新放置的建筑 {building.BuildingData?.buildingName} 已连接到道路");
                    }
                    else
                    {
                        Debug.Log($"[GameManager] 新放置的建筑 {building.BuildingData?.buildingName} 未连接到道路");
                    }
                }
            }

            coverageSystem.UpdateAllCoverage();
        }

        private void OnBuildingRemoved(BuildingInstance building)
        {
            Debug.Log($"建筑已移除: {building.BuildingData?.buildingName}");

            if (building.BuildingData.buildingType == BuildingType.Road)
            {
                Vector2IntData removedPos = building.position;

                roadSystem.MarkDirty();
                roadSystem.UpdateRoadConnections();

                roadSystem.RefreshBuildingConnectionsInArea(removedPos, 5f);

                coverageSystem.UpdateAllCoverage();
            }
            else
            {
                coverageSystem.UpdateAllCoverage();
            }
        }

        private void OnBuildingUpgraded(BuildingInstance building)
        {
            Debug.Log($"建筑已升级: {building.BuildingData?.buildingName} 到等级 {building.currentLevel}");
        }

        private void OnEventTriggered(EventData evt)
        {
            string eventTypeString = evt.eventType switch
            {
                EventType.Positive => "积极",
                EventType.Negative => "消极",
                EventType.Neutral => "中性",
                _ => "未知"
            };
            Debug.Log($"[{eventTypeString}事件] {evt.title}: {evt.description}");
        }

        public BuildingData GetBuildingDataByName(string name)
        {
            if (buildingDataLookup.TryGetValue(name, out BuildingData data))
            {
                return data;
            }
            return null;
        }

        public List<BuildingData> GetBuildingsByType(BuildingType type)
        {
            List<BuildingData> result = new List<BuildingData>();
            if (allBuildingData != null)
            {
                foreach (var data in allBuildingData)
                {
                    if (data != null && data.buildingType == type)
                    {
                        result.Add(data);
                    }
                }
            }
            return result;
        }

        public List<BuildingData> GetBuildingsByZone(ZoneType zone)
        {
            List<BuildingData> result = new List<BuildingData>();
            if (allBuildingData != null)
            {
                foreach (var data in allBuildingData)
                {
                    if (data != null && data.zoneType == zone)
                    {
                        result.Add(data);
                    }
                }
            }
            return result;
        }

        public void PauseGame()
        {
            timeSystem.SetPause(true);
        }

        public void ResumeGame()
        {
            timeSystem.SetPause(false);
        }

        public void TogglePause()
        {
            timeSystem.TogglePause();
        }

        public void SetGameSpeed(float speed)
        {
            timeSystem.SetTimeSpeed(speed);
        }

        public bool SaveGame(string fileName = "autosave")
        {
            return saveLoadSystem.SaveGame(fileName);
        }

        public bool LoadGame(string fileName = "autosave")
        {
            return saveLoadSystem.LoadGame(fileName);
        }

        public void NewGame()
        {
            isInitialized = false;
            InitializeGame();
        }

        public CityData GetCurrentCityData()
        {
            CityData data = new CityData
            {
                cityName = cityName,
                day = timeSystem.day,
                month = timeSystem.month,
                year = timeSystem.year,
                timeSpeed = timeSystem.timeSpeed,
                isPaused = timeSystem.isPaused,
                gridWidth = gridSystem.gridWidth,
                gridHeight = gridSystem.gridHeight,
                money = economySystem.money,
                taxRevenue = economySystem.totalTaxRevenue,
                maintenanceCosts = economySystem.totalMaintenanceCosts,
                totalPopulation = populationSystem.GetTotalPopulation(),
                totalHousing = populationSystem.GetTotalHousingCapacity(),
                totalJobs = populationSystem.GetTotalJobs(),
                employedPopulation = populationSystem.GetTotalEmployed(),
                averageHappiness = happinessSystem.GetAverageHappiness(),
                totalPollution = pollutionSystem.GetTotalPollution(),
                buildings = ConvertBuildingsToData(gridSystem.GetAllBuildings()),
                recentEvents = eventSystem.GetRecentEvents(),
                dailyStatistics = statisticsSystem.GetAllStats()
            };

            return data;
        }

        private List<BuildingInstanceData> ConvertBuildingsToData(List<BuildingInstance> buildings)
        {
            List<BuildingInstanceData> dataList = new List<BuildingInstanceData>();

            foreach (var building in buildings)
            {
                BuildingInstanceData data = new BuildingInstanceData
                {
                    buildingDataName = building.buildingDataName,
                    position = building.position,
                    currentLevel = building.currentLevel,
                    currentPopulation = building.currentPopulation,
                    currentWorkers = building.currentWorkers,
                    isConnectedToRoad = building.isConnectedToRoad,
                    hasElectricity = building.hasElectricity,
                    hasWater = building.hasWater,
                    localPollution = building.localPollution,
                    happiness = building.happiness,
                    ageInDays = building.ageInDays
                };
                dataList.Add(data);
            }

            return dataList;
        }

        public void ApplyCityData(CityData data)
        {
            cityName = data.cityName;
            timeSystem.day = data.day;
            timeSystem.month = data.month;
            timeSystem.year = data.year;
            timeSystem.timeSpeed = data.timeSpeed;
            timeSystem.isPaused = data.isPaused;

            timeSystem.ForceResetProcessedMarker();

            economySystem.money = data.money;
            economySystem.totalTaxRevenue = data.taxRevenue;
            economySystem.totalMaintenanceCosts = data.maintenanceCosts;

            economySystem.ForceResetSettlementMarker();

            foreach (var buildingData in data.buildings)
            {
                BuildingData buildingType = GetBuildingDataByName(buildingData.buildingDataName);
                if (buildingType != null)
                {
                    BuildingInstance instance = gridSystem.PlaceBuilding(buildingType, buildingData.position);
                    if (instance != null)
                    {
                        instance.currentLevel = buildingData.currentLevel;
                        instance.currentPopulation = buildingData.currentPopulation;
                        instance.currentWorkers = buildingData.currentWorkers;
                        instance.isConnectedToRoad = buildingData.isConnectedToRoad;
                        instance.hasElectricity = buildingData.hasElectricity;
                        instance.hasWater = buildingData.hasWater;
                        instance.localPollution = buildingData.localPollution;
                        instance.happiness = buildingData.happiness;
                        instance.ageInDays = buildingData.ageInDays;
                    }
                }
            }

            roadSystem.MarkDirty();
            roadSystem.UpdateRoadConnections();

            eventSystem.LoadEvents(data.recentEvents);
            statisticsSystem.LoadStatistics(data.dailyStatistics);

            roadSystem.ForceRefreshAllBuildingConnections();
            coverageSystem.UpdateAllCoverage();
        }

        public void ForceRefreshRoadNetwork()
        {
            roadSystem.MarkDirty();
            roadSystem.UpdateRoadConnections();
            coverageSystem.UpdateAllCoverage();
            Debug.Log("[GameManager] 已强制刷新路网和覆盖系统");
        }

        public bool IsBuildingFunctional(BuildingInstance building)
        {
            if (building == null) return false;
            return building.IsFunctional();
        }

        public string GetBuildingStatusDebugInfo(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return "无效的建筑";

            string status = building.IsFunctional() ? "正常运行" : "已停用";
            string roadStatus = building.isConnectedToRoad ? "已连接" : "未连接";
            string powerStatus = building.hasElectricity ? "已供电" : "未供电";
            string waterStatus = building.hasWater ? "已供水" : "未供水";

            return $"建筑: {building.BuildingData.buildingName}\n" +
                   $"状态: {status}\n" +
                   $"道路: {roadStatus}\n" +
                   $"电力: {powerStatus}\n" +
                   $"供水: {waterStatus}\n" +
                   $"人口: {building.currentPopulation}\n" +
                   $"工人: {building.currentWorkers}\n" +
                   $"幸福度: {building.happiness:F1}\n" +
                   $"污染: {building.localPollution:F1}";
        }
    }
}
