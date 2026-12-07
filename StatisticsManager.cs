using System;
using System.Collections.Generic;
using System.Globalization;

namespace TODO
{
    internal enum ValueChartTimeScale
    {
        Daily,
        Weekly,
        Monthly,
        Yearly
    }

    internal sealed class ValueChartPoint
    {
        public DateTime PeriodStart { get; }

        public decimal TotalValue { get; }

        public ValueChartPoint(
            DateTime periodStart,
            decimal totalValue)
        {
            PeriodStart = periodStart;
            TotalValue = totalValue;
        }
    }

    internal sealed class PeakDayStatistics
    {
        public bool HasPeak { get; }

        public decimal PeakValue { get; }

        public IReadOnlyList<DateTime> Dates { get; }

        public PeakDayStatistics(
            bool hasPeak,
            decimal peakValue,
            IReadOnlyList<DateTime> dates)
        {
            HasPeak = hasPeak;
            PeakValue = peakValue;
            Dates = dates;
        }
    }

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

        public PeakDayStatistics GetPeakDay(
    TaskItem task,
    DateTime today)
        {
            if (task.Type != TaskType.Value)
            {
                return new PeakDayStatistics(
                    false, 0m, Array.Empty<DateTime>());
            }

            task.DailyValues ??=
                new Dictionary<string, decimal>();

            today = today.Date;

            decimal? highestValue = null;
            List<DateTime> peakDates = new List<DateTime>();

            foreach (var record in task.DailyValues)
            {
                // Zero and negative values cannot be peak days.
                if (record.Value <= 0)
                    continue;

                // Only accept valid Gregorian date keys.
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

                // Ignore future records.
                if (recordedDate > today)
                    continue;

                if (!highestValue.HasValue ||
                    record.Value > highestValue.Value)
                {
                    highestValue = record.Value;

                    peakDates.Clear();
                    peakDates.Add(recordedDate);
                }
                else if (record.Value == highestValue.Value)
                {
                    // Preserve all dates sharing the highest value.
                    peakDates.Add(recordedDate);
                }
            }

            if (!highestValue.HasValue)
            {
                return new PeakDayStatistics(
                    false, 0m, Array.Empty<DateTime>());
            }

            peakDates.Sort();

            return new PeakDayStatistics(
                true,
                highestValue.Value,
                peakDates);
        }

        public List<ValueChartPoint> GetValueTaskChartData(
            TaskItem task,
            DateTime today,
            ValueChartTimeScale scale)
        {
            List<ValueChartPoint> result =
                new List<ValueChartPoint>();

            if (task.Type != TaskType.Value)
                return result;

            task.DailyValues ??=
                new Dictionary<string, decimal>();

            today = today.Date;

            DateTime? historyStart =
                GetHistoryStartDate(task);

            if (!historyStart.HasValue)
                return result;

            DateTime startDate = historyStart.Value.Date;

            if (startDate > today)
                return result;

            // Include today only when a positive value exists.
            DateTime lastDate = today.AddDays(-1);

            string todayKey = dateManager.GetDateKey(today);

            if (task.DailyValues.TryGetValue(
                todayKey, out decimal todayValue) &&
                todayValue > 0)
            {
                lastDate = today;
            }

            if (startDate > lastDate)
                return result;

            // Accumulate daily values into calendar periods.
            SortedDictionary<DateTime, decimal> totals =
                new SortedDictionary<DateTime, decimal>();

            for (DateTime date = startDate;
                 date <= lastDate;
                 date = date.AddDays(1))
            {
                string dateKey = dateManager.GetDateKey(date);

                decimal dailyValue =
                    task.DailyValues.TryGetValue(
                        dateKey, out decimal value)
                            ? value
                            : 0m;

                DateTime periodStart =
                    GetPeriodStart(date, scale);

                if (totals.TryGetValue(
                    periodStart, out decimal existingTotal))
                {
                    totals[periodStart] =
                        existingTotal + dailyValue;
                }
                else
                {
                    totals[periodStart] = dailyValue;
                }
            }

            // Fill every calendar period, including periods with zero.
            DateTime firstPeriod =
                GetPeriodStart(startDate, scale);

            DateTime lastPeriod =
                GetPeriodStart(lastDate, scale);

            for (DateTime period = firstPeriod;
                 period <= lastPeriod;)
            {
                totals.TryGetValue(
                    period, out decimal periodTotal);

                result.Add(
                    new ValueChartPoint(period, periodTotal));

                DateTime nextPeriod =
                    GetNextPeriod(period, scale);

                if (nextPeriod <= period)
                    break;

                period = nextPeriod;
            }

            return result;
        }

        private static DateTime GetPeriodStart(
            DateTime date,
            ValueChartTimeScale scale)
        {
            date = date.Date;

            switch (scale)
            {
                case ValueChartTimeScale.Daily:
                    return date;

                case ValueChartTimeScale.Weekly:
                    // Monday is the first day of the week.
                    int daysSinceMonday =
                        ((int)date.DayOfWeek + 6) % 7;

                    return date.AddDays(-daysSinceMonday);

                case ValueChartTimeScale.Monthly:
                    return new DateTime(
                        date.Year, date.Month, 1);

                case ValueChartTimeScale.Yearly:
                    return new DateTime(date.Year, 1, 1);

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(scale));
            }
        }

        private static DateTime GetNextPeriod(
            DateTime period,
            ValueChartTimeScale scale)
        {
            return scale switch
            {
                ValueChartTimeScale.Daily =>
                    period.AddDays(1),

                ValueChartTimeScale.Weekly =>
                    period.AddDays(7),

                ValueChartTimeScale.Monthly =>
                    period.AddMonths(1),

                ValueChartTimeScale.Yearly =>
                    period.AddYears(1),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(scale))
            };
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