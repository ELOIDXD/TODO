using System;
using System.Collections.Generic;

namespace TODO
{
    internal sealed class TaskStatistics
    {
        public bool HasStartDate { get; }

        public int TotalElapsedDays { get; }

        public int CompletedDays { get; }

        public int MissedDays =>
            TotalElapsedDays - CompletedDays;

        public double? CompletionRate =>
            TotalElapsedDays == 0
                ? null
                : (double)CompletedDays / TotalElapsedDays * 100;

        // Number of consecutive active days.
        public int CurrentStreak { get; }

        public TaskStatistics(
            bool hasStartDate,
            int totalElapsedDays,
            int completedDays,
            int currentStreak)
        {
            HasStartDate = hasStartDate;
            TotalElapsedDays = totalElapsedDays;
            CompletedDays = completedDays;
            CurrentStreak = currentStreak;
        }
    }

    internal sealed class StatisticsManager
    {
        private readonly DateManager dateManager;

        public StatisticsManager(DateManager dateManager)
        {
            this.dateManager = dateManager;
        }

        public TaskStatistics GetTaskStatistics(
            TaskItem task,
            DateTime today)
        {
            today = today.Date;

            if (!task.StartDate.HasValue)
            {
                return new TaskStatistics(false, 0, 0, 0);
            }

            DateTime startDate = task.StartDate.Value.Date;

            if (startDate > today)
            {
                return new TaskStatistics(true, 0, 0, 0);
            }

            int totalDays = (today - startDate).Days;
            int activeDays = 0;

            // Count fully elapsed active days.
            for (DateTime date = startDate;
                 date < today;
                 date = date.AddDays(1))
            {
                if (IsActiveOnDate(task, date))
                {
                    activeDays++;
                }
            }

            int currentStreak =
                CalculateCurrentStreak(task, startDate, today);

            return new TaskStatistics(
                true,
                totalDays,
                activeDays,
                currentStreak);
        }

        private int CalculateCurrentStreak(
            TaskItem task,
            DateTime startDate,
            DateTime today)
        {
            // Today is included only when it is already active.
            // Otherwise, use yesterday so an unfinished day
            // does not prematurely break the streak.
            DateTime currentDate =
                IsActiveOnDate(task, today)
                    ? today
                    : today.AddDays(-1);

            if (currentDate < startDate)
            {
                return 0;
            }

            int streak = 0;

            while (currentDate >= startDate)
            {
                if (!IsActiveOnDate(task, currentDate))
                {
                    break;
                }

                streak++;

                currentDate = currentDate.AddDays(-1);
            }

            return streak;
        }

        private bool IsActiveOnDate(
            TaskItem task,
            DateTime date)
        {
            string dateKey = dateManager.GetDateKey(date);

            if (task.Type == TaskType.Checkbox)
            {
                task.CompletedDays ??=
                    new Dictionary<string, bool>();

                return task.CompletedDays.TryGetValue(
                    dateKey,
                    out bool completed) && completed;
            }

            if (task.Type == TaskType.Value)
            {
                task.DailyValues ??=
                    new Dictionary<string, decimal>();

                return task.DailyValues.TryGetValue(
                    dateKey,
                    out decimal value) && value > 0;
            }

            return false;
        }
    }
}