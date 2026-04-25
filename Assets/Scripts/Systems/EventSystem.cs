using UnityEngine;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Enums;

namespace CityBuilder.Systems
{
    public class EventSystem : MonoBehaviour
    {
        private TimeSystem timeSystem;
        private EconomySystem economySystem;
        private PopulationSystem populationSystem;
        private HappinessSystem happinessSystem;

        private List<CityEvent> eventTemplates;
        private List<EventData> activeEvents;

        public float eventChance = 0.1f;

        public System.Action<EventData> OnEventTriggered;

        public void Initialize(TimeSystem time, EconomySystem economy, PopulationSystem population, HappinessSystem happiness)
        {
            timeSystem = time;
            economySystem = economy;
            populationSystem = population;
            happinessSystem = happiness;
            activeEvents = new List<EventData>();

            InitializeEventTemplates();
        }

        private void InitializeEventTemplates()
        {
            eventTemplates = new List<CityEvent>
            {
                new CityEvent
                {
                    title = "新企业入驻",
                    description = "一家知名企业决定在本市设立分公司，带来了大量就业机会。",
                    eventType = EventType.Positive,
                    effect = (CityEventData data) =>
                    {
                        data.populationBoost = 50;
                        data.moneyGain = 5000;
                    }
                },
                new CityEvent
                {
                    title = "旅游业繁荣",
                    description = "游客数量大幅增加，为城市带来了额外收入。",
                    eventType = EventType.Positive,
                    effect = (CityEventData data) =>
                    {
                        data.moneyGain = 3000;
                        data.happinessBoost = 5;
                    }
                },
                new CityEvent
                {
                    title = "自然灾害",
                    description = "一场意外的自然灾害袭击了城市，造成了严重损失。",
                    eventType = EventType.Negative,
                    effect = (CityEventData data) =>
                    {
                        data.moneyLoss = 4000;
                        data.happinessReduction = 10;
                    }
                },
                new CityEvent
                {
                    title = "流行病爆发",
                    description = "城市爆发了一场小规模流行病，居民纷纷选择离开。",
                    eventType = EventType.Negative,
                    effect = (CityEventData data) =>
                    {
                        data.populationLoss = 30;
                        data.happinessReduction = 15;
                    }
                },
                new CityEvent
                {
                    title = "教育改革",
                    description = "市政府推出了新的教育改革政策，提升了市民满意度。",
                    eventType = EventType.Positive,
                    effect = (CityEventData data) =>
                    {
                        data.happinessBoost = 10;
                    }
                },
                new CityEvent
                {
                    title = "税收调整",
                    description = "临时税收调整为城市带来了额外收入。",
                    eventType = EventType.Neutral,
                    effect = (CityEventData data) =>
                    {
                        data.moneyGain = 2000;
                    }
                },
                new CityEvent
                {
                    title = "交通改善",
                    description = "新的交通基础设施项目改善了城市通勤体验。",
                    eventType = EventType.Positive,
                    effect = (CityEventData data) =>
                    {
                        data.happinessBoost = 8;
                        data.moneyGain = 1500;
                    }
                },
                new CityEvent
                {
                    title = "污染超标",
                    description = "城市污染指数严重超标，引发居民不满。",
                    eventType = EventType.Negative,
                    effect = (CityEventData data) =>
                    {
                        data.happinessReduction = 12;
                        data.moneyLoss = 1000;
                    }
                }
            };
        }

        public void CheckForEvents()
        {
            if (Random.value < eventChance)
            {
                TriggerRandomEvent();
            }
        }

        private void TriggerRandomEvent()
        {
            if (eventTemplates == null || eventTemplates.Count == 0)
                return;

            int index = Random.Range(0, eventTemplates.Count);
            CityEvent template = eventTemplates[index];

            CityEventData eventData = new CityEventData();
            template.effect?.Invoke(eventData);

            ApplyEventEffect(eventData);

            EventData newEvent = new EventData
            {
                title = template.title,
                description = template.description,
                eventType = template.eventType,
                day = timeSystem.day,
                month = timeSystem.month,
                year = timeSystem.year
            };

            activeEvents.Add(newEvent);

            while (activeEvents.Count > 20)
            {
                activeEvents.RemoveAt(0);
            }

            OnEventTriggered?.Invoke(newEvent);
        }

        private void ApplyEventEffect(CityEventData eventData)
        {
            if (eventData.moneyGain > 0)
            {
                economySystem.AddMoney(eventData.moneyGain);
            }

            if (eventData.moneyLoss > 0)
            {
                economySystem.SpendMoney(eventData.moneyLoss);
            }
        }

        public List<EventData> GetRecentEvents()
        {
            return new List<EventData>(activeEvents);
        }

        public List<EventData> GetEventsByType(EventType type)
        {
            List<EventData> result = new List<EventData>();
            foreach (var evt in activeEvents)
            {
                if (evt.eventType == type)
                {
                    result.Add(evt);
                }
            }
            return result;
        }

        public void AddCustomEvent(string title, string description, EventType type)
        {
            EventData newEvent = new EventData
            {
                title = title,
                description = description,
                eventType = type,
                day = timeSystem.day,
                month = timeSystem.month,
                year = timeSystem.year
            };

            activeEvents.Add(newEvent);
            OnEventTriggered?.Invoke(newEvent);
        }

        public void LoadEvents(List<EventData> savedEvents)
        {
            activeEvents = new List<EventData>(savedEvents);
        }
    }

    public class CityEvent
    {
        public string title;
        public string description;
        public EventType eventType;
        public System.Action<CityEventData> effect;
    }

    public class CityEventData
    {
        public int populationBoost;
        public int populationLoss;
        public float moneyGain;
        public float moneyLoss;
        public float happinessBoost;
        public float happinessReduction;
    }
}
