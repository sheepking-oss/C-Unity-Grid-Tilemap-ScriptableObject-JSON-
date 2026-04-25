using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class BuildingSystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private PopulationSystem populationSystem;
        private PollutionSystem pollutionSystem;
        private HappinessSystem happinessSystem;

        public System.Action<BuildingInstance> OnBuildingFunctionalityChanged;

        public void Initialize(GridSystem grid, PopulationSystem population, PollutionSystem pollution, HappinessSystem happiness)
        {
            gridSystem = grid;
            populationSystem = population;
            pollutionSystem = pollution;
            happinessSystem = happiness;
        }

        public void UpdateBuildings()
        {
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                building.ageInDays++;
                UpdateBuildingFunctionality(building);
            }

            UpdateResidentialBuildings();
            UpdateCommercialBuildings();
            UpdateIndustrialBuildings();
            UpdateServiceBuildings();
        }

        private void UpdateBuildingFunctionality(BuildingInstance building)
        {
            bool wasFunctional = building.IsFunctional();
            
            if (building.BuildingData.needsRoadConnection)
            {
                building.isConnectedToRoad = IsBuildingNearRoad(building);
            }
        }

        private bool IsBuildingNearRoad(BuildingInstance building)
        {
            BuildingData data = building.BuildingData;
            Vector2IntData rootPos = building.position;

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(rootPos.x + x, rootPos.y + y);
                    List<GridCell> neighbors = gridSystem.GetNeighbors(cellPos);

                    foreach (GridCell neighbor in neighbors)
                    {
                        if (neighbor.isRoad)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private void UpdateResidentialBuildings()
        {
            List<BuildingInstance> residentialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Residential);

            foreach (BuildingInstance building in residentialBuildings)
            {
                if (!building.IsFunctional())
                {
                    building.currentPopulation = Mathf.Max(0, building.currentPopulation - 1);
                    building.happiness = Mathf.Max(0, building.happiness - 5);
                    continue;
                }

                BuildingStats stats = building.GetStats();
                float buildingHappiness = happinessSystem.CalculateBuildingHappiness(building);
                building.happiness = buildingHappiness;

                if (buildingHappiness > 70f)
                {
                    if (building.currentPopulation < stats.populationCapacity)
                    {
                        building.currentPopulation++;
                    }
                }
                else if (buildingHappiness < 40f)
                {
                    building.currentPopulation = Mathf.Max(0, building.currentPopulation - 1);
                }
            }
        }

        private void UpdateCommercialBuildings()
        {
            List<BuildingInstance> commercialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Commercial);

            foreach (BuildingInstance building in commercialBuildings)
            {
                if (!building.IsFunctional())
                {
                    building.currentWorkers = Mathf.Max(0, building.currentWorkers - 1);
                    continue;
                }

                BuildingStats stats = building.GetStats();
                int nearbyPopulation = populationSystem.GetPopulationNearBuilding(building);

                int neededWorkers = Mathf.Min(stats.jobsProvided, nearbyPopulation / 10);
                building.currentWorkers = neededWorkers;
            }
        }

        private void UpdateIndustrialBuildings()
        {
            List<BuildingInstance> industrialBuildings = gridSystem.GetBuildingsByZone(ZoneType.Industrial);

            foreach (BuildingInstance building in industrialBuildings)
            {
                if (!building.IsFunctional())
                {
                    building.currentWorkers = Mathf.Max(0, building.currentWorkers - 1);
                    continue;
                }

                BuildingStats stats = building.GetStats();
                int population = populationSystem.GetTotalPopulation();

                int neededWorkers = Mathf.Min(stats.jobsProvided, population / 5);
                building.currentWorkers = neededWorkers;

                if (building.currentWorkers > 0)
                {
                    pollutionSystem.AddPollution(building.position, stats.pollutionOutput * (building.currentWorkers / (float)stats.jobsProvided));
                }
            }
        }

        private void UpdateServiceBuildings()
        {
            List<BuildingInstance> serviceBuildings = gridSystem.GetBuildingsByZone(ZoneType.Service);

            foreach (BuildingInstance building in serviceBuildings)
            {
                if (!building.IsFunctional())
                    continue;

                BuildingType type = building.BuildingData.buildingType;
                BuildingStats stats = building.GetStats();

                switch (type)
                {
                    case BuildingType.PowerPlant:
                        break;
                    case BuildingType.WaterPlant:
                        break;
                    case BuildingType.PoliceStation:
                        happinessSystem.AddHappinessInRadius(building.position, stats.coverageRadius, 5f);
                        break;
                    case BuildingType.Hospital:
                        happinessSystem.AddHappinessInRadius(building.position, stats.coverageRadius, 8f);
                        break;
                    case BuildingType.School:
                        happinessSystem.AddHappinessInRadius(building.position, stats.coverageRadius, 6f);
                        break;
                    case BuildingType.Park:
                        happinessSystem.AddHappinessInRadius(building.position, stats.coverageRadius, 10f);
                        pollutionSystem.ReducePollutionInRadius(building.position, stats.coverageRadius, 20f);
                        break;
                }
            }
        }

        public int GetTotalPopulation()
        {
            int total = 0;
            List<BuildingInstance> residential = gridSystem.GetBuildingsByZone(ZoneType.Residential);
            foreach (var building in residential)
            {
                total += building.currentPopulation;
            }
            return total;
        }

        public int GetTotalJobs()
        {
            int total = 0;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();
            foreach (var building in allBuildings)
            {
                if (building.IsFunctional())
                {
                    BuildingStats stats = building.GetStats();
                    total += stats.jobsProvided;
                }
            }
            return total;
        }

        public int GetTotalWorkers()
        {
            int total = 0;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();
            foreach (var building in allBuildings)
            {
                total += building.currentWorkers;
            }
            return total;
        }
    }
}
