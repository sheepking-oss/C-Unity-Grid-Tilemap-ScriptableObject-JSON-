using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class RoadSystem : MonoBehaviour
    {
        private GridSystem gridSystem;

        private List<HashSet<Vector2IntData>> roadGroups;
        private HashSet<Vector2IntData> allRoadPositions;

        private Dictionary<Vector2IntData, int> roadToGroupMap;

        private bool isDirty = false;

        public System.Action<BuildingInstance> OnBuildingConnected;
        public System.Action<BuildingInstance> OnBuildingDisconnected;
        public System.Action OnRoadNetworkChanged;

        public void Initialize(GridSystem grid)
        {
            gridSystem = grid;
            roadGroups = new List<HashSet<Vector2IntData>>();
            allRoadPositions = new HashSet<Vector2IntData>();
            roadToGroupMap = new Dictionary<Vector2IntData, int>();
            isDirty = false;

            MarkDirty();
        }

        public void MarkDirty()
        {
            isDirty = true;
        }

        public void UpdateRoadConnectionsIfDirty()
        {
            if (isDirty)
            {
                UpdateRoadConnections();
            }
        }

        public void UpdateRoadConnections()
        {
            List<BuildingInstance> roads = gridSystem.GetBuildingsByType(BuildingType.Road);

            allRoadPositions.Clear();
            roadToGroupMap.Clear();
            roadGroups.Clear();

            foreach (var road in roads)
            {
                allRoadPositions.Add(road.position);
            }

            HashSet<Vector2IntData> visited = new HashSet<Vector2IntData>();

            foreach (var roadPos in allRoadPositions)
            {
                if (!visited.Contains(roadPos))
                {
                    HashSet<Vector2IntData> group = FindConnectedRoads(roadPos, visited);
                    int groupIndex = roadGroups.Count;
                    roadGroups.Add(group);

                    foreach (var pos in group)
                    {
                        roadToGroupMap[pos] = groupIndex;
                    }
                }
            }

            UpdateBuildingRoadConnections();

            isDirty = false;

            OnRoadNetworkChanged?.Invoke();

            Debug.Log($"[RoadSystem] 路网已更新: {roadGroups.Count} 个连通组, 共 {allRoadPositions.Count} 条道路");
        }

        private HashSet<Vector2IntData> FindConnectedRoads(Vector2IntData startPos, HashSet<Vector2IntData> visited)
        {
            HashSet<Vector2IntData> group = new HashSet<Vector2IntData>();
            Queue<Vector2IntData> queue = new Queue<Vector2IntData>();

            queue.Enqueue(startPos);
            visited.Add(startPos);
            group.Add(startPos);

            while (queue.Count > 0)
            {
                Vector2IntData current = queue.Dequeue();
                List<GridCell> neighbors = gridSystem.GetNeighbors(current);

                foreach (GridCell neighbor in neighbors)
                {
                    if (neighbor.isRoad && !visited.Contains(neighbor.position))
                    {
                        visited.Add(neighbor.position);
                        group.Add(neighbor.position);
                        queue.Enqueue(neighbor.position);
                    }
                }
            }

            return group;
        }

        private void UpdateBuildingRoadConnections()
        {
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();
            int connectedCount = 0;
            int disconnectedCount = 0;

            foreach (BuildingInstance building in allBuildings)
            {
                if (building.BuildingData.buildingType == BuildingType.Road)
                    continue;

                bool wasConnected = building.isConnectedToRoad;
                bool isConnected = IsBuildingAdjacentToRoad(building);

                if (isConnected != wasConnected)
                {
                    building.isConnectedToRoad = isConnected;

                    if (isConnected)
                    {
                        connectedCount++;
                        OnBuildingConnected?.Invoke(building);
                        Debug.Log($"[RoadSystem] 建筑 {building.BuildingData?.buildingName} 已连接到道路");
                    }
                    else
                    {
                        disconnectedCount++;
                        OnBuildingDisconnected?.Invoke(building);
                        Debug.Log($"[RoadSystem] 建筑 {building.BuildingData?.buildingName} 已断开道路连接");
                    }
                }
            }

            if (connectedCount > 0 || disconnectedCount > 0)
            {
                Debug.Log($"[RoadSystem] 连接状态更新: {connectedCount} 个连接, {disconnectedCount} 个断开");
            }
        }

        public bool IsBuildingAdjacentToRoad(BuildingInstance building)
        {
            if (building == null || building.BuildingData == null)
                return false;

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
                        if (neighbor.isRoad)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public bool IsBuildingConnectedToAnyRoad(BuildingInstance building)
        {
            return IsBuildingAdjacentToRoad(building);
        }

        public bool AreRoadsInSameGroup(Vector2IntData roadA, Vector2IntData roadB)
        {
            if (!roadToGroupMap.TryGetValue(roadA, out int groupA))
                return false;

            if (!roadToGroupMap.TryGetValue(roadB, out int groupB))
                return false;

            return groupA == groupB;
        }

        public int GetRoadGroupCount()
        {
            return roadGroups.Count;
        }

        public int GetTotalRoadCount()
        {
            return allRoadPositions.Count;
        }

        public List<Vector2IntData> GetRoadsInGroup(int groupIndex)
        {
            if (groupIndex >= 0 && groupIndex < roadGroups.Count)
            {
                return new List<Vector2IntData>(roadGroups[groupIndex]);
            }
            return new List<Vector2IntData>();
        }

        public int GetRoadGroupIndex(Vector2IntData roadPos)
        {
            if (roadToGroupMap.TryGetValue(roadPos, out int groupIndex))
            {
                return groupIndex;
            }
            return -1;
        }

        public bool IsRoadAtPosition(Vector2IntData position)
        {
            return allRoadPositions.Contains(position);
        }

        public void ForceRefreshAllBuildingConnections()
        {
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            foreach (BuildingInstance building in allBuildings)
            {
                if (building.BuildingData.buildingType == BuildingType.Road)
                    continue;

                bool isConnected = IsBuildingAdjacentToRoad(building);
                building.isConnectedToRoad = isConnected;
            }

            Debug.Log("[RoadSystem] 已强制刷新所有建筑连接状态");
        }

        public void RefreshBuildingConnectionsInArea(Vector2IntData center, float radius)
        {
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();
            int refreshed = 0;

            foreach (BuildingInstance building in allBuildings)
            {
                if (building.BuildingData.buildingType == BuildingType.Road)
                    continue;

                float distance = Vector2IntData.Distance(center, building.position);
                if (distance <= radius)
                {
                    bool wasConnected = building.isConnectedToRoad;
                    bool isConnected = IsBuildingAdjacentToRoad(building);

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
                    refreshed++;
                }
            }

            if (refreshed > 0)
            {
                Debug.Log($"[RoadSystem] 已刷新区域内 {refreshed} 个建筑的连接状态");
            }
        }

        public List<BuildingInstance> GetBuildingsAdjacentToRoad(Vector2IntData roadPos)
        {
            List<BuildingInstance> result = new List<BuildingInstance>();
            List<GridCell> neighbors = gridSystem.GetNeighbors(roadPos);

            foreach (GridCell neighbor in neighbors)
            {
                if (neighbor.isOccupied && neighbor.BuildingInstance != null)
                {
                    if (neighbor.BuildingInstance.BuildingData.buildingType != BuildingType.Road)
                    {
                        result.Add(neighbor.BuildingInstance);
                    }
                }
            }

            return result;
        }
    }
}
