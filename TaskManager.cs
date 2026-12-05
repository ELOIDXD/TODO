using System;
using System.Collections.Generic;
using System.Text;

namespace TODO
{
    internal sealed class TaskManager
    {
        public TaskItem CreateTask()
        {
            return new TaskItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = "New Task",
                Type = TaskType.Checkbox,
                CompletedDays = new Dictionary<string, bool>(),
                DailyValues = new Dictionary<string, decimal>(),
                Description = "",
                Unit = "",
                StartDate = DateTime.Today
            };
        }

        public TaskItem CreateTask(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Task ID cannot be empty.", nameof(id));

            }
            return new TaskItem
            {
                Id = id,
                Name = "New Task",
                Type = TaskType.Checkbox,
                CompletedDays = new Dictionary<string, bool>(),
                DailyValues= new Dictionary<string, decimal>(),
                Description = "",
                Unit = "",
                StartDate = DateTime.Today
            };

        }

        public TaskItem CreateValueTask(string name, string description, string unit)
        {
            if (string.IsNullOrWhiteSpace (name))
                throw new ArgumentException("Task name is required.");

            if (string.IsNullOrWhiteSpace(unit))
                throw new ArgumentException("Task unit is required.");

            return new TaskItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name.Trim(),
                Type = TaskType.Value,
                Description = description?.Trim() ?? "",
                Unit = unit.Trim(),
                StartDate = DateTime.Today,
                CompletedDays = new Dictionary<string, bool>(),
                DailyValues = new Dictionary<string, decimal>(),
            };
            
        }


        public TaskItem? FindTask(TODO data, string taskId)
        {
            foreach (TaskItem task in data.Tasks)
            {
                if (task.Id == taskId)
                {
                    return task;
                }
            }
            return null;
        }

        public bool DeleteTask(TODO data, string taskId)
        {
            TaskItem? task = FindTask(data, taskId);

            if(task == null)
            {
                return false;
            }

            return data.Tasks.Remove(task);
        }

        public int GetCompletedDayCount(TaskItem task)
        {
            int count = 0;

            if(task.CompletedDays == null)
            {
                return count;
            }

            foreach (bool completed in task.CompletedDays.Values)
            {
                if (completed)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
