using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class RoadSystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private HashSet<Vector2IntData> connectedRoads;
        private HashSet<Vector2IntData> disconnectedRoads;

        public System.Action<BuildingInstance> OnBuildingConnected;
        public System.Action<BuildingInstance> OnBuildingDisconnected;

        public void Initialize(GridSystem grid)
        {
            gridSystem = grid;
            connectedRoads = new HashSet<Vector2IntData>();
            disconnectedRoads = new HashSet<Vector2IntData>();
        }

        public void UpdateRoadConnections()
        {
            List<BuildingInstance> roads = gridSystem.GetBuildingsByType(BuildingType.Road);
            connectedRoads.Clear();
            disconnectedRoads.Clear();

            Queue<Vector2IntData> queue = new Queue<Vector2IntData>();

            if (roads.Count > 0)
            {
                Vector2IntData startRoad = roads[0].position;
                queue.Enqueue(startRoad);
                connectedRoads.Add(startRoad);

                while (queue.Count > 0)
                {
                    Vector2IntData current = queue.Dequeue();
                    List<GridCell> neighbors = gridSystem.GetNeighbors(current);

                    foreach (GridCell neighbor in neighbors)
                    {
                        if (neighbor.isRoad && !connectedRoads.Contains(neighbor.position))
                        {
                            connectedRoads.Add(neighbor.position);
                            queue.Enqueue(neighbor.position);
                        }
                    }
                }

                foreach (BuildingInstance road in roads)
                {
                    if (!connectedRoads.Contains(road.position))
                    {
                        disconnectedRoads.Add(road.position);
                    }
                }
            }

            UpdateBuildingRoadConnections();
        }

        private void UpdateBuildingRoadConnections()
        {
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                if (building.BuildingData.buildingType == BuildingType.Road)
                    continue;

                bool wasConnected = building.isConnectedToRoad;
                bool isConnected = IsBuildingConnectedToRoad(building);

                if (isConnected != wasConnected)
                {
                    building.isConnectedToRoad = isConnected;

                    if (isConnected)
                    {
                        OnBuildingConnected?.Invoke(building);
                    }
                    else
                    {
                        OnBuildingDisconnected?.Invoke(building);
                    }
                }
            }
        }

        public bool IsBuildingConnectedToRoad(BuildingInstance building)
        {
            if (building.BuildingData.needsRoadConnection == false)
                return true;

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
                        if (neighbor.isRoad && connectedRoads.Contains(neighbor.position))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public bool AreRoadsConnected(Vector2IntData roadA, Vector2IntData roadB)
        {
            GridCell cellA = gridSystem.GetCell(roadA);
            GridCell cellB = gridSystem.GetCell(roadB);

            if (cellA == null || !cellA.isRoad || cellB == null || !cellB.isRoad)
                return false;

            if (connectedRoads.Contains(roadA) && connectedRoads.Contains(roadB))
                return true;

            if (disconnectedRoads.Contains(roadA) && disconnectedRoads.Contains(roadB))
            {
                return AreInSameDisconnectedGroup(roadA, roadB);
            }

            return false;
        }

        private bool AreInSameDisconnectedGroup(Vector2IntData roadA, Vector2IntData roadB)
        {
            HashSet<Vector2IntData> visited = new HashSet<Vector2IntData>();
            Queue<Vector2IntData> queue = new Queue<Vector2IntData>();
            queue.Enqueue(roadA);
            visited.Add(roadA);

            while (queue.Count > 0)
            {
                Vector2IntData current = queue.Dequeue();
                if (current.x == roadB.x && current.y == roadB.y)
                    return true;

                List<GridCell> neighbors = gridSystem.GetNeighbors(current);
                foreach (GridCell neighbor in neighbors)
                {
                    if (neighbor.isRoad && !visited.Contains(neighbor.position))
                    {
                        visited.Add(neighbor.position);
                        queue.Enqueue(neighbor.position);
                    }
                }
            }

            return false;
        }

        public int GetConnectedRoadCount()
        {
            return connectedRoads.Count;
        }

        public int GetDisconnectedRoadCount()
        {
            return disconnectedRoads.Count;
        }

        public bool IsRoadConnected(Vector2IntData position)
        {
            return connectedRoads.Contains(position);
        }
    }
}
