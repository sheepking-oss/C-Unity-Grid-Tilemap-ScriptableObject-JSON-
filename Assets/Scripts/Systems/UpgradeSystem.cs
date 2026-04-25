using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;
using CityBuilder.ScriptableObjects;

namespace CityBuilder.Systems
{
    public class UpgradeSystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private EconomySystem economySystem;

        public System.Action<BuildingInstance> OnBuildingUpgraded;

        public void Initialize(GridSystem grid, EconomySystem economy)
        {
            gridSystem = grid;
            economySystem = economy;
        }

        public bool CanUpgrade(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return false;

            BuildingData data = building.BuildingData;

            if (!data.canUpgrade)
                return false;

            if ((int)building.currentLevel >= data.maxLevel - 1)
                return false;

            int upgradeCost = GetUpgradeCost(building);
            if (!economySystem.CanAfford(upgradeCost))
                return false;

            if (!building.IsFunctional())
                return false;

            if (!MeetsUpgradeConditions(building))
                return false;

            return true;
        }

        private bool MeetsUpgradeConditions(BuildingInstance building)
        {
            BuildingType type = building.BuildingData.buildingType;
            BuildingStats currentStats = building.GetStats();

            switch (type)
            {
                case BuildingType.Residential:
                    return building.currentPopulation >= currentStats.populationCapacity * 0.7f;

                case BuildingType.Commercial:
                case BuildingType.Industrial:
                    return building.currentWorkers >= currentStats.jobsProvided * 0.7f;

                default:
                    return building.ageInDays >= 30;
            }
        }

        public int GetUpgradeCost(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return 0;

            BuildingStats currentStats = building.GetStats();
            return currentStats.upgradeCost;
        }

        public bool TryUpgradeBuilding(BuildingInstance building)
        {
            if (!CanUpgrade(building))
                return false;

            int upgradeCost = GetUpgradeCost(building);
            
            if (!economySystem.SpendMoney(upgradeCost))
                return false;

            building.Upgrade();

            OnBuildingUpgraded?.Invoke(building);

            return true;
        }

        public List<BuildingInstance> GetUpgradableBuildings()
        {
            List<BuildingInstance> upgradable = new List<BuildingInstance>();
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (var building in allBuildings)
            {
                if (CanUpgrade(building))
                {
                    upgradable.Add(building);
                }
            }

            return upgradable;
        }

        public int GetNextLevelPopulationCapacity(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return 0;

            BuildingLevel nextLevel = (BuildingLevel)((int)building.currentLevel + 1);
            BuildingStats nextStats = building.BuildingData.GetStatsForLevel(nextLevel);
            return nextStats.populationCapacity;
        }

        public int GetNextLevelJobsProvided(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return 0;

            BuildingLevel nextLevel = (BuildingLevel)((int)building.currentLevel + 1);
            BuildingStats nextStats = building.BuildingData.GetStatsForLevel(nextLevel);
            return nextStats.jobsProvided;
        }

        public float GetNextLevelTaxRate(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return 0;

            BuildingLevel nextLevel = (BuildingLevel)((int)building.currentLevel + 1);
            BuildingStats nextStats = building.BuildingData.GetStatsForLevel(nextLevel);
            return nextStats.taxRate;
        }

        public string GetUpgradeRequirementsText(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return "";

            BuildingType type = building.BuildingData.buildingType;
            BuildingStats currentStats = building.GetStats();

            switch (type)
            {
                case BuildingType.Residential:
                    int requiredResidents = (int)(currentStats.populationCapacity * 0.7f);
                    return $"需要 {requiredResidents}/{currentStats.populationCapacity} 居民";

                case BuildingType.Commercial:
                case BuildingType.Industrial:
                    int requiredWorkers = (int)(currentStats.jobsProvided * 0.7f);
                    return $"需要 {requiredWorkers}/{currentStats.jobsProvided} 工人";

                default:
                    return $"需要建成 30 天 (当前: {building.ageInDays} 天)";
            }
        }
    }
}
