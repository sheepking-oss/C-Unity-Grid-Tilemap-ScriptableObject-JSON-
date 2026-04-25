using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;

namespace CityBuilder.Systems
{
    public class TimeSystem : MonoBehaviour
    {
        [Header("Time Settings")]
        public bool isPaused = false;
        public float timeSpeed = 1f;
        public float dayDuration = 2f;

        [Header("Current Date")]
        public int day = 1;
        public int month = 1;
        public int year = 2024;

        [Header("Processing Markers (Read Only)")]
        [SerializeField]
        private int lastProcessedDay = 0;
        [SerializeField]
        private int lastProcessedMonth = 0;
        [SerializeField]
        private int lastProcessedYear = 0;

        private float dayTimer = 0f;
        private bool isProcessingDate = false;

        public System.Action OnDayChanged;
        public System.Action OnMonthChanged;
        public System.Action OnYearChanged;
        public System.Action<bool> OnPauseStateChanged;
        public System.Action<float> OnTimeSpeedChanged;

        public void Initialize(int startDay = 1, int startMonth = 1, int startYear = 2024)
        {
            day = startDay;
            month = startMonth;
            year = startYear;
            dayTimer = 0f;
            isPaused = false;
            timeSpeed = 1f;

            lastProcessedDay = day;
            lastProcessedMonth = month;
            lastProcessedYear = year;
            isProcessingDate = false;
        }

        private void Update()
        {
            if (isPaused)
                return;

            dayTimer += Time.deltaTime * timeSpeed;

            if (dayTimer >= dayDuration)
            {
                int daysToAdvance = Mathf.FloorToInt(dayTimer / dayDuration);
                dayTimer = dayTimer % dayDuration;

                for (int i = 0; i < daysToAdvance; i++)
                {
                    AdvanceDay();
                }
            }
        }

        private void AdvanceDay()
        {
            if (isProcessingDate)
            {
                Debug.LogWarning("日期处理中，防止重入");
                return;
            }

            isProcessingDate = true;

            int originalDay = day;
            int originalMonth = month;
            int originalYear = year;

            day++;
            int daysInMonth = GetDaysInMonth(month, year);

            bool dayChanged = true;
            bool monthChanged = false;
            bool yearChanged = false;

            if (day > daysInMonth)
            {
                day = 1;
                month++;
                monthChanged = true;

                if (month > 12)
                {
                    month = 1;
                    year++;
                    yearChanged = true;
                }
            }

            if (CanProcessCurrentDate())
            {
                MarkDateAsProcessed();

                if (dayChanged)
                    OnDayChanged?.Invoke();

                if (monthChanged)
                    OnMonthChanged?.Invoke();

                if (yearChanged)
                    OnYearChanged?.Invoke();
            }
            else
            {
                day = originalDay;
                month = originalMonth;
                year = originalYear;
                Debug.LogWarning("日期已处理，回退日期");
            }

            isProcessingDate = false;
        }

        private bool CanProcessCurrentDate()
        {
            if (isProcessingDate)
                return false;

            long currentStamp = GetDateStamp(day, month, year);
            long lastStamp = GetDateStamp(lastProcessedDay, lastProcessedMonth, lastProcessedYear);

            return currentStamp > lastStamp;
        }

        private void MarkDateAsProcessed()
        {
            lastProcessedDay = day;
            lastProcessedMonth = month;
            lastProcessedYear = year;
        }

        public long GetDateStamp(int d, int m, int y)
        {
            return y * 10000 + m * 100 + d;
        }

        public long GetCurrentDateStamp()
        {
            return GetDateStamp(day, month, year);
        }

        public long GetLastProcessedDateStamp()
        {
            return GetDateStamp(lastProcessedDay, lastProcessedMonth, lastProcessedYear);
        }

        public bool IsDateProcessed(int d, int m, int y)
        {
            long stamp = GetDateStamp(d, m, y);
            long lastStamp = GetLastProcessedDateStamp();
            return stamp <= lastStamp;
        }

        public bool IsCurrentDateProcessed()
        {
            return GetCurrentDateStamp() <= GetLastProcessedDateStamp();
        }

        private int GetDaysInMonth(int month, int year)
        {
            switch (month)
            {
                case 4:
                case 6:
                case 9:
                case 11:
                    return 30;
                case 2:
                    if (IsLeapYear(year))
                        return 29;
                    return 28;
                default:
                    return 31;
            }
        }

        private bool IsLeapYear(int year)
        {
            if (year % 400 == 0)
                return true;
            if (year % 100 == 0)
                return false;
            if (year % 4 == 0)
                return true;
            return false;
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            OnPauseStateChanged?.Invoke(isPaused);
        }

        public void SetPause(bool paused)
        {
            if (isPaused != paused)
            {
                isPaused = paused;
                OnPauseStateChanged?.Invoke(isPaused);
            }
        }

        public void SetTimeSpeed(float speed)
        {
            timeSpeed = Mathf.Max(0f, speed);
            OnTimeSpeedChanged?.Invoke(timeSpeed);
        }

        public void SpeedUp()
        {
            if (timeSpeed < 8f)
            {
                timeSpeed *= 2f;
                OnTimeSpeedChanged?.Invoke(timeSpeed);
            }
        }

        public void SlowDown()
        {
            if (timeSpeed > 0.25f)
            {
                timeSpeed /= 2f;
                OnTimeSpeedChanged?.Invoke(timeSpeed);
            }
        }

        public string GetDateString()
        {
            return $"{year}年{month:D2}月{day:D2}日";
        }

        public string GetShortDateString()
        {
            return $"{month}/{day}/{year}";
        }

        public float GetDayProgress()
        {
            return dayTimer / dayDuration;
        }

        public int GetTotalDays()
        {
            int days = 0;
            
            for (int y = 2024; y < year; y++)
            {
                days += IsLeapYear(y) ? 366 : 365;
            }

            for (int m = 1; m < month; m++)
            {
                days += GetDaysInMonth(m, year);
            }

            days += day - 1;

            return days;
        }

        public void SetDate(int newDay, int newMonth, int newYear)
        {
            if (isProcessingDate)
            {
                Debug.LogWarning("日期处理中，无法手动设置日期");
                return;
            }

            int daysInTargetMonth = GetDaysInMonth(newMonth, newYear);
            if (newDay < 1 || newDay > daysInTargetMonth)
            {
                Debug.LogWarning($"无效的日期: {newMonth}/{newDay}/{newYear}");
                return;
            }

            long targetStamp = GetDateStamp(newDay, newMonth, newYear);
            long lastStamp = GetLastProcessedDateStamp();

            if (targetStamp < lastStamp)
            {
                Debug.LogWarning("不能回退到已处理的日期");
                return;
            }

            day = newDay;
            month = newMonth;
            year = newYear;
            dayTimer = 0f;
        }

        public void ForceResetProcessedMarker()
        {
            lastProcessedDay = day;
            lastProcessedMonth = month;
            lastProcessedYear = year;
            isProcessingDate = false;
        }
    }
}
