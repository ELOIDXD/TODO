using System;
using System.Collections.Generic;
using System.Globalization;

namespace TODO
{
    internal sealed class DateManager
    {
        private const int VisibleDayCount = 7;
        private const string DayColumnPrefix = "Day_";

        // Generate the seven dates, oldest first and today last.
        public IReadOnlyList<DateTime> GetVisibleDates(DateTime today)
        {
            today = today.Date;

            List<DateTime> dates =
                new List<DateTime>(VisibleDayCount);

            for (int daysAgo = VisibleDayCount - 1;
                 daysAgo >= 0;
                 daysAgo--)
            {
                dates.Add(today.AddDays(-daysAgo));
            }

            return dates;
        }

        public bool MigrateLegacyPersianDateKeys(TODO data)
        {
            bool changed = false;

            PersianCalendar persianCalendar = new PersianCalendar();

            foreach (TaskItem task in data.Tasks)
            {
                task.CompletedDays ??= new Dictionary<string, bool>();

                // Collect old keys first so we don't modify
                // the dictionary while iterating over it.
                List<KeyValuePair<string, bool>> legacyEntries =
                    new List<KeyValuePair<string, bool>>();

                foreach (KeyValuePair<string, bool> entry in task.CompletedDays)
                {
                    if (TryConvertLegacyPersianDateKey(
                        entry.Key, persianCalendar, out _))
                    {
                        legacyEntries.Add(entry);
                    }
                }

                // Convert the old keys into Gregorian keys.
                foreach (KeyValuePair<string, bool> entry in legacyEntries)
                {
                    if (!TryConvertLegacyPersianDateKey(
                        entry.Key, persianCalendar, out string newKey))
                    {
                        continue;
                    }

                    if (task.CompletedDays.TryGetValue(newKey, out bool existingValue))
                    {
                        // Preserve completed records if either version says true.
                        task.CompletedDays[newKey] = existingValue || entry.Value;
                    }
                    else
                    {
                        task.CompletedDays[newKey] = entry.Value;
                    }

                    task.CompletedDays.Remove(entry.Key);

                    changed = true;
                }
            }

            // Mark the data as using the new date-key format.
            if (data.Version < 2)
            {
                data.Version = 2;
                changed = true;
            }

            return changed;
        }


        private bool TryConvertLegacyPersianDateKey(
            string dateKey,
            PersianCalendar calendar,
            out string gregorianKey)
        {
            gregorianKey = "";

            string[] parts = dateKey.Split('-');

            if (parts.Length != 3)
                return false;

            if (!int.TryParse(parts[0], NumberStyles.None,
                CultureInfo.InvariantCulture, out int year))
                return false;

            if (!int.TryParse(parts[1], NumberStyles.None,
                CultureInfo.InvariantCulture, out int month))
                return false;

            if (!int.TryParse(parts[2], NumberStyles.None,
                CultureInfo.InvariantCulture, out int day))
                return false;

            // Our legacy records were generated using the Persian calendar.
            if (year < 1300 || year > 1600)
                return false;

            try
            {
                DateTime gregorianDate = calendar.ToDateTime(
                    year, month, day, 0, 0, 0, 0);

                gregorianKey = GetDateKey(gregorianDate);

                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        // Generate a consistent date key for saving.
        public string GetDateKey(DateTime date)
        {
            return date.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);
        }

        // Generate the DataGridView column name.
        public string GetColumnName(DateTime date)
        {
            return DayColumnPrefix + GetDateKey(date);
        }

        // Generate the visible column heading.
        public string GetHeaderText(DateTime date)
        {
            return date.ToString("M/d", CultureInfo.CurrentCulture);
        }

        // Only today can be edited.
        public bool IsEditable(DateTime date, DateTime today)
        {
            return date.Date == today.Date;
        }

        // Check whether a column name represents a valid date.
        public bool TryGetDateFromColumnName(
            string? columnName,
            out DateTime date)
        {
            date = default;

            if (string.IsNullOrWhiteSpace(columnName))
                return false;

            if (!columnName.StartsWith(
                DayColumnPrefix,
                StringComparison.Ordinal))
            {
                return false;
            }

            string dateText =
                columnName.Substring(DayColumnPrefix.Length);

            return DateTime.TryParseExact(
                dateText,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        // Determine whether a column is one of our date columns.
        public bool IsDateColumn(string columnName)
        {
            return TryGetDateFromColumnName(columnName, out _);
        }
    }
}