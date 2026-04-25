using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;
using CityBuilder.ScriptableObjects;

namespace CityBuilder.Systems
{
    public class GridSystem : MonoBehaviour
    {
        [Header("Grid Settings")]
        public int gridWidth = 50;
        public int gridHeight = 50;
        public float cellSize = 1f;

        private GridCell[,] grid;
        private Dictionary<Vector2IntData, BuildingInstance> buildings;

        public System.Action<BuildingInstance, Vector2IntData> OnBuildingPlaced;
        public System.Action<BuildingInstance> OnBuildingRemoved;

        public void Initialize(int width = 50, int height = 50)
        {
            gridWidth = width;
            gridHeight = height;
            grid = new GridCell[gridWidth, gridHeight];
            buildings = new Dictionary<Vector2IntData, BuildingInstance>();

            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    grid[x, y] = new GridCell(x, y);
                }
            }
        }

        public bool IsValidPosition(int x, int y)
        {
            return x >= 0 && x < gridWidth && y >= 0 && y < gridHeight;
        }

        public bool IsValidPosition(Vector2IntData position)
        {
            return IsValidPosition(position.x, position.y);
        }

        public GridCell GetCell(int x, int y)
        {
            if (IsValidPosition(x, y))
            {
                return grid[x, y];
            }
            return null;
        }

        public GridCell GetCell(Vector2IntData position)
        {
            return GetCell(position.x, position.y);
        }

        public bool CanPlaceBuilding(BuildingData data, Vector2IntData position)
        {
            if (data == null) return false;
            if (!IsValidPosition(position)) return false;

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(position.x + x, position.y + y);
                    if (!IsValidPosition(cellPos)) return false;

                    GridCell cell = GetCell(cellPos);
                    if (cell.isOccupied) return false;
                }
            }

            return true;
        }

        public BuildingInstance PlaceBuilding(BuildingData data, Vector2IntData position)
        {
            if (!CanPlaceBuilding(data, position))
            {
                return null;
            }

            BuildingInstance building = new BuildingInstance(data, position);

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(position.x + x, position.y + y);
                    GridCell cell = GetCell(cellPos);
                    cell.SetBuilding(building);
                }
            }

            buildings[position] = building;
            OnBuildingPlaced?.Invoke(building, position);

            return building;
        }

        public bool RemoveBuilding(Vector2IntData position)
        {
            BuildingInstance building = GetBuildingAt(position);
            if (building == null) return false;

            BuildingData data = building.BuildingData;
            if (data == null) return false;

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(position.x + x, position.y + y);
                    GridCell cell = GetCell(cellPos);
                    cell.Clear();
                }
            }

            buildings.Remove(position);
            OnBuildingRemoved?.Invoke(building);

            if (building.VisualObject != null)
            {
                Destroy(building.VisualObject);
            }

            return true;
        }

        public BuildingInstance GetBuildingAt(Vector2IntData position)
        {
            GridCell cell = GetCell(position);
            if (cell != null && cell.isOccupied)
            {
                return cell.BuildingInstance;
            }
            return null;
        }

        public BuildingInstance GetBuildingAtRoot(Vector2IntData position)
        {
            if (buildings.TryGetValue(position, out BuildingInstance building))
            {
                return building;
            }
            return null;
        }

        public List<BuildingInstance> GetAllBuildings()
        {
            return new List<BuildingInstance>(buildings.Values);
        }

        public List<BuildingInstance> GetBuildingsByType(BuildingType type)
        {
            List<BuildingInstance> result = new List<BuildingInstance>();
            foreach (var building in buildings.Values)
            {
                if (building.BuildingData != null && building.BuildingData.buildingType == type)
                {
                    result.Add(building);
                }
            }
            return result;
        }

        public List<BuildingInstance> GetBuildingsByZone(ZoneType zone)
        {
            List<BuildingInstance> result = new List<BuildingInstance>();
            foreach (var building in buildings.Values)
            {
                if (building.BuildingData != null && building.BuildingData.zoneType == zone)
                {
                    result.Add(building);
                }
            }
            return result;
        }

        public Vector3 GridToWorld(Vector2IntData gridPos)
        {
            return new Vector3(gridPos.x * cellSize, 0, gridPos.y * cellSize);
        }

        public Vector2IntData WorldToGrid(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / cellSize);
            int y = Mathf.FloorToInt(worldPos.z / cellSize);
            return new Vector2IntData(x, y);
        }

        public List<GridCell> GetNeighbors(Vector2IntData position)
        {
            List<GridCell> neighbors = new List<GridCell>();
            
            Vector2IntData[] directions = new Vector2IntData[]
            {
                new Vector2IntData(0, 1),
                new Vector2IntData(0, -1),
                new Vector2IntData(1, 0),
                new Vector2IntData(-1, 0)
            };

            foreach (var dir in directions)
            {
                Vector2IntData neighborPos = position + dir;
                GridCell cell = GetCell(neighborPos);
                if (cell != null)
                {
                    neighbors.Add(cell);
                }
            }

            return neighbors;
        }

        public int GetBuildingCount()
        {
            return buildings.Count;
        }
    }
}
