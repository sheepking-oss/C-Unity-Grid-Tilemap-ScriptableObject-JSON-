using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class StatisticsSystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private TimeSystem timeSystem;
        private EconomySystem economySystem;
        private PopulationSystem populationSystem;
        private PollutionSystem pollutionSystem;
        private HappinessSystem happinessSystem;

        private List<DailyStats> dailyStatistics;
        private int maxStatsDays = 365;

        public System.Action<DailyStats> OnDailyStatsRecorded;

        public void Initialize(GridSystem grid, TimeSystem time, EconomySystem economy, PopulationSystem population, PollutionSystem pollution, HappinessSystem happiness)
        {
            gridSystem = grid;
            timeSystem = time;
            economySystem = economy;
            populationSystem = population;
            pollutionSystem = pollution;
            happinessSystem = happiness;
            dailyStatistics = new List<DailyStats>();
        }

        public void RecordDailyStats()
        {
            DailyStats stats = new DailyStats
            {
                day = timeSystem.day,
                month = timeSystem.month,
                year = timeSystem.year,
                population = populationSystem.GetTotalPopulation(),
                happiness = happinessSystem.GetAverageHappiness(),
                money = economySystem.GetCurrentMoney(),
                taxRevenue = economySystem.dailyTaxRevenue,
                maintenance = economySystem.dailyMaintenanceCosts,
                pollution = pollutionSystem.GetTotalPollution(),
                buildingsCount = gridSystem.GetBuildingCount()
            };

            dailyStatistics.Add(stats);

            while (dailyStatistics.Count > maxStatsDays)
            {
                dailyStatistics.RemoveAt(0);
            }

            OnDailyStatsRecorded?.Invoke(stats);
        }

        public List<DailyStats> GetAllStats()
        {
            return new List<DailyStats>(dailyStatistics);
        }

        public List<DailyStats> GetRecentStats(int days)
        {
            if (days <= 0 || dailyStatistics.Count == 0)
                return new List<DailyStats>();

            int startIndex = Mathf.Max(0, dailyStatistics.Count - days);
            return dailyStatistics.GetRange(startIndex, dailyStatistics.Count - startIndex);
        }

        public DailyStats GetStatsByDate(int day, int month, int year)
        {
            foreach (var stats in dailyStatistics)
            {
                if (stats.day == day && stats.month == month && stats.year == year)
                {
                    return stats;
                }
            }
            return null;
        }

        public float GetPopulationGrowthRate(int days = 30)
        {
            if (dailyStatistics.Count < 2)
                return 0f;

            List<DailyStats> recent = GetRecentStats(days);
            if (recent.Count < 2)
                return 0f;

            float startPopulation = recent[0].population;
            float endPopulation = recent[recent.Count - 1].population;

            if (startPopulation == 0)
                return endPopulation > 0 ? 1f : 0f;

            return (endPopulation - startPopulation) / startPopulation;
        }

        public float GetMoneyGrowthRate(int days = 30)
        {
            if (dailyStatistics.Count < 2)
                return 0f;

            List<DailyStats> recent = GetRecentStats(days);
            if (recent.Count < 2)
                return 0f;

            float startMoney = recent[0].money;
            float endMoney = recent[recent.Count - 1].money;

            if (startMoney == 0)
                return 0f;

            return (endMoney - startMoney) / Mathf.Abs(startMoney);
        }

        public float GetAverageDailyRevenue(int days = 30)
        {
            List<DailyStats> recent = GetRecentStats(days);
            if (recent.Count == 0)
                return 0f;

            float total = 0f;
            foreach (var stats in recent)
            {
                total += stats.taxRevenue;
            }

            return total / recent.Count;
        }

        public float GetAverageDailyExpenses(int days = 30)
        {
            List<DailyStats> recent = GetRecentStats(days);
            if (recent.Count == 0)
                return 0f;

            float total = 0f;
            foreach (var stats in recent)
            {
                total += stats.maintenance;
            }

            return total / recent.Count;
        }

        public float GetAverageHappiness(int days = 30)
        {
            List<DailyStats> recent = GetRecentStats(days);
            if (recent.Count == 0)
                return 50f;

            float total = 0f;
            foreach (var stats in recent)
            {
                total += stats.happiness;
            }

            return total / recent.Count;
        }

        public float GetAveragePollution(int days = 30)
        {
            List<DailyStats> recent = GetRecentStats(days);
            if (recent.Count == 0)
                return 0f;

            float total = 0f;
            foreach (var stats in recent)
            {
                total += stats.pollution;
            }

            return total / recent.Count;
        }

        public Dictionary<BuildingType, int> GetBuildingCounts()
        {
            Dictionary<BuildingType, int> counts = new Dictionary<BuildingType, int>();

            List<BuildingInstance> buildings = gridSystem.GetAllBuildings();
            foreach (var building in buildings)
            {
                BuildingType type = building.BuildingData.buildingType;
                if (!counts.ContainsKey(type))
                {
                    counts[type] = 0;
                }
                counts[type]++;
            }

            return counts;
        }

        public Dictionary<ZoneType, int> GetZoneCounts()
        {
            Dictionary<ZoneType, int> counts = new Dictionary<ZoneType, int>();

            List<BuildingInstance> buildings = gridSystem.GetAllBuildings();
            foreach (var building in buildings)
            {
                ZoneType type = building.BuildingData.zoneType;
                if (!counts.ContainsKey(type))
                {
                    counts[type] = 0;
                }
                counts[type]++;
            }

            return counts;
        }

        public void LoadStatistics(List<DailyStats> savedStats)
        {
            dailyStatistics = new List<DailyStats>(savedStats);
        }
    }
}
