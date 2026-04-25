using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class EconomySystem : MonoBehaviour
    {
        private GridSystem gridSystem;

        public float money = 10000f;
        public float totalTaxRevenue = 0f;
        public float totalMaintenanceCosts = 0f;
        public float dailyTaxRevenue = 0f;
        public float dailyMaintenanceCosts = 0f;

        public System.Action<float> OnMoneyChanged;
        public System.Action<float, float> OnDailySettlement;

        public void Initialize(GridSystem grid, float startingMoney = 10000f)
        {
            gridSystem = grid;
            money = startingMoney;
        }

        public void DailyUpdate()
        {
            CalculateDailyRevenue();
            CalculateDailyExpenses();
            ApplyDailySettlement();
        }

        private void CalculateDailyRevenue()
        {
            dailyTaxRevenue = 0f;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                BuildingStats stats = building.GetStats();
                float buildingTax = 0f;

                switch (building.BuildingData.buildingType)
                {
                    case BuildingType.Residential:
                        buildingTax = building.currentPopulation * stats.taxRate;
                        break;
                    case BuildingType.Commercial:
                        buildingTax = building.currentWorkers * stats.taxRate * 1.5f;
                        break;
                    case BuildingType.Industrial:
                        buildingTax = building.currentWorkers * stats.taxRate * 2f;
                        break;
                    default:
                        buildingTax = 0f;
                        break;
                }

                dailyTaxRevenue += buildingTax;
            }

            totalTaxRevenue += dailyTaxRevenue;
        }

        private void CalculateDailyExpenses()
        {
            dailyMaintenanceCosts = 0f;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                BuildingStats stats = building.GetStats();
                dailyMaintenanceCosts += stats.maintenanceCost;
            }

            totalMaintenanceCosts += dailyMaintenanceCosts;
        }

        private void ApplyDailySettlement()
        {
            float dailyBalance = dailyTaxRevenue - dailyMaintenanceCosts;
            money += dailyBalance;

            OnMoneyChanged?.Invoke(money);
            OnDailySettlement?.Invoke(dailyTaxRevenue, dailyMaintenanceCosts);
        }

        public bool CanAfford(float amount)
        {
            return money >= amount;
        }

        public bool SpendMoney(float amount)
        {
            if (CanAfford(amount))
            {
                money -= amount;
                OnMoneyChanged?.Invoke(money);
                return true;
            }
            return false;
        }

        public void AddMoney(float amount)
        {
            money += amount;
            OnMoneyChanged?.Invoke(money);
        }

        public float GetCurrentMoney()
        {
            return money;
        }

        public float GetDailyBalance()
        {
            return dailyTaxRevenue - dailyMaintenanceCosts;
        }

        public float GetTotalBalance()
        {
            return totalTaxRevenue - totalMaintenanceCosts;
        }

        public Dictionary<BuildingType, float> GetTaxBreakdown()
        {
            Dictionary<BuildingType, float> breakdown = new Dictionary<BuildingType, float>();
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                BuildingType type = building.BuildingData.buildingType;
                BuildingStats stats = building.GetStats();
                float buildingTax = 0f;

                switch (type)
                {
                    case BuildingType.Residential:
                        buildingTax = building.currentPopulation * stats.taxRate;
                        break;
                    case BuildingType.Commercial:
                        buildingTax = building.currentWorkers * stats.taxRate * 1.5f;
                        break;
                    case BuildingType.Industrial:
                        buildingTax = building.currentWorkers * stats.taxRate * 2f;
                        break;
                }

                if (buildingTax > 0)
                {
                    if (!breakdown.ContainsKey(type))
                        breakdown[type] = 0f;
                    breakdown[type] += buildingTax;
                }
            }

            return breakdown;
        }
    }
}
