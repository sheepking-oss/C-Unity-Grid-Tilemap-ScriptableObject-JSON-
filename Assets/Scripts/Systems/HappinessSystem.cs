using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class HappinessSystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private PopulationSystem populationSystem;
        private PollutionSystem pollutionSystem;

        public System.Action<float> OnAverageHappinessChanged;

        public void Initialize(GridSystem grid, PopulationSystem population, PollutionSystem pollution)
        {
            gridSystem = grid;
            populationSystem = population;
            pollutionSystem = pollution;
        }

        public float CalculateBuildingHappiness(BuildingInstance building)
        {
            if (!building.IsFunctional())
                return 0f;

            float baseHappiness = 50f;

            if (building.isConnectedToRoad)
                baseHappiness += 10f;
            else
                baseHappiness -= 20f;

            if (building.hasElectricity)
                baseHappiness += 10f;
            else
                baseHappiness -= 15f;

            if (building.hasWater)
                baseHappiness += 10f;
            else
                baseHappiness -= 15f;

            float pollution = pollutionSystem.GetPollutionNearBuilding(building);
            baseHappiness -= pollution * 0.5f;

            float employmentRate = populationSystem.GetEmploymentRate();
            if (employmentRate < 0.5f)
            {
                baseHappiness -= (0.5f - employmentRate) * 20f;
            }

            int nearbyJobs = populationSystem.GetJobsInRadius(building.position, 15f);
            int nearbyPopulation = populationSystem.GetPopulationInRadius(building.position, 15f);
            
            if (nearbyPopulation > 0 && nearbyJobs < nearbyPopulation * 0.3f)
            {
                baseHappiness -= 10f;
            }

            BuildingStats stats = building.GetStats();
            baseHappiness += stats.happinessBonus;

            return Mathf.Clamp(baseHappiness, 0f, 100f);
        }

        public void UpdateHappiness()
        {
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                float calculatedHappiness = CalculateBuildingHappiness(building);
                building.happiness = Mathf.Lerp(building.happiness, calculatedHappiness, 0.1f);
            }

            float averageHappiness = GetAverageHappiness();
            OnAverageHappinessChanged?.Invoke(averageHappiness);
        }

        public float GetAverageHappiness()
        {
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);
            
            if (residentialBuildings.Count == 0)
                return 50f;

            float totalHappiness = 0f;
            int totalPopulation = 0;

            foreach (BuildingInstance building in residentialBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                int population = building.currentPopulation;
                if (population > 0)
                {
                    totalHappiness += building.happiness * population;
                    totalPopulation += population;
                }
            }

            if (totalPopulation == 0)
                return 50f;

            return totalHappiness / totalPopulation;
        }

        public void AddHappinessInRadius(Vector2IntData center, float radius, float amount)
        {
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                float distance = Vector2IntData.Distance(center, building.position);
                if (distance <= radius)
                {
                    float bonus = amount * (1f - (distance / radius));
                    building.happiness = Mathf.Min(100f, building.happiness + bonus);
                }
            }
        }

        public void ReduceHappinessInRadius(Vector2IntData center, float radius, float amount)
        {
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                float distance = Vector2IntData.Distance(center, building.position);
                if (distance <= radius)
                {
                    float penalty = amount * (1f - (distance / radius));
                    building.happiness = Mathf.Max(0f, building.happiness - penalty);
                }
            }
        }

        public Dictionary<string, float> GetHappinessFactors(BuildingInstance building)
        {
            Dictionary<string, float> factors = new Dictionary<string, float>();

            factors["base"] = 50f;

            if (building.isConnectedToRoad)
                factors["road"] = 10f;
            else
                factors["road"] = -20f;

            if (building.hasElectricity)
                factors["electricity"] = 10f;
            else
                factors["electricity"] = -15f;

            if (building.hasWater)
                factors["water"] = 10f;
            else
                factors["water"] = -15f;

            float pollution = pollutionSystem.GetPollutionNearBuilding(building);
            factors["pollution"] = -pollution * 0.5f;

            float employmentRate = populationSystem.GetEmploymentRate();
            if (employmentRate < 0.5f)
            {
                factors["employment"] = -(0.5f - employmentRate) * 20f;
            }
            else
            {
                factors["employment"] = 0f;
            }

            BuildingStats stats = building.GetStats();
            factors["building_bonus"] = stats.happinessBonus;

            return factors;
        }
    }
}
