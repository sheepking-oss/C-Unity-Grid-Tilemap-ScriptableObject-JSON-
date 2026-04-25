using System;

namespace CityBuilder.Data
{
    [Serializable]
    public class BuildingStats
    {
        public int populationCapacity;
        public int jobsProvided;
        public float taxRate;
        public float maintenanceCost;
        public int electricityDemand;
        public int electricitySupply;
        public int waterDemand;
        public int waterSupply;
        public int pollutionOutput;
        public float happinessBonus;
        public float coverageRadius;
        public int upgradeCost;
    }
}
