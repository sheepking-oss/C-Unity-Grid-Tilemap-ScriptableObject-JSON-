using System;
using CityBuilder.Enums;
using CityBuilder.ScriptableObjects;

namespace CityBuilder.Data
{
    [Serializable]
    public class BuildingInstance
    {
        public string buildingDataName;
        public Vector2IntData position;
        public BuildingLevel currentLevel;
        public int currentPopulation;
        public int currentWorkers;
        public bool isConnectedToRoad;
        public bool hasElectricity;
        public bool hasWater;
        public float localPollution;
        public float happiness;
        public int ageInDays;

        [NonSerialized]
        public BuildingData BuildingData;

        [NonSerialized]
        public GameObject VisualObject;

        public BuildingInstance()
        {
            position = new Vector2IntData(0, 0);
            currentLevel = BuildingLevel.Level1;
        }

        public BuildingInstance(BuildingData data, Vector2IntData pos)
        {
            buildingDataName = data.buildingName;
            BuildingData = data;
            position = pos;
            currentLevel = data.baseLevel;
            currentPopulation = 0;
            currentWorkers = 0;
            isConnectedToRoad = false;
            hasElectricity = !data.needsElectricity;
            hasWater = !data.needsWater;
            localPollution = 0f;
            happiness = 50f;
            ageInDays = 0;
        }

        public BuildingStats GetStats()
        {
            return BuildingData != null ? BuildingData.GetStatsForLevel(currentLevel) : new BuildingStats();
        }

        public bool IsFunctional()
        {
            if (BuildingData == null) return false;

            bool functional = true;

            if (BuildingData.needsRoadConnection)
                functional &= isConnectedToRoad;

            if (BuildingData.needsElectricity)
                functional &= hasElectricity;

            if (BuildingData.needsWater)
                functional &= hasWater;

            return functional;
        }

        public void Upgrade()
        {
            if (BuildingData != null && BuildingData.CanUpgradeToLevel(currentLevel))
            {
                currentLevel = (BuildingLevel)((int)currentLevel + 1);
            }
        }
    }
}
