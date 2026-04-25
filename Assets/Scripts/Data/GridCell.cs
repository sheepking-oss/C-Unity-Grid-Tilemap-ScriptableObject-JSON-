using System;
using CityBuilder.Enums;

namespace CityBuilder.Data
{
    [Serializable]
    public class GridCell
    {
        public Vector2IntData position;
        public bool isOccupied;
        public string buildingInstanceID;
        public bool hasElectricity;
        public bool hasWater;
        public bool isRoad;
        public float pollutionLevel;
        public ZoneType zoneType;

        [NonSerialized]
        public BuildingInstance BuildingInstance;

        public GridCell()
        {
            position = new Vector2IntData(0, 0);
            isOccupied = false;
            hasElectricity = false;
            hasWater = false;
            isRoad = false;
            pollutionLevel = 0f;
            zoneType = ZoneType.None;
        }

        public GridCell(int x, int y)
        {
            position = new Vector2IntData(x, y);
            isOccupied = false;
            hasElectricity = false;
            hasWater = false;
            isRoad = false;
            pollutionLevel = 0f;
            zoneType = ZoneType.None;
        }

        public void Clear()
        {
            isOccupied = false;
            buildingInstanceID = null;
            BuildingInstance = null;
            isRoad = false;
            zoneType = ZoneType.None;
        }

        public void SetBuilding(BuildingInstance building)
        {
            BuildingInstance = building;
            isOccupied = true;
            
            if (building.BuildingData != null)
            {
                zoneType = building.BuildingData.zoneType;
                isRoad = building.BuildingData.buildingType == BuildingType.Road;
            }
        }
    }
}
