using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class PollutionSystem : MonoBehaviour
    {
        private GridSystem gridSystem;

        private Dictionary<Vector2IntData, float> pollutionLevels;
        public float pollutionDecayRate = 0.1f;

        public System.Action<float> OnTotalPollutionChanged;

        public void Initialize(GridSystem grid)
        {
            gridSystem = grid;
            pollutionLevels = new Dictionary<Vector2IntData, float>();

            for (int x = 0; x < gridSystem.gridWidth; x++)
            {
                for (int y = 0; y < gridSystem.gridHeight; y++)
                {
                    Vector2IntData pos = new Vector2IntData(x, y);
                    pollutionLevels[pos] = 0f;
                }
            }
        }

        public void AddPollution(Vector2IntData source, float amount)
        {
            SpreadPollution(source, amount, 3f);
        }

        private void SpreadPollution(Vector2IntData center, float baseAmount, float spreadRadius)
        {
            for (int x = (int)(center.x - spreadRadius); x <= center.x + spreadRadius; x++)
            {
                for (int y = (int)(center.y - spreadRadius); y <= center.y + spreadRadius; y++)
                {
                    Vector2IntData pos = new Vector2IntData(x, y);
                    if (!gridSystem.IsValidPosition(pos))
                        continue;

                    float distance = Vector2IntData.Distance(center, pos);
                    if (distance <= spreadRadius)
                    {
                        float pollutionAtDistance = baseAmount * (1f - (distance / spreadRadius));
                        AddPollutionToCell(pos, pollutionAtDistance);
                    }
                }
            }
        }

        private void AddPollutionToCell(Vector2IntData pos, float amount)
        {
            if (pollutionLevels.ContainsKey(pos))
            {
                pollutionLevels[pos] = Mathf.Clamp(pollutionLevels[pos] + amount, 0f, 100f);
            }
            else
            {
                pollutionLevels[pos] = Mathf.Clamp(amount, 0f, 100f);
            }

            GridCell cell = gridSystem.GetCell(pos);
            if (cell != null)
            {
                cell.pollutionLevel = pollutionLevels[pos];

                if (cell.BuildingInstance != null)
                {
                    cell.BuildingInstance.localPollution = pollutionLevels[pos];
                }
            }
        }

        public void ReducePollutionInRadius(Vector2IntData center, float radius, float reductionAmount)
        {
            for (int x = (int)(center.x - radius); x <= center.x + radius; x++)
            {
                for (int y = (int)(center.y - radius); y <= center.y + radius; y++)
                {
                    Vector2IntData pos = new Vector2IntData(x, y);
                    if (!gridSystem.IsValidPosition(pos))
                        continue;

                    float distance = Vector2IntData.Distance(center, pos);
                    if (distance <= radius)
                    {
                        float reduction = reductionAmount * (1f - (distance / radius));
                        ReducePollutionAtCell(pos, reduction);
                    }
                }
            }
        }

        private void ReducePollutionAtCell(Vector2IntData pos, float amount)
        {
            if (pollutionLevels.ContainsKey(pos))
            {
                pollutionLevels[pos] = Mathf.Max(0f, pollutionLevels[pos] - amount);

                GridCell cell = gridSystem.GetCell(pos);
                if (cell != null)
                {
                    cell.pollutionLevel = pollutionLevels[pos];

                    if (cell.BuildingInstance != null)
                    {
                        cell.BuildingInstance.localPollution = pollutionLevels[pos];
                    }
                }
            }
        }

        public void UpdatePollution()
        {
            List<Vector2IntData> keys = new List<Vector2IntData>(pollutionLevels.Keys);

            foreach (Vector2IntData pos in keys)
            {
                pollutionLevels[pos] = Mathf.Max(0f, pollutionLevels[pos] * (1f - pollutionDecayRate));

                GridCell cell = gridSystem.GetCell(pos);
                if (cell != null)
                {
                    cell.pollutionLevel = pollutionLevels[pos];
                }
            }

            float totalPollution = GetTotalPollution();
            OnTotalPollutionChanged?.Invoke(totalPollution);
        }

        public float GetPollutionAt(Vector2IntData pos)
        {
            if (pollutionLevels.TryGetValue(pos, out float pollution))
            {
                return pollution;
            }
            return 0f;
        }

        public float GetTotalPollution()
        {
            float total = 0f;
            foreach (var kvp in pollutionLevels)
            {
                total += kvp.Value;
            }
            return total;
        }

        public float GetAveragePollution()
        {
            float total = GetTotalPollution();
            int cellCount = gridSystem.gridWidth * gridSystem.gridHeight;
            return total / cellCount;
        }

        public float GetPollutionNearBuilding(BuildingInstance building)
        {
            float totalPollution = 0f;
            int cellCount = 0;

            BuildingData data = building.BuildingData;
            Vector2IntData rootPos = building.position;

            for (int x = 0; x < data.width; x++)
            {
                for (int y = 0; y < data.height; y++)
                {
                    Vector2IntData cellPos = new Vector2IntData(rootPos.x + x, rootPos.y + y);
                    totalPollution += GetPollutionAt(cellPos);
                    cellCount++;
                }
            }

            return cellCount > 0 ? totalPollution / cellCount : 0f;
        }
    }
}
