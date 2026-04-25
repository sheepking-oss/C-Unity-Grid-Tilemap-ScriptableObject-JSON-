using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class EconomySystem : MonoBehaviour
    {
        private GridSystem gridSystem;
        private TimeSystem timeSystem;

        public float money = 10000f;
        public float totalTaxRevenue = 0f;
        public float totalMaintenanceCosts = 0f;
        public float dailyTaxRevenue = 0f;
        public float dailyMaintenanceCosts = 0f;

        [Header("Settlement Settings (Read Only)")]
        [SerializeField]
        private long lastSettlementDayStamp = 0;
        [SerializeField]
        private bool isSettlementInProgress = false;
        [SerializeField]
        private int settlementCount = 0;
        [SerializeField]
        private long lastAttemptDayStamp = 0;

        private object settlementLock = new object();

        public System.Action<float> OnMoneyChanged;
        public System.Action<float, float> OnDailySettlement;
        public System.Action<string> OnSettlementError;

        public void Initialize(GridSystem grid, TimeSystem time, float startingMoney = 10000f)
        {
            gridSystem = grid;
            timeSystem = time;
            money = startingMoney;

            if (timeSystem != null)
            {
                lastSettlementDayStamp = timeSystem.GetCurrentDateStamp();
                lastAttemptDayStamp = lastSettlementDayStamp;
            }
            else
            {
                lastSettlementDayStamp = 0;
                lastAttemptDayStamp = 0;
            }

            isSettlementInProgress = false;
            settlementCount = 0;
        }

        public void Initialize(GridSystem grid, float startingMoney = 10000f)
        {
            Initialize(grid, null, startingMoney);
        }

        public void SetTimeSystem(TimeSystem time)
        {
            timeSystem = time;
            if (timeSystem != null && lastSettlementDayStamp == 0)
            {
                lastSettlementDayStamp = timeSystem.GetCurrentDateStamp();
            }
        }

        public bool TryDailySettlement()
        {
            if (timeSystem == null)
            {
                OnSettlementError?.Invoke("TimeSystem 未设置");
                return false;
            }

            long currentDayStamp = timeSystem.GetCurrentDateStamp();
            lastAttemptDayStamp = currentDayStamp;

            if (currentDayStamp <= lastSettlementDayStamp)
            {
                Debug.LogWarning($"日期 {currentDayStamp} 已结算，跳过。上次结算: {lastSettlementDayStamp}");
                return false;
            }

            if (isSettlementInProgress)
            {
                OnSettlementError?.Invoke("结算正在进行中，防止重入");
                return false;
            }

            lock (settlementLock)
            {
                if (isSettlementInProgress)
                {
                    OnSettlementError?.Invoke("结算正在进行中（锁保护）");
                    return false;
                }

                if (currentDayStamp <= lastSettlementDayStamp)
                {
                    return false;
                }

                isSettlementInProgress = true;
            }

            bool success = false;
            try
            {
                success = ExecuteSettlement(currentDayStamp);
            }
            catch (System.Exception e)
            {
                OnSettlementError?.Invoke($"结算异常: {e.Message}");
                Debug.LogError($"结算异常: {e}");
            }
            finally
            {
                lock (settlementLock)
                {
                    isSettlementInProgress = false;
                }
            }

            return success;
        }

        private bool ExecuteSettlement(long dayStamp)
        {
            dailyTaxRevenue = 0f;
            dailyMaintenanceCosts = 0f;

            if (!CalculateDailyRevenue())
            {
                Debug.LogError("计算税收失败");
                return false;
            }

            if (!CalculateDailyExpenses())
            {
                Debug.LogError("计算维护费失败");
                return false;
            }

            if (!ApplySettlement())
            {
                Debug.LogError("应用结算失败");
                return false;
            }

            lastSettlementDayStamp = dayStamp;
            settlementCount++;

            Debug.Log($"[结算] 日期: {dayStamp}, 税收: {dailyTaxRevenue}, 维护费: {dailyMaintenanceCosts}, 结算次数: {settlementCount}");

            return true;
        }

        private bool CalculateDailyRevenue()
        {
            if (gridSystem == null)
            {
                Debug.LogError("GridSystem 为空，无法计算税收");
                return false;
            }

            dailyTaxRevenue = 0f;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            if (allBuildings == null)
            {
                Debug.LogWarning("建筑列表为空");
                return true;
            }

            foreach (BuildingInstance building in allBuildings)
            {
                if (building == null || building.BuildingData == null)
                    continue;

                if (!building.IsFunctional())
                    continue;

                BuildingStats stats = building.GetStats();
                if (stats == null)
                    continue;

                float buildingTax = 0f;

                switch (building.BuildingData.buildingType)
                {
                    case BuildingType.Residential:
                        buildingTax = building.currentPopulation * stats.taxRate;
                        break;
                    case BuildingType.Commercial:
                        buildingTax = building.currentWorkers * stats.taxRate * 1.5f;
                        break;
                    case BuildingType.Industrial:
                        buildingTax = building.currentWorkers * stats.taxRate * 2f;
                        break;
                    default:
                        buildingTax = 0f;
                        break;
                }

                if (float.IsNaN(buildingTax) || float.IsInfinity(buildingTax))
                {
                    Debug.LogWarning($"异常税收值: {buildingTax}，建筑: {building.BuildingData?.buildingName}");
                    buildingTax = 0f;
                }

                dailyTaxRevenue += buildingTax;
            }

            if (float.IsNaN(dailyTaxRevenue) || float.IsInfinity(dailyTaxRevenue))
            {
                Debug.LogError($"税收总计异常: {dailyTaxRevenue}");
                dailyTaxRevenue = 0f;
                return false;
            }

            totalTaxRevenue += dailyTaxRevenue;

            if (float.IsNaN(totalTaxRevenue) || float.IsInfinity(totalTaxRevenue))
            {
                Debug.LogError($"总税收异常: {totalTaxRevenue}");
                totalTaxRevenue = dailyTaxRevenue;
            }

            return true;
        }

        private bool CalculateDailyExpenses()
        {
            if (gridSystem == null)
            {
                Debug.LogError("GridSystem 为空，无法计算维护费");
                return false;
            }

            dailyMaintenanceCosts = 0f;
            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();

            if (allBuildings == null)
            {
                Debug.LogWarning("建筑列表为空");
                return true;
            }

            foreach (BuildingInstance building in allBuildings)
            {
                if (building == null || building.BuildingData == null)
                    continue;

                BuildingStats stats = building.GetStats();
                if (stats == null)
                    continue;

                float cost = stats.maintenanceCost;

                if (float.IsNaN(cost) || float.IsInfinity(cost))
                {
                    Debug.LogWarning($"异常维护费: {cost}，建筑: {building.BuildingData?.buildingName}");
                    cost = 0f;
                }

                dailyMaintenanceCosts += cost;
            }

            if (float.IsNaN(dailyMaintenanceCosts) || float.IsInfinity(dailyMaintenanceCosts))
            {
                Debug.LogError($"维护费总计异常: {dailyMaintenanceCosts}");
                dailyMaintenanceCosts = 0f;
                return false;
            }

            totalMaintenanceCosts += dailyMaintenanceCosts;

            if (float.IsNaN(totalMaintenanceCosts) || float.IsInfinity(totalMaintenanceCosts))
            {
                Debug.LogError($"总维护费异常: {totalMaintenanceCosts}");
                totalMaintenanceCosts = dailyMaintenanceCosts;
            }

            return true;
        }

        private bool ApplySettlement()
        {
            float dailyBalance = dailyTaxRevenue - dailyMaintenanceCosts;
            float originalMoney = money;
            money += dailyBalance;

            if (float.IsNaN(money) || float.IsInfinity(money))
            {
                Debug.LogError($"资金异常: {money}，原值: {originalMoney}，余额: {dailyBalance}");
                money = originalMoney;
                return false;
            }

            OnMoneyChanged?.Invoke(money);
            OnDailySettlement?.Invoke(dailyTaxRevenue, dailyMaintenanceCosts);

            return true;
        }

        public bool CanAfford(float amount)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount) || amount < 0)
                return false;

            return money >= amount;
        }

        public bool SpendMoney(float amount)
        {
            if (!CanAfford(amount))
                return false;

            if (isSettlementInProgress)
            {
                Debug.LogWarning("结算期间不允许资金操作");
                return false;
            }

            float originalMoney = money;
            money -= amount;

            if (float.IsNaN(money) || float.IsInfinity(money))
            {
                Debug.LogError($"资金操作异常，原值: {originalMoney}，支出: {amount}");
                money = originalMoney;
                return false;
            }

            OnMoneyChanged?.Invoke(money);
            return true;
        }

        public void AddMoney(float amount)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0)
            {
                Debug.LogWarning($"无效的金额: {amount}");
                return;
            }

            if (isSettlementInProgress)
            {
                Debug.LogWarning("结算期间不允许资金操作");
                return;
            }

            float originalMoney = money;
            money += amount;

            if (float.IsNaN(money) || float.IsInfinity(money))
            {
                Debug.LogError($"资金操作异常，原值: {originalMoney}，增加: {amount}");
                money = originalMoney;
                return;
            }

            OnMoneyChanged?.Invoke(money);
        }

        public float GetCurrentMoney()
        {
            return money;
        }

        public float GetDailyBalance()
        {
            return dailyTaxRevenue - dailyMaintenanceCosts;
        }

        public float GetTotalBalance()
        {
            return totalTaxRevenue - totalMaintenanceCosts;
        }

        public bool IsSettlementInProgress()
        {
            return isSettlementInProgress;
        }

        public long GetLastSettlementDayStamp()
        {
            return lastSettlementDayStamp;
        }

        public int GetSettlementCount()
        {
            return settlementCount;
        }

        public bool IsDateSettled(long dayStamp)
        {
            return dayStamp <= lastSettlementDayStamp;
        }

        public bool IsCurrentDateSettled()
        {
            if (timeSystem == null)
                return true;
            return timeSystem.GetCurrentDateStamp() <= lastSettlementDayStamp;
        }

        public void ForceResetSettlementMarker()
        {
            if (timeSystem != null)
            {
                lastSettlementDayStamp = timeSystem.GetCurrentDateStamp();
                lastAttemptDayStamp = lastSettlementDayStamp;
            }
            isSettlementInProgress = false;
            Debug.LogWarning("已强制重置结算标记");
        }

        public Dictionary<BuildingType, float> GetTaxBreakdown()
        {
            Dictionary<BuildingType, float> breakdown = new Dictionary<BuildingType, float>();

            if (gridSystem == null)
                return breakdown;

            List<BuildingInstance> allBuildings = gridSystem.GetAllBuildings();
            if (allBuildings == null)
                return breakdown;

            foreach (BuildingInstance building in allBuildings)
            {
                if (building == null || building.BuildingData == null)
                    continue;

                if (!building.IsFunctional())
                    continue;

                BuildingType type = building.BuildingData.buildingType;
                BuildingStats stats = building.GetStats();
                if (stats == null)
                    continue;

                float buildingTax = 0f;

                switch (type)
                {
                    case BuildingType.Residential:
                        buildingTax = building.currentPopulation * stats.taxRate;
                        break;
                    case BuildingType.Commercial:
                        buildingTax = building.currentWorkers * stats.taxRate * 1.5f;
                        break;
                    case BuildingType.Industrial:
                        buildingTax = building.currentWorkers * stats.taxRate * 2f;
                        break;
                }

                if (buildingTax > 0 && !float.IsNaN(buildingTax) && !float.IsInfinity(buildingTax))
                {
                    if (!breakdown.ContainsKey(type))
                        breakdown[type] = 0f;
                    breakdown[type] += buildingTax;
                }
            }

            return breakdown;
        }
    }
}
