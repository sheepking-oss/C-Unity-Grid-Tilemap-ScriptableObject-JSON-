using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class CoverageSystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private RoadSystem roadSystem;

        public System.Action<BuildingInstance> OnPowerConnected;
        public System.Action<BuildingInstance> OnPowerDisconnected;
        public System.Action<BuildingInstance> OnWaterConnected;
        public System.Action<BuildingInstance> OnWaterDisconnected;

        public void Initialize(GridSystem grid, RoadSystem road)
        {
            gridSystem = grid;
            roadSystem = road;
        }

        public void UpdateAllCoverage()
        {
            UpdateElectricityCoverage();
            UpdateWaterCoverage();
        }

        public void UpdateElectricityCoverage()
        {
            List<BuildingInstance> powerPlants = gridSystem.GetBuildingsByType(BuildingType.PowerPlant);
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            Dictionary<Vector2IntData, bool> poweredCells = new Dictionary<Vector2IntData, bool>();

            for (int x = 0; x < gridSystem.gridWidth; x++)
            {
                for (int y = 0; y < gridSystem.gridHeight; y++)
                {
                    Vector2IntData pos = new Vector2IntData(x, y);
                    GridCell cell = gridSystem.GetCell(pos);
                    if (cell != null)
                    {
                        cell.hasElectricity = false;
                    }
                    poweredCells[pos] = false;
                }
            }

            foreach (BuildingInstance plant in powerPlants)
            {
                if (!plant.IsFunctional())
                    continue;

                BuildingStats stats = plant.GetStats();
                float radius = stats.coverageRadius;

                Queue<Vector2IntData> queue = new Queue<Vector2IntData>();
                queue.Enqueue(plant.position);
                poweredCells[plant.position] = true;

                while (queue.Count > 0)
                {
                    Vector2IntData current = queue.Dequeue();
                    List<GridCell> neighbors = gridSystem.GetNeighbors(current);

                    foreach (GridCell neighbor in neighbors)
                    {
                        float distance = Vector2IntData.Distance(plant.position, neighbor.position);
                        if (distance <= radius && !poweredCells[neighbor.position])
                        {
                            if (neighbor.isRoad || neighbor.isOccupied)
                            {
                                poweredCells[neighbor.position] = true;
                                queue.Enqueue(neighbor.position);
                            }
                        }
                    }
                }
            }

            foreach (var kvp in poweredCells)
            {
                GridCell cell = gridSystem.GetCell(kvp.Key);
                if (cell != null)
                {
                    cell.hasElectricity = kvp.Value;
                }
            }

            UpdateBuildingElectricity(allBuildings);
        }

        private void UpdateBuildingElectricity(List<BuildingInstance> buildings)
        {
            foreach (BuildingInstance building in buildings)
            {
                if (building.BuildingData.buildingType == BuildingType.PowerPlant)
                    continue;

                bool wasPowered = building.hasElectricity;
                bool isPowered = IsBuildingPowered(building);

                if (isPowered != wasPowered)
                {
                    building.hasElectricity = isPowered;

                    if (isPowered)
                    {
                        OnPowerConnected?.Invoke(building);
                    }
                    else
                    {
                        OnPowerDisconnected?.Invoke(building);
                    }
                }
            }
        }

        public bool IsBuildingPowered(BuildingInstance building)
        {
            if (!building.BuildingData.needsElectricity)
                return true;

            BuildingData data = building.BuildingData;
            Vector2IntData rootPos = building.position;

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(rootPos.x + x, rootPos.y + y);
                    GridCell cell = gridSystem.GetCell(cellPos);
                    if (cell != null && cell.hasElectricity)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public void UpdateWaterCoverage()
        {
            List<BuildingInstance> waterPlants = gridSystem.GetBuildingsByType(BuildingType.WaterPlant);
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            Dictionary<Vector2IntData, bool> wateredCells = new Dictionary<Vector2IntData, bool>();

            for (int x = 0; x < gridSystem.gridWidth; x++)
            {
                for (int y = 0; y < gridSystem.gridHeight; y++)
                {
                    Vector2IntData pos = new Vector2IntData(x, y);
                    GridCell cell = gridSystem.GetCell(pos);
                    if (cell != null)
                    {
                        cell.hasWater = false;
                    }
                    wateredCells[pos] = false;
                }
            }

            foreach (BuildingInstance plant in waterPlants)
            {
                if (!plant.IsFunctional())
                    continue;

                BuildingStats stats = plant.GetStats();
                float radius = stats.coverageRadius;

                Queue<Vector2IntData> queue = new Queue<Vector2IntData>();
                queue.Enqueue(plant.position);
                wateredCells[plant.position] = true;

                while (queue.Count > 0)
                {
                    Vector2IntData current = queue.Dequeue();
                    List<GridCell> neighbors = gridSystem.GetNeighbors(current);

                    foreach (GridCell neighbor in neighbors)
                    {
                        float distance = Vector2IntData.Distance(plant.position, neighbor.position);
                        if (distance <= radius && !wateredCells[neighbor.position])
                        {
                            if (neighbor.isRoad || neighbor.isOccupied)
                            {
                                wateredCells[neighbor.position] = true;
                                queue.Enqueue(neighbor.position);
                            }
                        }
                    }
                }
            }

            foreach (var kvp in wateredCells)
            {
                GridCell cell = gridSystem.GetCell(kvp.Key);
                if (cell != null)
                {
                    cell.hasWater = kvp.Value;
                }
            }

            UpdateBuildingWater(allBuildings);
        }

        private void UpdateBuildingWater(List<BuildingInstance> buildings)
        {
            foreach (BuildingInstance building in buildings)
            {
                if (building.BuildingData.buildingType == BuildingType.WaterPlant)
                    continue;

                bool hadWater = building.hasWater;
                bool hasWater = IsBuildingWatered(building);

                if (hasWater != hadWater)
                {
                    building.hasWater = hasWater;

                    if (hasWater)
                    {
                        OnWaterConnected?.Invoke(building);
                    }
                    else
                    {
                        OnWaterDisconnected?.Invoke(building);
                    }
                }
            }
        }

        public bool IsBuildingWatered(BuildingInstance building)
        {
            if (!building.BuildingData.needsWater)
                return true;

            BuildingData data = building.BuildingData;
            Vector2IntData rootPos = building.position;

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(rootPos.x + x, rootPos.y + y);
                    GridCell cell = gridSystem.GetCell(cellPos);
                    if (cell != null && cell.hasWater)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public int GetPoweredBuildingCount()
        {
            int count = 0;
            List<BuildingInstance> buildings = gridSystem.GetAllBuildings();
            foreach (var building in buildings)
            {
                if (building.hasElectricity && building.BuildingData.needsElectricity)
                    count++;
            }
            return count;
        }

        public int GetWateredBuildingCount()
        {
            int count = 0;
            List<BuildingInstance> buildings = gridSystem.GetAllBuildings();
            foreach (var building in buildings)
            {
                if (building.hasWater && building.BuildingData.needsWater)
                    count++;
            }
            return count;
        }
    }

    public static class Vector2IntDataExtensions
    {
        public static float Distance(Vector2IntData a, Vector2IntData b)
        {
            int dx = a.x - b.x;
            int dy = a.y - b.y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
