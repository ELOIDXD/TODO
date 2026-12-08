using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace TODO
{
    /// <summary>
    /// A small, floating view of today's task values.
    /// The form edits the same TaskItem instances used by the main window.
    /// </summary>
    internal sealed class CompactModeForm : Form
    {
        private readonly IReadOnlyList<TaskItem> tasks;
        private readonly string todayKey;
        private readonly ThemePalette palette;
        private readonly Func<bool> saveChanges;
        private readonly Func<Rectangle, bool, bool> saveWindowPreferences;

        private readonly Panel headerPanel = new Panel();
        private readonly Label titleLabel = new Label();
        private readonly Label dateLabel = new Label();
        private readonly Button pinButton = new Button();
        private readonly Button fullAppButton = new Button();
        private readonly Panel contentPanel = new Panel();
        private readonly DataGridView taskGrid = new DataGridView();
        private readonly Label emptyStateLabel = new Label();
        private readonly Label footerLabel = new Label();

        private bool isBuildingGrid;

        public bool ReturnToFullMode { get; private set; }

        public CompactModeForm(
            IReadOnlyList<TaskItem> tasks,
            DateTime today,
            string todayKey,
            ThemePalette palette,
            Func<bool> saveChanges,
            Rectangle initialBounds,
            bool startPinned,
            Func<Rectangle, bool, bool> saveWindowPreferences)
        {
            this.tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
            this.todayKey = todayKey ?? throw new ArgumentNullException(nameof(todayKey));
            this.palette = palette ?? ThemePalette.Light;
            this.saveChanges = saveChanges ?? throw new ArgumentNullException(nameof(saveChanges));
            this.saveWindowPreferences = saveWindowPreferences
                ?? throw new ArgumentNullException(nameof(saveWindowPreferences));

            ConfigureWindow(initialBounds, startPinned);
            ConfigureLayout(today);
            UpdatePinButtonAppearance();
            ConfigureTaskGrid();
            BuildTaskRows();

            FormClosing += CompactModeForm_FormClosing;
            Shown += (sender, e) => WindowChromeTheme.Apply(this, this.palette);
        }

        private void ConfigureWindow(Rectangle initialBounds, bool startPinned)
        {
            Text = "TODO - Compact";
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            ShowIcon = false;
            MaximizeBox = false;
            MinimizeBox = true;
            MinimumSize = new Size(300, 190);
            BackColor = palette.WindowBackground;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            Bounds = initialBounds;
            TopMost = startPinned;
        }

        private void ConfigureLayout(DateTime today)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = palette.WindowBackground,
                Margin = Padding.Empty,
                Padding = new Padding(8)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

            headerPanel.Dock = DockStyle.Fill;
            headerPanel.BackColor = palette.ToolbarBackground;
            headerPanel.Margin = new Padding(0, 0, 0, 6);

            titleLabel.AutoSize = true;
            titleLabel.Text = "TODO";
            titleLabel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            titleLabel.ForeColor = palette.Text;
            titleLabel.Location = new Point(10, 7);

            dateLabel.AutoSize = true;
            dateLabel.Text = $"Today · {today.ToString("ddd, d MMM", CultureInfo.CurrentCulture)}";
            dateLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            dateLabel.ForeColor = palette.SecondaryText;
            dateLabel.Location = new Point(10, 29);

            ConfigureHeaderButton(pinButton, "Pin", 54);
            pinButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pinButton.Location = new Point(Width - 150, 12);
            pinButton.Click += PinButton_Click;

            ConfigureHeaderButton(fullAppButton, "Full app", 76);
            fullAppButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            fullAppButton.Location = new Point(Width - 90, 12);
            fullAppButton.Click += FullAppButton_Click;

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(dateLabel);
            headerPanel.Controls.Add(pinButton);
            headerPanel.Controls.Add(fullAppButton);

            headerPanel.Resize += (sender, e) =>
            {
                pinButton.Location = new Point(headerPanel.ClientSize.Width - 142, 12);
                fullAppButton.Location = new Point(headerPanel.ClientSize.Width - 82, 12);
            };

            contentPanel.Dock = DockStyle.Fill;
            contentPanel.BackColor = palette.SurfaceBackground;
            contentPanel.Margin = Padding.Empty;

            footerLabel.Dock = DockStyle.Fill;
            footerLabel.Text = "Changes save automatically";
            footerLabel.TextAlign = ContentAlignment.MiddleLeft;
            footerLabel.ForeColor = palette.SecondaryText;
            footerLabel.Font = new Font("Segoe UI", 8F, FontStyle.Regular);
            footerLabel.Margin = new Padding(4, 2, 0, 0);

            layout.Controls.Add(headerPanel, 0, 0);
            layout.Controls.Add(contentPanel, 0, 1);
            layout.Controls.Add(footerLabel, 0, 2);

            Controls.Add(layout);
        }

        private void ConfigureHeaderButton(Button button, string text, int width)
        {
            button.Text = text;
            button.Size = new Size(width, 28);
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.BackColor = palette.SurfaceBackground;
            button.ForeColor = palette.Text;
            button.FlatAppearance.BorderColor = palette.Border;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = palette.MenuHover;
            button.FlatAppearance.MouseDownBackColor = palette.SelectionBackground;
            button.Cursor = Cursors.Hand;
            button.Font = new Font("Segoe UI", 8F, FontStyle.Regular);
        }

        private void ConfigureTaskGrid()
        {
            taskGrid.Dock = DockStyle.Fill;
            taskGrid.BackgroundColor = palette.SurfaceBackground;
            taskGrid.BorderStyle = BorderStyle.None;
            taskGrid.GridColor = palette.Border;
            taskGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            taskGrid.ColumnHeadersVisible = false;
            taskGrid.RowHeadersVisible = false;
            taskGrid.AllowUserToAddRows = false;
            taskGrid.AllowUserToDeleteRows = false;
            taskGrid.AllowUserToResizeRows = false;
            taskGrid.MultiSelect = false;
            taskGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            taskGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            taskGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            taskGrid.RowTemplate.Height = 40;
            taskGrid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            taskGrid.EnableHeadersVisualStyles = false;
            taskGrid.DefaultCellStyle.BackColor = palette.SurfaceBackground;
            taskGrid.DefaultCellStyle.ForeColor = palette.Text;
            taskGrid.DefaultCellStyle.SelectionBackColor = palette.SelectionBackground;
            taskGrid.DefaultCellStyle.SelectionForeColor = palette.Text;
            taskGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            taskGrid.DefaultCellStyle.Padding = new Padding(7, 0, 7, 0);
            taskGrid.AlternatingRowsDefaultCellStyle.BackColor = palette.AlternateRowBackground;
            taskGrid.AlternatingRowsDefaultCellStyle.ForeColor = palette.Text;

            var taskColumn = new DataGridViewTextBoxColumn
            {
                Name = "TaskColumn",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 130,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            var todayColumn = new DataGridViewTextBoxColumn
            {
                Name = "TodayColumn",
                Width = 112,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            todayColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            taskGrid.Columns.Add(taskColumn);
            taskGrid.Columns.Add(todayColumn);

            taskGrid.EditingControlShowing += TaskGrid_EditingControlShowing;
            taskGrid.CurrentCellDirtyStateChanged += TaskGrid_CurrentCellDirtyStateChanged;
            taskGrid.CellValueChanged += TaskGrid_CellValueChanged;
            taskGrid.CellValidating += TaskGrid_CellValidating;
            taskGrid.CellParsing += TaskGrid_CellParsing;
            taskGrid.CellFormatting += TaskGrid_CellFormatting;

            emptyStateLabel.Dock = DockStyle.Fill;
            emptyStateLabel.Text = "No tasks yet\nOpen the full app to add one.";
            emptyStateLabel.TextAlign = ContentAlignment.MiddleCenter;
            emptyStateLabel.ForeColor = palette.SecondaryText;
            emptyStateLabel.BackColor = palette.SurfaceBackground;
            emptyStateLabel.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            contentPanel.Controls.Add(taskGrid);
            contentPanel.Controls.Add(emptyStateLabel);
            emptyStateLabel.BringToFront();
        }

        private void BuildTaskRows()
        {
            isBuildingGrid = true;

            try
            {
                taskGrid.Rows.Clear();

                foreach (TaskItem task in tasks)
                {
                    task.CompletedDays ??= new Dictionary<string, bool>();
                    task.DailyValues ??= new Dictionary<string, decimal>();

                    int rowIndex = taskGrid.Rows.Add();
                    DataGridViewRow row = taskGrid.Rows[rowIndex];

                    row.Tag = task.Id;
                    row.Cells["TaskColumn"].Value = task.Name;

                    if (task.Type == TaskType.Checkbox)
                    {
                        bool completed = task.CompletedDays.TryGetValue(
                            todayKey, out bool savedValue) && savedValue;

                        var checkCell = new ThemedCheckBoxCell(palette)
                        {
                            TrueValue = true,
                            FalseValue = false,
                            Value = completed
                        };

                        checkCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        row.Cells["TodayColumn"] = checkCell;
                    }
                    else
                    {
                        decimal value = task.DailyValues.TryGetValue(
                            todayKey, out decimal savedValue)
                                ? savedValue
                                : 0m;

                        var valueCell = new DataGridViewTextBoxCell
                        {
                            Value = value
                        };

                        valueCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        row.Cells["TodayColumn"] = valueCell;
                    }
                }
            }
            finally
            {
                isBuildingGrid = false;
            }

            taskGrid.ClearSelection();
            emptyStateLabel.Visible = taskGrid.Rows.Count == 0;
            taskGrid.Visible = taskGrid.Rows.Count > 0;
        }

        private TaskItem? FindTaskForRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= taskGrid.Rows.Count)
                return null;

            string? taskId = taskGrid.Rows[rowIndex].Tag as string;
            if (string.IsNullOrWhiteSpace(taskId))
                return null;

            foreach (TaskItem task in tasks)
            {
                if (task.Id == taskId)
                    return task;
            }

            return null;
        }

        private void TaskGrid_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (taskGrid.IsCurrentCellDirty &&
                taskGrid.CurrentCell is DataGridViewCheckBoxCell)
            {
                taskGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void TaskGrid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (isBuildingGrid || e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (taskGrid.Columns[e.ColumnIndex].Name != "TodayColumn")
                return;

            TaskItem? task = FindTaskForRow(e.RowIndex);
            if (task == null)
                return;

            DataGridViewCell cell = taskGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];

            if (cell is DataGridViewCheckBoxCell)
            {
                task.CompletedDays ??= new Dictionary<string, bool>();
                task.CompletedDays[todayKey] =
                    cell.Value != null && Convert.ToBoolean(cell.Value);
            }
            else if (cell is DataGridViewTextBoxCell &&
                     TryParseDailyValue(
                         Convert.ToString(cell.Value, CultureInfo.CurrentCulture) ?? "",
                         task.Unit,
                         out decimal value) && value >= 0)
            {
                task.DailyValues ??= new Dictionary<string, decimal>();
                task.DailyValues[todayKey] = value;
            }
            else
            {
                return;
            }

            saveChanges();
        }

        private void TaskGrid_CellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                taskGrid.Columns[e.ColumnIndex].Name != "TodayColumn")
            {
                return;
            }

            TaskItem? task = FindTaskForRow(e.RowIndex);
            if (task?.Type != TaskType.Value)
                return;

            string input = taskGrid.EditingControl is TextBox textBox
                ? textBox.Text.Trim()
                : Convert.ToString(e.FormattedValue, CultureInfo.CurrentCulture)?.Trim() ?? "";

            if (!TryParseDailyValue(input, task.Unit, out decimal value) || value < 0)
            {
                e.Cancel = true;
                taskGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].ErrorText =
                    "Enter a non-negative number.";
                return;
            }

            taskGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].ErrorText = "";
        }

        private void TaskGrid_CellParsing(object? sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                taskGrid.Columns[e.ColumnIndex].Name != "TodayColumn")
            {
                return;
            }

            TaskItem? task = FindTaskForRow(e.RowIndex);
            if (task?.Type != TaskType.Value)
                return;

            string input = Convert.ToString(e.Value, CultureInfo.CurrentCulture) ?? "";

            if (TryParseDailyValue(input, task.Unit, out decimal value) && value >= 0)
            {
                e.Value = value;
                e.ParsingApplied = true;
            }
        }

        private void TaskGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                taskGrid.Columns[e.ColumnIndex].Name != "TodayColumn")
            {
                return;
            }

            if (taskGrid.Rows[e.RowIndex].Cells[e.ColumnIndex] is not DataGridViewTextBoxCell)
                return;

            if (taskGrid.IsCurrentCellInEditMode &&
                taskGrid.CurrentCell?.RowIndex == e.RowIndex &&
                taskGrid.CurrentCell?.ColumnIndex == e.ColumnIndex)
            {
                return;
            }

            TaskItem? task = FindTaskForRow(e.RowIndex);
            if (task?.Type != TaskType.Value)
                return;

            if (TryParseDailyValue(
                Convert.ToString(e.Value, CultureInfo.CurrentCulture) ?? "0",
                task.Unit,
                out decimal value))
            {
                e.Value = value.ToString("0.##", CultureInfo.CurrentCulture) +
                    (string.IsNullOrWhiteSpace(task.Unit) ? "" : " " + task.Unit);
                e.FormattingApplied = true;
            }
        }

        private void TaskGrid_EditingControlShowing(
            object? sender,
            DataGridViewEditingControlShowingEventArgs e)
        {
            if (e.Control is not TextBox textBox || taskGrid.CurrentCell == null)
                return;

            int rowIndex = taskGrid.CurrentCell.RowIndex;
            TaskItem? task = FindTaskForRow(rowIndex);

            if (task?.Type != TaskType.Value ||
                taskGrid.Columns[taskGrid.CurrentCell.ColumnIndex].Name != "TodayColumn")
            {
                return;
            }

            object? rawValue = taskGrid.CurrentCell.Value;
            if (TryParseDailyValue(
                Convert.ToString(rawValue, CultureInfo.CurrentCulture) ?? "0",
                task.Unit,
                out decimal value))
            {
                textBox.Text = value.ToString("0.################", CultureInfo.CurrentCulture);
            }
            else
            {
                textBox.Text = "0";
            }

            textBox.SelectAll();
        }

        private void PinButton_Click(object? sender, EventArgs e)
        {
            // Commit a value being edited before changing and saving window preferences.
            if (taskGrid.IsCurrentCellInEditMode && !taskGrid.EndEdit())
                return;

            bool previousTopMost = TopMost;
            TopMost = !TopMost;
            UpdatePinButtonAppearance();

            if (!saveWindowPreferences(GetNormalBounds(), TopMost))
            {
                TopMost = previousTopMost;
                UpdatePinButtonAppearance();
            }
        }

        private void UpdatePinButtonAppearance()
        {
            pinButton.Text = TopMost ? "Pinned" : "Pin";
            pinButton.BackColor = TopMost
                ? palette.SelectionBackground
                : palette.SurfaceBackground;
        }

        private Rectangle GetNormalBounds()
        {
            return WindowState == FormWindowState.Normal
                ? Bounds
                : RestoreBounds;
        }

        private void FullAppButton_Click(object? sender, EventArgs e)
        {
            if (taskGrid.IsCurrentCellInEditMode && !taskGrid.EndEdit())
                return;

            ReturnToFullMode = true;
            Close();
        }

        private void CompactModeForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (taskGrid.IsCurrentCellInEditMode && !taskGrid.EndEdit())
            {
                e.Cancel = true;
                ReturnToFullMode = false;
                return;
            }

            // Persist task data and window preferences together when leaving Compact Mode.
            if (!saveWindowPreferences(GetNormalBounds(), TopMost))
            {
                e.Cancel = true;
                ReturnToFullMode = false;
            }
        }

        private static bool TryParseDailyValue(
            string input,
            string? unit,
            out decimal value)
        {
            value = 0m;
            input = input.Trim();

            if (!string.IsNullOrWhiteSpace(unit) &&
                input.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
            {
                input = input.Substring(0, input.Length - unit.Length).Trim();
            }

            if (string.IsNullOrWhiteSpace(input))
                return false;

            NumberStyles styles =
                NumberStyles.AllowLeadingWhite |
                NumberStyles.AllowTrailingWhite |
                NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint;

            if (decimal.TryParse(input, styles, CultureInfo.CurrentCulture, out value))
                return true;

            return decimal.TryParse(input, styles, CultureInfo.InvariantCulture, out value);
        }
    }
}
