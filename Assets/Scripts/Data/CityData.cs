using System;
using System.Collections.Generic;
using CityBuilder.Enums;

namespace CityBuilder.Data
{
    [Serializable]
    public class CityData
    {
        public string cityName = "New City";
        public int day = 1;
        public int month = 1;
        public int year = 2024;
        public float timeSpeed = 1f;
        public bool isPaused = false;

        public int gridWidth = 50;
        public int gridHeight = 50;

        public float money = 10000f;
        public float taxRevenue = 0f;
        public float maintenanceCosts = 0f;

        public int totalPopulation = 0;
        public int totalHousing = 0;
        public int totalJobs = 0;
        public int employedPopulation = 0;

        public float averageHappiness = 50f;
        public float totalPollution = 0f;

        public List<BuildingInstanceData> buildings = new List<BuildingInstanceData>();
        public List<EventData> recentEvents = new List<EventData>();
        public List<DailyStats> dailyStatistics = new List<DailyStats>();

        public CityData()
        {
            dailyStatistics = new List<DailyStats>();
        }
    }

    [Serializable]
    public class BuildingInstanceData
    {
        public string buildingDataName;
        public Vector2IntData position;
        public BuildingLevel currentLevel;
        public int currentPopulation;
        public int currentWorkers;
        public bool isConnectedToRoad;
        public bool hasElectricity;
        public bool hasWater;
        public float localPollution;
        public float happiness;
        public int ageInDays;
    }

    [Serializable]
    public class EventData
    {
        public string title;
        public string description;
        public EventType eventType;
        public int day;
        public int month;
        public int year;
    }

    [Serializable]
    public class DailyStats
    {
        public int day;
        public int month;
        public int year;

        public int population;
        public float happiness;
        public float money;
        public float taxRevenue;
        public float maintenance;
        public float pollution;
        public int buildingsCount;
    }
}
