using UnityEngine;
using CityBuilder.Enums;
using CityBuilder.Data;
using System.Collections.Generic;

namespace CityBuilder.ScriptableObjects
{
    [CreateAssetMenu(fileName = "BuildingData", menuName = "City Builder/Building Data")]
    public class BuildingData : ScriptableObject
    {
        [Header("Basic Info")]
        public string buildingName;
        public string description;
        public BuildingType buildingType;
        public ZoneType zoneType;
        public BuildingLevel baseLevel = BuildingLevel.Level1;
        public int cost;
        public GameObject prefab;

        [Header("Stats per Level")]
        public List<BuildingStats> statsByLevel = new List<BuildingStats>();

        [Header("Visual")]
        public Sprite icon;
        public Color tintColor = Color.white;

        [Header("Upgrade Settings")]
        public bool canUpgrade = true;
        public int maxLevel = 3;

        [Header("Placement")]
        public int width = 1;
        public int height = 1;

        [Header("Connection Requirements")]
        public bool needsRoadConnection = true;
        public bool needsElectricity = true;
        public bool needsWater = true;

        public BuildingStats GetStatsForLevel(BuildingLevel level)
        {
            int index = (int)level;
            if (index >= 0 && index < statsByLevel.Count)
            {
                return statsByLevel[index];
            }
            return statsByLevel.Count > 0 ? statsByLevel[0] : new BuildingStats();
        }

        public bool CanUpgradeToLevel(BuildingLevel currentLevel)
        {
            if (!canUpgrade) return false;
            int nextLevel = (int)currentLevel + 1;
            return nextLevel < maxLevel && nextLevel < statsByLevel.Count;
        }

        public int GetUpgradeCost(BuildingLevel currentLevel)
        {
            BuildingStats currentStats = GetStatsForLevel(currentLevel);
            return currentStats != null ? currentStats.upgradeCost : cost;
        }
    }
}
