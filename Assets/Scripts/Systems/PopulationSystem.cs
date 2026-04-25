using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class PopulationSystem : MonoBehaviour
    {
        private GridSystem gridSystem;

        public System.Action<int> OnPopulationChanged;

        public void Initialize(GridSystem grid)
        {
            gridSystem = grid;
        }

        public int GetTotalPopulation()
        {
            int total = 0;
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                total += building.currentPopulation;
            }

            return total;
        }

        public int GetTotalHousingCapacity()
        {
            int total = 0;
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                if (building.IsFunctional())
                {
                    BuildingStats stats = building.GetStats();
                    total += stats.populationCapacity;
                }
            }

            return total;
        }

        public int GetTotalJobs()
        {
            int total = 0;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                if (building.IsFunctional())
                {
                    BuildingStats stats = building.GetStats();
                    total += stats.jobsProvided;
                }
            }

            return total;
        }

        public int GetTotalEmployed()
        {
            int total = 0;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                total += building.currentWorkers;
            }

            return total;
        }

        public int GetUnemployedPopulation()
        {
            return GetTotalPopulation() - GetTotalEmployed();
        }

        public float GetEmploymentRate()
        {
            int totalPopulation = GetTotalPopulation();
            if (totalPopulation == 0) return 1f;

            return (float)GetTotalEmployed() / totalPopulation;
        }

        public float GetPopulationGrowthRate()
        {
            float baseRate = 0.01f;
            float capacityRate = 0f;

            int totalPopulation = GetTotalPopulation();
            int totalCapacity = GetTotalHousingCapacity();

            if (totalCapacity > totalPopulation)
            {
                float vacancyRatio = (float)(totalCapacity - totalPopulation) / totalCapacity;
                capacityRate = vacancyRatio * 0.02f;
            }

            float employmentBonus = GetEmploymentRate() * 0.01f;

            return baseRate + capacityRate + employmentBonus;
        }

        public void UpdatePopulation()
        {
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                BuildingStats stats = building.GetStats();
                float buildingHappiness = building.happiness;

                if (buildingHappiness > 60f)
                {
                    if (building.currentPopulation < stats.populationCapacity)
                    {
                        float growthChance = (buildingHappiness - 60f) / 100f;
                        if (Random.value < growthChance)
                        {
                            building.currentPopulation++;
                        }
                    }
                }
                else if (buildingHappiness < 40f)
                {
                    float declineChance = (40f - buildingHappiness) / 100f;
                    if (Random.value < declineChance)
                    {
                        building.currentPopulation = Mathf.Max(0, building.currentPopulation - 1);
                    }
                }
            }
        }

        public void DistributeWorkers()
        {
            List<BuildingInstance> jobBuildings = new List<BuildingInstance>();
            jobBuildings.AddRange(gridSystem.GetBuildingsByZone(ZoneType.Commercial));
            jobBuildings.AddRange(gridSystem.GetBuildingsByZone(ZoneType.Industrial));

            int totalJobs = GetTotalJobs();
            int totalPopulation = GetTotalPopulation();

            int workersToAssign = Mathf.Min(totalJobs, totalPopulation);
            int workersAssigned = 0;

            foreach (BuildingInstance building in jobBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                BuildingStats stats = building.GetStats();
                int maxWorkers = stats.jobsProvided;
                int availableWorkers = workersToAssign - workersAssigned;

                if (availableWorkers <= 0)
                {
                    building.currentWorkers = 0;
                    continue;
                }

                int workersForBuilding = Mathf.Min(maxWorkers, availableWorkers);
                building.currentWorkers = workersForBuilding;
                workersAssigned += workersForBuilding;
            }
        }

        public int GetPopulationNearBuilding(BuildingInstance building)
        {
            int population = 0;
            float searchRadius = 10f;

            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance residential in residentialBuildings)
            {
                if (!residential.IsFunctional())
                    continue;

                float distance = Vector2IntData.Distance(building.position, residential.position);
                if (distance <= searchRadius)
                {
                    population += residential.currentPopulation;
                }
            }

            return population;
        }

        public int GetPopulationInRadius(Vector2IntData center, float radius)
        {
            int population = 0;
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                float distance = Vector2IntData.Distance(center, building.position);
                if (distance <= radius)
                {
                    population += building.currentPopulation;
                }
            }

            return population;
        }

        public int GetJobsInRadius(Vector2IntData center, float radius)
        {
            int jobs = 0;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                float distance = Vector2IntData.Distance(center, building.position);
                if (distance <= radius)
                {
                    BuildingStats stats = building.GetStats();
                    jobs += stats.jobsProvided;
                }
            }

            return jobs;
        }
    }
}
