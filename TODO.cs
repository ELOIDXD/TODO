using System;
using System.Collections.Generic;

namespace TODO
{

    public enum TaskType
    {
        Checkbox =0,
        Value = 1,
    }

    internal class TODO
    {
        public int Version { get; set; } = 4;

        public List<DayItem> Days { get; set; } = new List<DayItem>();

        public List<TaskItem> Tasks { get; set; } = new List<TaskItem>();

        public AppSettings settings { get; set; } = new AppSettings();
    }

    public class DayItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public string Title { get; set; } = "";
    }

    public class TaskItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public string Name { get; set; } = "";

        public Dictionary<string, bool> CompletedDays { get; set; } = new Dictionary<string, bool>();

        public string Description { get; set; } = "";

        public DateTime? StartDate { get; set; }

        public TaskType Type { get; set; } = TaskType.Checkbox;

        public string Unit { get; set; } = "";

        public Dictionary<string, decimal> DailyValues { get; set; } = 
            new Dictionary<string, decimal>();
    }

    public class AppSettings
    {
        public string BackgroundColor { get; set; } = "Sysyem";

        public string TextColor { get; set; } = "System";

        public string FontName { get; set; } = "";

        public float FontSize { get; set; } = 9.0f;

        public bool IsDarkMode { get; set; } = false;

        public bool HasCompactWindowPlacement { get; set; } = false;

        public int CompactWindowX { get; set; } = 0;

        public int CompactWindowY { get; set; } = 0;

        public int CompactWindowWidth { get; set; } = 360;

        public int CompactWindowHeight { get; set; } = 420;

        public bool CompactWindowTopMost { get; set; } = false;
    }
}
