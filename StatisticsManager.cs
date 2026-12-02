using System;
using System.Collections.Generic;
using System.Text;

namespace TODO
{
    internal sealed class TaskStatistics
    {
        public bool HasStartDate { get;  }

        public int TotalElapsedDays { get; }

        public int CompletedDays { get; }

        public int MissedDays => 
            TotalElapsedDays - CompletedDays;

        public double? CompletionRate =>
            TotalElapsedDays == 0
                ? null
                : (double)CompletedDays / TotalElapsedDays * 100;

        public TaskStatistics(bool hasStartDate, int totalElapsedDays,  int completedDays)
        {
            HasStartDate = hasStartDate;
            TotalElapsedDays = totalElapsedDays;
            CompletedDays = completedDays;
        }
    }

    internal sealed class StatisticsManager
    {

        private readonly DateManager dateManager;

        public StatisticsManager(DateManager dateManager)
        {
            this.dateManager = dateManager;
        }
        public TaskStatistics GetTaskStatistics(TaskItem task, DateTime today)
        {
            if (!task.StartDate.HasValue)
            {
                return new TaskStatistics(false, 0, 0);
            }
            DateTime startDate = task.StartDate.Value.Date;
            today = today.Date;

            if (startDate >= today)
            {
                return new TaskStatistics(true, 0, 0);
            }
            int totalDays = (today - startDate).Days;
            int completedDays = 0;

            task.CompletedDays ??= new Dictionary<string, bool>();

            for (DateTime date = startDate;
                date < today;
                date = date.AddDays(1))
            {
                string datekey = dateManager.GetDateKey(date);

                if (task.CompletedDays.TryGetValue(datekey, out bool completed) && completed)
                {
                    completedDays++;
                }
            }

            return new TaskStatistics(true, totalDays, completedDays);
        }
    }   
}
