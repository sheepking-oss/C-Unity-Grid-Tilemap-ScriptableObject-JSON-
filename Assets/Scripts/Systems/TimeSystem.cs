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

        private float dayTimer = 0f;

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
        }

        private void Update()
        {
            if (isPaused)
                return;

            dayTimer += Time.deltaTime * timeSpeed;

            if (dayTimer >= dayDuration)
            {
                dayTimer = 0f;
                AdvanceDay();
            }
        }

        private void AdvanceDay()
        {
            day++;
            int daysInMonth = GetDaysInMonth(month, year);

            OnDayChanged?.Invoke();

            if (day > daysInMonth)
            {
                day = 1;
                month++;

                OnMonthChanged?.Invoke();

                if (month > 12)
                {
                    month = 1;
                    year++;

                    OnYearChanged?.Invoke();
                }
            }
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
    }
}
