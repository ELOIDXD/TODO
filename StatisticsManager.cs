using System;
using System.Collections.Generic;
using System.Globalization;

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

        public int CurrentStreak { get; }

        public int BestStreak { get; }

        public TaskStatistics(
            bool hasStartDate,
            int totalElapsedDays,
            int completedDays,
            int currentStreak,
            int bestStreak)
        {
            HasStartDate = hasStartDate;
            TotalElapsedDays = totalElapsedDays;
            CompletedDays = completedDays;
            CurrentStreak = currentStreak;
            BestStreak = bestStreak;
        }
    }

    internal sealed class StatisticsManager
    {
        private readonly DateManager dateManager;

        public StatisticsManager(DateManager dateManager)
        {
            this.dateManager = dateManager;
        }

        public DateTime? GetHistoryStartDate(TaskItem task)
        {
            DateTime? historyStart = task.StartDate?.Date;

            if (task.Type != TaskType.Value)
                return historyStart;

            task.DailyValues ??=
                new Dictionary<string, decimal>();

            foreach (var record in task.DailyValues)
            {
                // Ignore default zero values before task creation.
                if (record.Value <= 0)
                    continue;

                if (!DateTime.TryParseExact(
                    record.Key,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime recordedDate))
                {
                    continue;
                }

                recordedDate = recordedDate.Date;

                if (!historyStart.HasValue ||
                    recordedDate < historyStart.Value)
                {
                    historyStart = recordedDate;
                }
            }

            return historyStart;
        }

        public TaskStatistics GetTaskStatistics(
            TaskItem task,
            DateTime today)
        {
            today = today.Date;

            DateTime? historyStart =
                GetHistoryStartDate(task);

            if (!historyStart.HasValue)
                return new TaskStatistics(false, 0, 0, 0, 0);

            DateTime startDate = historyStart.Value;

            if (startDate > today)
                return new TaskStatistics(true, 0, 0, 0, 0);

            int totalDays = (today - startDate).Days;
            int activeDays = 0;

            for (DateTime date = startDate;
                 date < today;
                 date = date.AddDays(1))
            {
                if (IsActiveOnDate(task, date))
                    activeDays++;
            }

            DateTime streakEndDate =
                IsActiveOnDate(task, today)
                    ? today
                    : today.AddDays(-1);

            int currentStreak =
                CalculateCurrentStreak(
                    task, startDate, streakEndDate);

            int bestStreak =
                CalculateBestStreak(
                    task, startDate, streakEndDate);

            return new TaskStatistics(
                true,
                totalDays,
                activeDays,
                currentStreak,
                bestStreak);
        }

        private int CalculateCurrentStreak(
            TaskItem task,
            DateTime startDate,
            DateTime endDate)
        {
            if (endDate < startDate)
                return 0;

            int streak = 0;

            for (DateTime date = endDate;
                 date >= startDate;
                 date = date.AddDays(-1))
            {
                if (!IsActiveOnDate(task, date))
                    break;

                streak++;
            }

            return streak;
        }

        private int CalculateBestStreak(
            TaskItem task,
            DateTime startDate,
            DateTime endDate)
        {
            if (endDate < startDate)
                return 0;

            int bestStreak = 0;
            int currentStreak = 0;

            for (DateTime date = startDate;
                 date <= endDate;
                 date = date.AddDays(1))
            {
                if (IsActiveOnDate(task, date))
                {
                    currentStreak++;

                    bestStreak =
                        Math.Max(bestStreak, currentStreak);
                }
                else
                {
                    currentStreak = 0;
                }
            }

            return bestStreak;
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
                    dateKey, out bool completed) && completed;
            }

            if (task.Type == TaskType.Value)
            {
                task.DailyValues ??=
                    new Dictionary<string, decimal>();

                return task.DailyValues.TryGetValue(
                    dateKey, out decimal value) && value > 0;
            }

            return false;
        }
    }
}