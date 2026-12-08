using System;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Collections.Generic;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.WinForms;
using SkiaSharp;



namespace TODO
{
    public partial class Form1 : Form
    {
        
        private string? selectedTaskMenuId = null;

        private ContextMenuStrip taskOptionsMenu = new ContextMenuStrip();

        private TODO todoData = new TODO();
        
        private bool isLoadingData = false;

        private bool dataLoadFailed = false;

        private Panel taskDetailsPanel = new Panel();

        private Label taskDetailstitle = new Label();

        private Button taskDetailsOptionsButton = new Button();

        private TextBox taskDetailsNameEditor = new TextBox();

        private Label taskStartDateLabel = new Label();

        private Label taskStatsStreakLabel = new Label();

        private Label taskDescriptionLabel = new Label();

        private TextBox taskDescriptionTextBox = new TextBox();

        private string? selectedTaskId = null;

        private bool allowTaskNameEdit = false;

        private readonly TaskManager taskManager = new TaskManager();

        private readonly DateManager dateManager = new DateManager();

        private readonly StatisticsManager statisticsmanager;

        private readonly Panel mainToolbarPanel = new Panel();

        private readonly Label mainPageHeadingLabel = new Label();

        private readonly Button addDescriptionButton = new Button();

        private readonly ThemeToggleSwitch btnThemeToggle =
            new ThemeToggleSwitch();

        private readonly Button btnCompactMode = new Button();

        private CompactModeForm? compactModeForm;

        private bool isCompactModeActive = false;

        private ThemePalette activeTheme = ThemePalette.Light;

        private bool isDescriptionExpanded = false;

        // statistic controls
        private Label taskStatsHeadingLabel = new Label();

        private Label taskStatsCountLabel = new Label();

        private Label taskStatsRateLabel = new Label();

        private Panel taskStatsBarPanel = new Panel();

        private Panel taskStatsCompletedSegment = new Panel();

        private Panel taskStatsMissedSegment = new Panel();

        private Label taskStatsCompletedLegend = new Label();

        private Label taskStatsMissedLegend = new Label();

        private Label taskStatsMessageLabel = new Label();

        private Label taskStatsBestStreakLabel = new Label();

        private readonly Label valuePeakDayLabel = new Label();

        private readonly Label valueChartHeadingLabel = new Label();

        private readonly ComboBox valueChartScaleComboBox = new ComboBox();

        private readonly Label valueChartEmptyLabel = new Label();

        private readonly CartesianChart valueTaskChart = new CartesianChart();

        private TaskStatistics? currentTaskStatistics = null;

        


        private readonly SaveManager saveManager =
            new SaveManager(
                Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "TODO",
                    "todo-data.json"));

        private readonly StatusStrip versionStatusStrip = new StatusStrip();

        private readonly ToolStripStatusLabel versionStatusLabel = 
            new ToolStripStatusLabel();

        private readonly ContextMenuStrip addTaskMenu = 
            new ContextMenuStrip();
        public Form1()
        {
            InitializeComponent();

            statisticsmanager = new StatisticsManager(dateManager);

            ConfigureGrid();

            ConfigureVersionDisplay();

            ConfigureMainPageLayout();

            LoadData();

            BuildGridFromData();

            ConfigureTaskDetailsView();

            RegisterOutsideClickHandlers(this);

            btnAddTask.Click += BtnAddTaskMenu_Click;

            addTaskMenu.Items.Add(
                "Checkbox Task", null, btnAddTask_Click);
            addTaskMenu.Items.Add(
                "Value Task", null, AddValueTask_Click);

            dataGridView1.CellContentClick += DataGridView1_CellContentClick;

            dataGridView1.CellValueChanged += DataGridView1_CellValueChanged;

            dataGridView1.CellEndEdit += DataGridView1_CellEndEdit;

            dataGridView1.CellBeginEdit += DataGridView1_CellBeginEdit;

            dataGridView1.EditingControlShowing += DataGridView1_EdittingControlShowing;

            dataGridView1.MouseDown += DataGridView1_MouseDown;

            dataGridView1.CurrentCellDirtyStateChanged += DataGridView1_CurrentCellDirtyStateChanged;

            dataGridView1.CellClick += DataGridView1_CellClick;

            dataGridView1.CellValidating += DataGridView1_CellValidating;

            dataGridView1.CellFormatting += DataGridView1_CellFormatting;

            dataGridView1.CellParsing += DataGridView1_CellParsing;

            FormClosing += Form1_FormClosing;

            taskOptionsMenu.Items.Clear();

            taskOptionsMenu.Items.Add("Rename Task", null, RenameTask_Click);

            taskOptionsMenu.Items.Add("Delete Task", null, DeleteTask_Click);

            addTaskMenu.Items.Clear();

            addTaskMenu.Items.Add("Checkbox Task", null, btnAddTask_Click);

            addTaskMenu.Items.Add("Value Task", null, AddValueTask_Click);

            todoData.settings ??= new AppSettings();

            ApplyTheme(
                todoData.settings.IsDarkMode
                    ? ThemePalette.Dark
                    : ThemePalette.Light);

            Shown += (sender, e) =>
                WindowChromeTheme.Apply(this, activeTheme);
        }


        private void ThemeToggleButton_Click(object? sender, EventArgs e)
        {
            if (dataGridView1.IsCurrentCellInEditMode &&
                !dataGridView1.EndEdit())
            {
                btnThemeToggle.IsDarkMode =
                    !btnThemeToggle.IsDarkMode;

                return;
            }

            todoData.settings ??= new AppSettings();

            todoData.settings.IsDarkMode =
                btnThemeToggle.IsDarkMode;

            ApplyTheme(
                todoData.settings.IsDarkMode
                    ? ThemePalette.Dark
                    : ThemePalette.Light);

            SaveData();
        }

        private void ApplyTheme(ThemePalette palette)
        {
            activeTheme = palette;

            ApplyThemeToControl(this, palette);

            ApplyGridTheme(palette);

            ApplyContextMenuTheme(taskOptionsMenu, palette);
            ApplyContextMenuTheme(addTaskMenu, palette);

            versionStatusStrip.BackColor = palette.WindowBackground;
            versionStatusLabel.ForeColor = palette.SecondaryText;

            btnThemeToggle.Palette = palette;

            btnThemeToggle.IsDarkMode =
                ReferenceEquals(palette, ThemePalette.Dark);
            btnThemeToggle.Invalidate();

            // Chart surface and tooltip colors.
            valueTaskChart.BackColor = palette.SurfaceBackground;

            valueTaskChart.TooltipBackgroundPaint =
                new SolidColorPaint(palette.ChartTooltipBackground);

            valueTaskChart.TooltipTextPaint =
                new SolidColorPaint(palette.ChartTooltipText);

            valueTaskChart.TooltipTextSize = 12;

            // Refresh the chart if a value task is currently open.
            if (taskDetailsPanel.Visible &&
                !string.IsNullOrEmpty(selectedTaskId))
            {
                TaskItem? task =
                    taskManager.FindTask(todoData, selectedTaskId);

                if (task?.Type == TaskType.Value)
                {
                    UpdateValueTaskChart(task);
                }
            }

            // update the native windows title bar.
            WindowChromeTheme.Apply(this, palette);
        }

        private void ApplyThemeToControl(
            Control control,
            ThemePalette palette)
        {
            // Backgrounds.
            if (control == this)
            {
                control.BackColor = palette.WindowBackground;
            }
            else if (control == mainToolbarPanel)
            {
                control.BackColor = palette.ToolbarBackground;
            }
            else if (control == taskDetailsPanel)
            {
                control.BackColor = palette.WindowBackground;
            }
            else if (control == taskStatsBarPanel)
            {
                control.BackColor = palette.ProgressTrack;
            }
            else if (control == taskStatsCompletedSegment)
            {
                control.BackColor = palette.Accent;
            }
            else if (control == taskStatsMissedSegment)
            {
                control.BackColor = palette.Inactive;
            }
            else if (control is Panel)
            {
                control.BackColor = palette.SurfaceBackground;
            }

            // Labels.
            if (control is Label label)
            {
                if (label == taskStartDateLabel ||
                    label == taskStatsMessageLabel ||
                    label == taskStatsMissedLegend ||
                    label == valueChartEmptyLabel)
                {
                    label.ForeColor = palette.SecondaryText;
                }
                else if (label == taskStatsStreakLabel ||
                         label == taskStatsBestStreakLabel ||
                         label == taskStatsRateLabel ||
                         label == taskStatsCompletedLegend ||
                         label == valuePeakDayLabel)
                {
                    label.ForeColor = palette.Accent;
                }
                else
                {
                    label.ForeColor = palette.Text;
                }
            }

            // Buttons.
            if (control is Button button)
            {
                button.UseVisualStyleBackColor = false;
                button.FlatStyle = FlatStyle.Flat;
                button.BackColor = palette.SurfaceBackground;

                button.ForeColor =
                    button == addDescriptionButton
                        ? palette.Link
                        : palette.Text;

                button.FlatAppearance.BorderColor = palette.Border;
                button.FlatAppearance.MouseOverBackColor = palette.MenuHover;
                button.FlatAppearance.MouseDownBackColor = palette.SelectionBackground;
            }

            // Text fields.
            if (control is TextBox textBox)
            {
                textBox.BackColor = palette.InputBackground;
                textBox.ForeColor = palette.Text;
                textBox.BorderStyle = BorderStyle.FixedSingle;
            }

            // Dropdown selector.
            if (control is ComboBox comboBox)
            {
                comboBox.BackColor = palette.InputBackground;
                comboBox.ForeColor = palette.Text;
                comboBox.FlatStyle = FlatStyle.Flat;
            }

            // Chart surface.
            if (control == valueTaskChart)
            {
                valueTaskChart.BackColor = palette.SurfaceBackground;
            }

            // Tool strips, including the version bar.
            if (control is ToolStrip toolStrip)
            {
                toolStrip.BackColor =
                    toolStrip == versionStatusStrip
                        ? palette.WindowBackground
                        : palette.SurfaceBackground;

                toolStrip.ForeColor = palette.SecondaryText;

                foreach (ToolStripItem item in toolStrip.Items)
                {
                    item.BackColor = toolStrip.BackColor;
                    item.ForeColor = palette.SecondaryText;
                }

                return;
            }

            // The grid needs its own dedicated styling.
            if (control is DataGridView grid)
            {
                ApplyGridTheme(palette);
                return;
            }

            // Apply the theme recursively to child controls.
            foreach (Control child in control.Controls)
            {
                ApplyThemeToControl(child, palette);
            }
        }

        private void ApplyGridTheme(ThemePalette palette)
        {
            dataGridView1.BackgroundColor = palette.SurfaceBackground;
            dataGridView1.GridColor = palette.Border;

            dataGridView1.DefaultCellStyle.BackColor =
                palette.SurfaceBackground;

            dataGridView1.DefaultCellStyle.ForeColor =
                palette.Text;

            dataGridView1.DefaultCellStyle.SelectionBackColor =
                palette.SelectionBackground;

            dataGridView1.DefaultCellStyle.SelectionForeColor =
                palette.Text;

            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor =
                palette.AlternateRowBackground;

            dataGridView1.AlternatingRowsDefaultCellStyle.ForeColor =
                palette.Text;

            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor =
                palette.HeaderBackground;

            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor =
                palette.Text;

            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                palette.HeaderBackground;

            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionForeColor =
                palette.Text;

            if (dataGridView1.Columns.Contains("OptionsColumn"))
            {
                DataGridViewColumn optionsColumn =
                    dataGridView1.Columns["OptionsColumn"];

                optionsColumn.DefaultCellStyle.BackColor =
                    palette.SurfaceBackground;

                optionsColumn.DefaultCellStyle.ForeColor =
                    palette.Text;

                optionsColumn.DefaultCellStyle.SelectionBackColor =
                    palette.SelectionBackground;

                optionsColumn.DefaultCellStyle.SelectionForeColor =
                    palette.Text;
            }

            dataGridView1.EnableHeadersVisualStyles = false;

            // Update the custom checkbox cells so they use the active theme.
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                foreach (DataGridViewCell cell in row.Cells)
                {
                    if (cell is ThemedCheckBoxCell checkBoxCell)
                    {
                        checkBoxCell.Palette = palette;
                    }
                }
            }

            dataGridView1.Invalidate();
        }

        private void ApplyContextMenuTheme(
            ContextMenuStrip menu,
            ThemePalette palette)
        {
            menu.BackColor = palette.SurfaceBackground;
            menu.ForeColor = palette.Text;

            menu.Renderer =
                new ToolStripProfessionalRenderer(
                    new ThemeProfessionalColorTable(palette));

            foreach (ToolStripItem item in menu.Items)
            {
                item.BackColor = palette.SurfaceBackground;
                item.ForeColor = palette.Text;
            }
        }


        public void ConfigureGrid()
        {
            Color gridBackground = Color.White;
            Color headerBackground = Color.FromArgb(232, 237, 243);
            Color borderColor = Color.FromArgb(213, 220, 229);
            Color textColor = Color.FromArgb(38, 52, 69);
            Color selectionColor = Color.FromArgb(220, 235, 250);

            dataGridView1.Columns.Clear();

            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;

            dataGridView1.RowHeadersVisible = false;
            dataGridView1.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.None;

            dataGridView1.AutoSizeRowsMode =
                DataGridViewAutoSizeRowsMode.None;

            dataGridView1.SelectionMode =
                DataGridViewSelectionMode.CellSelect;

            dataGridView1.MultiSelect = false;

            dataGridView1.EditMode =
                DataGridViewEditMode.EditOnKeystrokeOrF2;

            // Overall grid appearance.
            dataGridView1.BackgroundColor = gridBackground;
            dataGridView1.BorderStyle = BorderStyle.FixedSingle;
            dataGridView1.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dataGridView1.GridColor = borderColor;

            dataGridView1.EnableHeadersVisualStyles = false;

            dataGridView1.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            dataGridView1.ColumnHeadersHeight = 34;
            dataGridView1.RowTemplate.Height = 30;

            // Column headers.
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor =
                headerBackground;

            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor =
                textColor;

            dataGridView1.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);

            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                headerBackground;

            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionForeColor =
                textColor;

            dataGridView1.ColumnHeadersDefaultCellStyle.Padding =
                new Padding(6, 0, 6, 0);

            // Normal cells.
            dataGridView1.DefaultCellStyle.BackColor = gridBackground;
            dataGridView1.DefaultCellStyle.ForeColor = textColor;

            dataGridView1.DefaultCellStyle.SelectionBackColor =
                selectionColor;

            dataGridView1.DefaultCellStyle.SelectionForeColor =
                textColor;

            dataGridView1.DefaultCellStyle.Font =
                new Font("Segoe UI", 9);

            dataGridView1.DefaultCellStyle.Padding =
                new Padding(5, 0, 5, 0);

            // Alternating rows.
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(248, 250, 252);

            // Task column.
            DataGridViewTextBoxColumn taskColumn =
                new DataGridViewTextBoxColumn();

            taskColumn.Name = "TaskColumn";
            taskColumn.HeaderText = "Task";
            taskColumn.AutoSizeMode =
                DataGridViewAutoSizeColumnMode.Fill;

            taskColumn.MinimumWidth = 180;
            taskColumn.SortMode =
                DataGridViewColumnSortMode.NotSortable;

            dataGridView1.Columns.Add(taskColumn);

            // Options column.
            DataGridViewButtonColumn optionsColumn =
                new DataGridViewButtonColumn();

            optionsColumn.Name = "OptionsColumn";
            optionsColumn.HeaderText = "";
            optionsColumn.Text = "...";
            optionsColumn.UseColumnTextForButtonValue = true;
            optionsColumn.Width = 48;
            optionsColumn.SortMode =
                DataGridViewColumnSortMode.NotSortable;

            optionsColumn.FlatStyle = FlatStyle.Flat;
            optionsColumn.DefaultCellStyle.BackColor = gridBackground;
            optionsColumn.DefaultCellStyle.ForeColor = textColor;
            optionsColumn.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;

            dataGridView1.Columns.Add(optionsColumn);

        }

        private void ConfigureMainPageLayout()
        {
            Color appBackground = Color.FromArgb(243, 245, 248);
            Color toolbarBackground = Color.FromArgb(232, 237, 243);
            Color textColor = Color.FromArgb(38, 52, 69);
            Color secondaryColor = Color.FromArgb(104, 119, 138);
            Color borderColor = Color.FromArgb(213, 220, 229);

            // Main window.
            Text = "TODO";
            BackColor = appBackground;
            MinimumSize = new Size(700, 400);

            // Remove the obsolete Add Day control.
            Controls.Remove(btnAddDay);
            btnAddDay.Dispose();

            // Toolbar.
            mainToolbarPanel.Location = new Point(12, 8);
            mainToolbarPanel.Size =
                new Size(ClientSize.Width - 24, 42);

            mainToolbarPanel.Anchor =
                AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            mainToolbarPanel.BackColor = toolbarBackground;

            // Toolbar heading.
            mainPageHeadingLabel.Text = "Tasks";
            mainPageHeadingLabel.AutoSize = true;
            mainPageHeadingLabel.Location = new Point(12, 12);

            mainPageHeadingLabel.Font =
                new Font("Segoe UI", 11, FontStyle.Bold);

            mainPageHeadingLabel.ForeColor = textColor;

            // Move Add Task into the toolbar.
            Controls.Remove(btnAddTask);

            btnAddTask.Size = new Size(125, 30);
            btnAddTask.Location = new Point(
                mainToolbarPanel.ClientSize.Width - 137, 6);

            btnAddTask.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            btnAddTask.Text = "+ Add Task ▼";
            btnAddTask.FlatStyle = FlatStyle.Flat;
            btnAddTask.UseVisualStyleBackColor = false;
            btnAddTask.BackColor = Color.White;
            btnAddTask.ForeColor = textColor;
            btnAddTask.Cursor = Cursors.Hand;

            btnAddTask.FlatAppearance.BorderColor = borderColor;
            btnAddTask.FlatAppearance.BorderSize = 1;

            mainToolbarPanel.Controls.Add(mainPageHeadingLabel);
            mainToolbarPanel.Controls.Add(btnCompactMode);
            mainToolbarPanel.Controls.Add(btnThemeToggle);
            mainToolbarPanel.Controls.Add(btnAddTask);

            Controls.Add(mainToolbarPanel);
            mainToolbarPanel.BringToFront();

            // Theme toggle switch.
            btnThemeToggle.Size = new Size(110, 30);

            btnThemeToggle.Location =
                new Point(btnAddTask.Left - 122, 6);

            btnThemeToggle.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            btnThemeToggle.Palette = activeTheme;

            btnThemeToggle.CheckedChanged +=
                ThemeToggleButton_Click;

            // Compact mode shortcut.
            btnCompactMode.Size = new Size(78, 30);
            btnCompactMode.Location =
                new Point(btnThemeToggle.Left - 86, 6);
            btnCompactMode.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;
            btnCompactMode.Text = "Compact";
            btnCompactMode.FlatStyle = FlatStyle.Flat;
            btnCompactMode.UseVisualStyleBackColor = false;
            btnCompactMode.BackColor = Color.White;
            btnCompactMode.ForeColor = textColor;
            btnCompactMode.Cursor = Cursors.Hand;
            btnCompactMode.FlatAppearance.BorderColor = borderColor;
            btnCompactMode.FlatAppearance.BorderSize = 1;
            btnCompactMode.Click += BtnCompactMode_Click;

            // Main task grid.
            dataGridView1.Location =
                new Point(12, mainToolbarPanel.Bottom + 8);

            dataGridView1.Anchor =
                AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            dataGridView1.Width = ClientSize.Width - 24;

            // Unified footer appearance.
            versionStatusStrip.BackColor = appBackground;
            versionStatusStrip.ForeColor = secondaryColor;
            versionStatusStrip.Padding = new Padding(10, 0, 0, 0);

            versionStatusLabel.ForeColor = secondaryColor;

            // Recalculate the grid whenever its contents or the window changes.
            dataGridView1.RowsAdded +=
                (s, e) => UpdateTaskGridHeight();

            dataGridView1.RowsRemoved +=
                (s, e) => UpdateTaskGridHeight();

            Resize += (s, e) => UpdateTaskGridHeight();

            UpdateTaskGridHeight();
        }

        private void UpdateTaskGridHeight()
        {
            int rowHeight = dataGridView1.Rows.GetRowsHeight(DataGridViewElementStates.Visible);

            int desiredHeight = dataGridView1.ColumnHeadersHeight + rowHeight + 2;

            int availableHeight = ClientSize.Height - dataGridView1.Top - versionStatusStrip.Height - 12;

            availableHeight = Math.Max(
                dataGridView1.ColumnHeadersHeight + 2,
                availableHeight);

            dataGridView1.Height =
                Math.Max(desiredHeight, availableHeight);
        }

        private void DataGridView1_CellBeginEdit(object? sender, DataGridViewCellCancelEventArgs e)
        {
            if (dataGridView1.Columns[e.ColumnIndex].Name == "TaskColumn" && !allowTaskNameEdit)
            {
                e.Cancel = true;
            }
        }

        private void BtnAddTaskMenu_Click(object? sender, EventArgs e)
        {
            addTaskMenu.Show(
                btnAddTask,
                new Point(0, btnAddTask.Height));
        }

        private void AddValueTask_Click(object? sender, EventArgs e)
        {
            using (ValueTaskDialog dialog = new ValueTaskDialog(activeTheme))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                TaskItem newTask = taskManager.CreateValueTask(
                    dialog.TaskName,
                    dialog.Description,
                    dialog.Unit);

                AddTaskToGrid(newTask, false);
            }
        }

        private void LoadData()
        {
            try
            {
                todoData = saveManager.Load();
            }
            catch (Exception ex)
            {
                dataLoadFailed = true;

                todoData = new TODO();

                dataGridView1.Enabled = false;
                btnAddTask.Enabled = false;

                MessageBox.Show(
                    "Could not load saved data:\n" + ex.Message +
                    "\n\nSaving has been disabled to protect your existing data." +
                    "\n\nA previous save may be available here :\n" +
                    saveManager.BackupFilePath,
                    "Loading Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            todoData.Days ??= new List<DayItem>();
            todoData.Tasks ??= new List<TaskItem>();
            todoData.settings ??= new AppSettings();

            foreach (TaskItem task in todoData.Tasks)
            {
                task.CompletedDays ??= new Dictionary<string, bool>();
                task.DailyValues ??= new Dictionary<string, decimal>();
                task.Description ??= "";
                task.Unit ??= "";
            }

            bool migrated =
    dateManager.MigrateLegacyPersianDateKeys(todoData);

            if (migrated)
            {
                try
                {
                    // Immediately save the migrated data.
                    saveManager.Save(todoData);

                    MessageBox.Show(
                        "Your previous completion history has been converted successfully.",
                        "Data Migration",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Your date history was converted in memory, " +
                        "but the updated save could not be written:\n" + ex.Message,
                        "Migration Save Warning",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }

            if (todoData.Version < 4)
            {
                todoData.Version = 4;

                try
                {
                    saveManager.Save(todoData);
                }
                catch(Exception ex)
                {
                    MessageBox.Show(
                        "The application data was upgraded in memory, " +
                        "but the updated save could not be written:/n" + ex.Message,
                        "Data Upgrade Warning",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
        }

        private void DataGridView1_Leave(object? sender, EventArgs e)
        {
            if (dataGridView1.IsCurrentCellInEditMode)
            {
                dataGridView1.EndEdit();
            }
        }

        private void BuildGridFromData()
        {
            isLoadingData = true;

            try
            {
                dataGridView1.Rows.Clear();

                // Remove old date columns.
                for (int i = dataGridView1.Columns.Count - 1; i >= 0; i--)
                {
                    if (dateManager.IsDateColumn(
                        dataGridView1.Columns[i].Name))
                    {
                        dataGridView1.Columns.RemoveAt(i);
                    }
                }

                DateTime today = DateTime.Today;

                // Create the seven date columns.
                foreach (DateTime date in dateManager.GetVisibleDates(today))
                {
                    AddDayColumn(date, today);
                }

                // Rebuild every task row.
                foreach (TaskItem task in todoData.Tasks)
                {
                    task.CompletedDays ??= new Dictionary<string, bool>();
                    task.DailyValues ??= new Dictionary<string, decimal>();

                    int rowIndex = dataGridView1.Rows.Add();

                    DataGridViewRow row = dataGridView1.Rows[rowIndex];

                    row.Tag = task.Id;
                    row.Cells["TaskColumn"].Value = task.Name;

                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        if (!dateManager.TryGetDateFromColumnName(
                            column.Name, out DateTime date))
                        {
                            continue;
                        }

                        string dateKey = dateManager.GetDateKey(date);

                        DataGridViewCell dateCell;

                        if (task.Type == TaskType.Checkbox)
                        {
                            ThemedCheckBoxCell checkCell =
                                new ThemedCheckBoxCell(activeTheme);

                            checkCell.TrueValue = true;
                            checkCell.FalseValue = false;
                            checkCell.Value =
                                task.CompletedDays.TryGetValue(
                                    dateKey, out bool completed)
                                        ? completed
                                        : false;

                            dateCell = checkCell;
                        }
                        else
                        {
                            DataGridViewTextBoxCell valueCell =
                                new DataGridViewTextBoxCell();

                            valueCell.Value =
                                task.DailyValues.TryGetValue(
                                    dateKey, out decimal value)
                                        ? value
                                        : 0m;

                            valueCell.Style.Alignment =
                                DataGridViewContentAlignment.MiddleCenter;

                            dateCell = valueCell;
                        }

                        

                        row.Cells[column.Index] = dateCell;
                    }
                }
            }
            finally
            {
                isLoadingData = false;
            }
        }

        private void AddDayColumn(DateTime date, DateTime today)
        {
            DataGridViewColumn dayColumn =
                new DataGridViewColumn(new DataGridViewTextBoxCell());

            dayColumn.Name = dateManager.GetColumnName(date);
            dayColumn.HeaderText = dateManager.GetHeaderText(date);
            dayColumn.Width = 80;

            dayColumn.ReadOnly =
                !dateManager.IsEditable(date, today);

            dayColumn.SortMode =
                DataGridViewColumnSortMode.NotSortable;

            dayColumn.DefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;

            int optionsIndex =
                dataGridView1.Columns["OptionsColumn"].Index;

            dataGridView1.Columns.Insert(optionsIndex, dayColumn);
        }

        private void btnAddTask_Click(object? sender, EventArgs e)
        {
            TaskItem newTask = taskManager.CreateTask();

            AddTaskToGrid(newTask, true);
        }

        private void DataGridView1_EdittingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (e.Control is not TextBox textBox)
                return;

            // Keep the existing Enter behavior for task-name editing.
            textBox.KeyDown -= TaskNameTextBox_keyDown;
            textBox.KeyDown += TaskNameTextBox_keyDown;

            if (dataGridView1.CurrentCell == null)
                return;

            int rowIndex = dataGridView1.CurrentCell.RowIndex;
            int columnIndex = dataGridView1.CurrentCell.ColumnIndex;

            if (!dateManager.IsDateColumn(
                dataGridView1.Columns[columnIndex].Name))
            {
                return;
            }

            string? taskId =
                dataGridView1.Rows[rowIndex].Tag as string;

            if (string.IsNullOrEmpty(taskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, taskId);

            if (task?.Type != TaskType.Value)
                return;

            // Put only the raw numerical value in the editor.
            object? cellValue = dataGridView1.CurrentCell.Value;

            string rawValue =
                Convert.ToString(
                    cellValue,
                    CultureInfo.CurrentCulture) ?? "0";

            if (TryParseDailyValue(rawValue, out decimal value))
            {
                textBox.Text = value.ToString(
                    "0.################",
                    CultureInfo.CurrentCulture);
            }
            else
            {
                textBox.Text = "0";
            }

            textBox.SelectAll();
        }

        private void TaskNameTextBox_keyDown(object? sender, KeyEventArgs e)
        {
            if(e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                dataGridView1.EndEdit();
            }
        }

        private void BeginTaksNameEdit(string taskId)
        {

            if (string.IsNullOrWhiteSpace(taskId))
                return;

            // Find the task's current position in the grid.
            int rowIndex = FindTaskRowIndex(taskId);

            if (rowIndex < 0)
                return;

            dataGridView1.CurrentCell =
                dataGridView1.Rows[rowIndex].Cells["TaskColumn"];

            dataGridView1.Focus();

            allowTaskNameEdit = true;

            bool editStarted;

            try
            {
                editStarted = dataGridView1.BeginEdit(true);
            }
            finally
            {
                allowTaskNameEdit = false;
            }

            if (!editStarted)
                return;

            // Select the entire task name.
            if (dataGridView1.EditingControl is TextBox textBox)
            {
                textBox.SelectAll();
            }
        }

        private void TaskDetailsOptionsButton_Click(
    object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedTaskId))
                return;

            selectedTaskMenuId = selectedTaskId;

            taskOptionsMenu.Show(
                taskDetailsOptionsButton,
                new Point(0, taskDetailsOptionsButton.Height));
        }

        private void BeginTaskDetailsNameEdit()
        {
            if (string.IsNullOrEmpty(selectedTaskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, selectedTaskId);

            if (task == null)
                return;

            taskDetailsNameEditor.Text = task.Name;

            taskDetailstitle.Visible = false;
            taskDetailsNameEditor.Visible = true;

            taskDetailsNameEditor.Focus();
            taskDetailsNameEditor.SelectAll();
        }

        private void CommitTaskDetailsNameEdit()
        {
            if (!taskDetailsNameEditor.Visible)
                return;

            if (string.IsNullOrEmpty(selectedTaskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, selectedTaskId);

            if (task == null)
                return;

            string newName = taskDetailsNameEditor.Text.Trim();

            // Don't allow an empty task name.
            if (!string.IsNullOrWhiteSpace(newName))
            {
                task.Name = newName;
            }

            taskDetailstitle.Text = task.Name;

            if (taskDetailsPanel.Visible)
            {
                Text = $"TODO / {task.Name}";
            }

            // Also update the task name in the main grid.
            int rowIndex = FindTaskRowIndex(task.Id);

            if (rowIndex >= 0)
            {
                dataGridView1.Rows[rowIndex]
                    .Cells["TaskColumn"].Value = task.Name;
            }

            taskDetailsNameEditor.Visible = false;
            taskDetailstitle.Visible = true;

            SaveData();
        }

        private void TaskDetailsNameEditor_KeyDown(
    object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                CommitTaskDetailsNameEdit();

                taskDetailsPanel.Focus();
            }

            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                taskDetailsNameEditor.Visible = false;
                taskDetailstitle.Visible = true;
            }
        }

        private void TaskDetailsNameEditor_Leave(
    object? sender, EventArgs e)
        {
            CommitTaskDetailsNameEdit();
        }

        private void SaveTaskDetails()
        {
            if (string.IsNullOrEmpty(selectedTaskId))
                return;

            // Finish an active title edit first.
            if (taskDetailsNameEditor.Visible)
            {
                CommitTaskDetailsNameEdit();
            }

            TaskItem? task =
                taskManager.FindTask(todoData, selectedTaskId);

            if (task == null)
                return;

            task.Description = taskDescriptionTextBox.Text;

            isDescriptionExpanded =
                !string.IsNullOrWhiteSpace(task.Description);

            taskDescriptionLabel.Visible = isDescriptionExpanded;
            taskDescriptionTextBox.Visible = isDescriptionExpanded;
            addDescriptionButton.Visible = !isDescriptionExpanded;

            SaveData();

            LayoutTaskDetailsControls();
        }

        private void TaskDescriptionTextBox_Leave(
    object? sender, EventArgs e)
        {
            SaveTaskDetails();
        }


        private void ConfigureTaskDetailsView()
        {
            taskDetailsPanel.Dock = DockStyle.Fill;
            taskDetailsPanel.Visible = false;
            taskDetailsPanel.BackColor = this.BackColor;
            taskDetailsPanel.AutoScroll = true;

            Color textColor = Color.FromArgb(38, 52, 69);
            Color secondaryColor = Color.FromArgb(104, 119, 138);
            Color accentColor = Color.FromArgb(39, 139, 92);
            Color borderColor = Color.FromArgb(213, 220, 229);

            // Back button.
            Button backButton = new Button();

            backButton.Text = "← Back to Tasks";
            backButton.Size = new Size(130, 32);
            backButton.Location = new Point(20, 16);
            backButton.Click += BtnBackToTask_Click;

            // Options button.
            taskDetailsOptionsButton.Text = "...";
            taskDetailsOptionsButton.Size = new Size(45, 32);
            taskDetailsOptionsButton.Click += TaskDetailsOptionsButton_Click;

            // Task title.
            taskDetailstitle.AutoSize = true;
            taskDetailstitle.Font =
                new Font("Segoe UI", 18, FontStyle.Bold);
            taskDetailstitle.ForeColor = textColor;

            // Task title editor.
            taskDetailsNameEditor.Font =
                new Font("Segoe UI", 18, FontStyle.Bold);
            taskDetailsNameEditor.Width = 450;
            taskDetailsNameEditor.Visible = false;

            taskDetailsNameEditor.KeyDown +=
                TaskDetailsNameEditor_KeyDown;

            taskDetailsNameEditor.Leave +=
                TaskDetailsNameEditor_Leave;

            // Add description button.
            addDescriptionButton.Text = "+ Add description";
            addDescriptionButton.AutoSize = true;
            addDescriptionButton.FlatStyle = FlatStyle.Flat;
            addDescriptionButton.FlatAppearance.BorderSize = 0;
            addDescriptionButton.BackColor = taskDetailsPanel.BackColor;
            addDescriptionButton.ForeColor = Color.FromArgb(35, 105, 170);
            addDescriptionButton.Cursor = Cursors.Hand;

            addDescriptionButton.Click += AddDescriptionButton_Click;

            // Description heading.
            taskDescriptionLabel.Text = "Description";
            taskDescriptionLabel.AutoSize = true;
            taskDescriptionLabel.Font =
                new Font("Segoe UI", 10, FontStyle.Bold);
            taskDescriptionLabel.ForeColor = textColor;

            // Description editor.
            taskDescriptionTextBox.Font =
                new Font("Segoe UI", 10, FontStyle.Regular);

            taskDescriptionTextBox.Multiline = true;
            taskDescriptionTextBox.ScrollBars = ScrollBars.Vertical;
            taskDescriptionTextBox.WordWrap = true;
            taskDescriptionTextBox.BorderStyle = BorderStyle.FixedSingle;
            taskDescriptionTextBox.Height = 80;
            taskDescriptionTextBox.Visible = false;

            taskDescriptionTextBox.Leave +=
                TaskDescriptionTextBox_Leave;

            taskDescriptionLabel.Visible = false;

            // Progress heading.
            taskStatsHeadingLabel.Text = "Progress";
            taskStatsHeadingLabel.AutoSize = true;
            taskStatsHeadingLabel.Font =
                new Font("Segoe UI", 11, FontStyle.Bold);
            taskStatsHeadingLabel.ForeColor = textColor;

            // Start date.
            taskStartDateLabel.AutoSize = true;
            taskStartDateLabel.Font =
                new Font("Segoe UI", 9, FontStyle.Regular);
            taskStartDateLabel.ForeColor = secondaryColor;

            // Current Streak
            taskStatsStreakLabel.AutoSize = true;
            taskStatsStreakLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            taskStatsStreakLabel.ForeColor = accentColor;

            // Best Streak
            taskStatsBestStreakLabel.AutoSize = true;
            taskStatsBestStreakLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            taskStatsBestStreakLabel.ForeColor = accentColor;

            // Peak Day
            valuePeakDayLabel.AutoSize = true;
            valuePeakDayLabel.Font =
                new Font("Segoe UI", 9, FontStyle.Bold);
            valuePeakDayLabel.ForeColor = accentColor;
            valuePeakDayLabel.TextAlign = ContentAlignment.MiddleLeft;

            valuePeakDayLabel.Visible = false;

            // Completed / total days.
            taskStatsCountLabel.AutoSize = true;
            taskStatsCountLabel.Font =
                new Font("Segoe UI", 12, FontStyle.Bold);
            taskStatsCountLabel.ForeColor = textColor;

            // Completion percentage.
            taskStatsRateLabel.AutoSize = true;
            taskStatsRateLabel.Font =
                new Font("Segoe UI", 12, FontStyle.Bold);
            taskStatsRateLabel.ForeColor = accentColor;

            // Progress bar.
            taskStatsBarPanel.Height = 20;
            taskStatsBarPanel.BackColor = Color.FromArgb(225, 229, 235);
            taskStatsBarPanel.BorderStyle = BorderStyle.None;

            taskStatsCompletedSegment.BackColor = accentColor;
            taskStatsMissedSegment.BackColor = Color.FromArgb(170, 177, 187);

            taskStatsBarPanel.Controls.Add(taskStatsCompletedSegment);
            taskStatsBarPanel.Controls.Add(taskStatsMissedSegment);

            // Progress legends.
            taskStatsCompletedLegend.AutoSize = true;
            taskStatsCompletedLegend.ForeColor = accentColor;
            taskStatsCompletedLegend.Font =
                new Font("Segoe UI", 9);

            taskStatsMissedLegend.AutoSize = true;
            taskStatsMissedLegend.ForeColor = secondaryColor;
            taskStatsMissedLegend.Font =
                new Font("Segoe UI", 9);

            // Additional information.
            taskStatsMessageLabel.AutoSize = true;
            taskStatsMessageLabel.ForeColor = secondaryColor;
            taskStatsMessageLabel.Font =
                new Font("Segoe UI", 9);

            // Value chart heading.
            valueChartHeadingLabel.Text = "Activity over time";
            valueChartHeadingLabel.AutoSize = true;
            valueChartHeadingLabel.Font =
                new Font("Segoe UI", 11, FontStyle.Bold);
            valueChartHeadingLabel.ForeColor = textColor;

            // Chart time-scale selector.
            valueChartScaleComboBox.DropDownStyle =
                ComboBoxStyle.DropDownList;

            valueChartScaleComboBox.Font =
                new Font("Segoe UI", 9);

            valueChartScaleComboBox.Width = 135;

            valueChartScaleComboBox.Items.AddRange(
                new object[]
                {
                    "Daily",
                    "Weekly",
                    "Monthly",
                    "Yearly"
                });

            valueChartScaleComboBox.SelectedIndex = 0;

            valueChartScaleComboBox.Visible = false;

            valueChartScaleComboBox.SelectedIndexChanged +=
                ValueChartScaleComboBox_SelectedIndexChange;

            // Empty chart message.
            valueChartEmptyLabel.Text =
                "No completed days to chart yet.";

            valueChartEmptyLabel.AutoSize = true;
            valueChartEmptyLabel.Font =
                new Font("Segoe UI", 9);
            valueChartEmptyLabel.ForeColor = secondaryColor;

            // Chart appearance.
            valueTaskChart.BackColor = Color.White;
            valueTaskChart.LegendPosition = LegendPosition.Hidden;
            valueTaskChart.TooltipPosition = TooltipPosition.Top;

            // Initially hidden.
            valueChartHeadingLabel.Visible = false;
            valueChartEmptyLabel.Visible = false;
            valueTaskChart.Visible = false;

            // Add controls.
            taskDetailsPanel.Controls.Add(backButton);
            taskDetailsPanel.Controls.Add(taskDetailsOptionsButton);
            taskDetailsPanel.Controls.Add(taskDetailstitle);
            taskDetailsPanel.Controls.Add(taskDetailsNameEditor);

            taskDetailsPanel.Controls.Add(addDescriptionButton);
            taskDetailsPanel.Controls.Add(taskDescriptionLabel);
            taskDetailsPanel.Controls.Add(taskDescriptionTextBox);

            taskDetailsPanel.Controls.Add(taskStatsHeadingLabel);
            taskDetailsPanel.Controls.Add(taskStatsStreakLabel);
            taskDetailsPanel.Controls.Add(taskStatsBestStreakLabel);
            taskDetailsPanel.Controls.Add(valuePeakDayLabel);
            taskDetailsPanel.Controls.Add(taskStartDateLabel);
            taskDetailsPanel.Controls.Add(taskStatsCountLabel);
            taskDetailsPanel.Controls.Add(taskStatsRateLabel);
            taskDetailsPanel.Controls.Add(taskStatsBarPanel);
            taskDetailsPanel.Controls.Add(taskStatsCompletedLegend);
            taskDetailsPanel.Controls.Add(taskStatsMissedLegend);
            taskDetailsPanel.Controls.Add(taskStatsMessageLabel);
            taskDetailsPanel.Controls.Add(valueChartHeadingLabel);
            taskDetailsPanel.Controls.Add(valueChartScaleComboBox);
            taskDetailsPanel.Controls.Add(valueTaskChart);
            taskDetailsPanel.Controls.Add(valueChartEmptyLabel);

            

            taskDetailsPanel.SizeChanged +=
                (s, e) => LayoutTaskDetailsControls();

            Controls.Add(taskDetailsPanel);
            taskDetailsPanel.BringToFront();

            LayoutTaskDetailsControls();
        }

        private void  LayoutTaskDetailsControls()
        {
            int panelWidth = taskDetailsPanel.ClientSize.Width;
            int contentWidth = Math.Max(200, panelWidth - 40);

            // Both navigation buttons share exactly the same vertical position.
            taskDetailsOptionsButton.Location = new Point(
                panelWidth - taskDetailsOptionsButton.Width - 20,
                16);

            taskDetailsOptionsButton.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            // Task title.
            taskDetailstitle.Location = new Point(20, 68);

            taskDetailsNameEditor.Location = new Point(20, 68);

            // Description section.
            int statisticsTop;

            if (isDescriptionExpanded)
            {
                taskDescriptionLabel.Location = new Point(20, 122);

                taskDescriptionTextBox.Location = new Point(20, 148);
                taskDescriptionTextBox.Width = contentWidth;

                statisticsTop = 254;
            }
            else
            {
                addDescriptionButton.Location = new Point(20, 122);

                statisticsTop = 174;
            }

            // Statistics section.
            taskStatsHeadingLabel.Location =
                new Point(20, statisticsTop);

            taskStartDateLabel.Location =
                new Point(20, statisticsTop + 30);

            taskStatsStreakLabel.Location =
                new Point(20, statisticsTop + 55);

            taskStatsBestStreakLabel.Location =
                new Point(20, statisticsTop + 80);

            taskStatsCountLabel.Location =
                new Point(20, statisticsTop + 108);

            // Peak Day
            valuePeakDayLabel.Location =
                new Point(20, statisticsTop + 132);

            valuePeakDayLabel.MaximumSize =
                new Size(contentWidth, 0);

            taskStatsRateLabel.Location =
                new Point(
                    Math.Max(20, panelWidth - 20 - taskStatsRateLabel.Width),
                    statisticsTop + 108);

            // Progress bar.
            taskStatsBarPanel.Location =
                new Point(20, statisticsTop + 143);

            taskStatsBarPanel.Width = contentWidth;

            // Progress legends.
            taskStatsCompletedLegend.Location =
                new Point(20, statisticsTop + 175);

            taskStatsMissedLegend.Location =
                new Point(
                    Math.Max(20, panelWidth - 20 - taskStatsMissedLegend.Width),
                    statisticsTop + 175);

            taskStatsMessageLabel.Location =
                new Point(20, statisticsTop + 203);

            // Value chart.
            int chartTop = Math.Max(
                statisticsTop + 180,
                valuePeakDayLabel.Visible
                    ? valuePeakDayLabel.Bottom + 16
                    : statisticsTop + 150);

            valueChartHeadingLabel.Location =
                new Point(20, chartTop);

            valueChartScaleComboBox.Location =
                new Point(
                    Math.Max(
                        20,
                        panelWidth - 20 - valueChartScaleComboBox.Width),
                    chartTop - 5);
            valueChartScaleComboBox.Anchor =
                AnchorStyles.Top | AnchorStyles.Right;

            valueTaskChart.Location =
                new Point(20, chartTop + 28);

            valueTaskChart.Size =
                new Size(contentWidth, 300);

            valueTaskChart.Anchor =
                AnchorStyles.Top |
                AnchorStyles.Left |
                AnchorStyles.Right;

            valueChartEmptyLabel.Location =
                new Point(20, chartTop + 42);

            int contentBottom;

            if (taskStatsMessageLabel.Visible)
            {
                contentBottom = taskStatsMessageLabel.Bottom;
            }
            else if (valueTaskChart.Visible)
            {
                contentBottom = valueTaskChart.Bottom;
            }
            else if (valueChartEmptyLabel.Visible)
            {
                contentBottom = valueChartEmptyLabel.Bottom;
            }
            else if (valuePeakDayLabel.Visible)
            {
                contentBottom = valuePeakDayLabel.Bottom;
            }
            else
            {
                contentBottom = taskStatsBestStreakLabel.Bottom;
            }

            taskDetailsPanel.AutoScrollMinSize =
                new Size(0, contentBottom + 24);


            RefreshTaskStatisticsBar();
        }

        private void AddDescriptionButton_Click(object? sender, EventArgs e)
        {
            isDescriptionExpanded = true;

            addDescriptionButton.Visible = false;
            taskDescriptionLabel.Visible = true;
            taskDescriptionTextBox.Visible = true;

            LayoutTaskDetailsControls();

            taskDescriptionTextBox.Focus();
        }

        private void UpdateTaskStatistics(TaskStatistics stats)
        {
            currentTaskStatistics = stats;

            if (!stats.HasStartDate)
            {
                taskStatsCountLabel.Text = "Statistics unavailable";
                taskStatsRateLabel.Text = "-";

                taskStatsCompletedLegend.Text = "";
                taskStatsMissedLegend.Text = "";

                taskStatsMessageLabel.Text =
                    "The creation date of this task has not been recorded.";
            }
            else
            {
                taskStatsCountLabel.Text =
                    $"{stats.CompletedDays} / {stats.TotalElapsedDays} days";

                taskStatsRateLabel.Text =
                    stats.CompletionRate.HasValue
                        ? $"{stats.CompletionRate.Value:0.#}%"
                        : "-";

                taskStatsCompletedLegend.Text =
                    $"{stats.CompletedDays} completed";

                taskStatsMissedLegend.Text =
                    $"{stats.MissedDays} not completed";

                taskStatsMessageLabel.Text =
                    stats.TotalElapsedDays == 0
                        ? "No fully elapsed days yet."
                        : "Today's completion is not included.";
            }

            LayoutTaskDetailsControls();
        }

        private void UpdateValueTaskPeakDay(TaskItem task)
        {
            PeakDayStatistics peak =
                statisticsmanager.GetPeakDay(
                    task,
                    DateTime.Today);

            if (!peak.HasPeak)
            {
                valuePeakDayLabel.Text =
                    "Peak day: No active day recorded.";
            }
            else
            {
                string peakDates = string.Join(
                    ", ",
                    peak.Dates.Select(date =>
                    date.ToString(
                        "dd MM yyyy",
                        CultureInfo.InvariantCulture)));

                valuePeakDayLabel.Text =
                    $"Peak day: {peak.PeakValue:0.##} {task.Unit}" +
                    $" - {peakDates}";
            }
            valuePeakDayLabel.Visible = true;
        }


        private void UpdateValueTaskChart(TaskItem task)
        {
            task.DailyValues ??=
                new Dictionary<string, decimal>();

            ValueChartTimeScale scale =
                valueChartScaleComboBox.SelectedIndex switch
                {
                    1 => ValueChartTimeScale.Weekly,
                    2 => ValueChartTimeScale.Monthly,
                    3 => ValueChartTimeScale.Yearly,
                    _ => ValueChartTimeScale.Daily
                };

            valueChartHeadingLabel.Text =
                $"{scale} activity";

            valueChartHeadingLabel.Visible = true;
            valueChartScaleComboBox.Visible = true;
            valueChartEmptyLabel.Visible = false;
            valueTaskChart.Visible = false;

            // Clear the previous chart.
            valueTaskChart.Series = Array.Empty<ISeries>();

            // Ask StatisticsManager for the aggregated data.
            List<ValueChartPoint> chartData =
                statisticsmanager.GetValueTaskChartData(
                    task,
                    DateTime.Today,
                    scale);

            if (chartData.Count == 0)
            {
                valueChartEmptyLabel.Text =
                    "No recorded history is available for this period.";

                valueChartEmptyLabel.Visible = true;
                return;
            }

            // Convert the calculated points into LiveCharts points.
            List<DateTimePoint> points =
                chartData.Select(point =>
                    new DateTimePoint(
                        point.PeriodStart,
                        (double)point.TotalValue))
                .ToList();

            // Configure the horizontal axis for the selected scale.
            TimeSpan axisUnitWidth;
            TimeSpan axisMinStep;
            string dateFormat;

            switch (scale)
            {
                case ValueChartTimeScale.Daily:
                    axisUnitWidth = TimeSpan.FromDays(1);
                    axisMinStep = TimeSpan.FromDays(3);
                    dateFormat = "dd MMM";
                    break;

                case ValueChartTimeScale.Weekly:
                    axisUnitWidth = TimeSpan.FromDays(7);
                    axisMinStep = TimeSpan.FromDays(14);
                    dateFormat = "dd MMM";
                    break;

                case ValueChartTimeScale.Monthly:
                    axisUnitWidth = TimeSpan.FromDays(30);
                    axisMinStep = TimeSpan.FromDays(60);
                    dateFormat = "MMM yy";
                    break;

                case ValueChartTimeScale.Yearly:
                    axisUnitWidth = TimeSpan.FromDays(365);
                    axisMinStep = TimeSpan.FromDays(365);
                    dateFormat = "yyyy";
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(scale));
            }

            valueTaskChart.XAxes = new Axis[]
            {
                new DateTimeAxis(
                    axisUnitWidth,
                    date => date.ToString(
                    dateFormat,
                    CultureInfo.InvariantCulture))
                {

                                         LabelsPaint =
                        new SolidColorPaint(activeTheme.ChartLabel),
                    SeparatorsPaint =
                    new SolidColorPaint(activeTheme.ChartGrid)
                    {
                        StrokeThickness = 1
                    },
                     MinStep = axisMinStep.Ticks,
                     LabelsRotation = 0,
                     TextSize = 10

                }


            };

            // Vertical axis: accumulated task quantity.
            valueTaskChart.YAxes = new Axis[]
            {
                new Axis
                {
                    Name = task.Unit,

                    NamePaint = 
                        new SolidColorPaint(activeTheme.ChartLabel),

                    LabelsPaint = 
                        new SolidColorPaint(activeTheme.ChartLabel),

                    SeparatorsPaint = 
                        new SolidColorPaint(activeTheme.ChartGrid)
                        {
                            StrokeThickness = 1
                        },

                    MinLimit = 0,

                    Labeler = value =>
                        value.ToString(
                        "0.##",
                        CultureInfo.CurrentCulture),

                        TextSize = 11
                }
            };

            // Draw the aggregated values.
            valueTaskChart.Series = new ISeries[]
            {
        new LineSeries<DateTimePoint>
        {
            Name = $"{scale} total {task.Unit}",

            Values = points,

            Fill = null,

            Stroke = new SolidColorPaint(activeTheme.ChartAccent)
            {
                StrokeThickness = 3
            },

            GeometryFill = new SolidColorPaint(activeTheme.ChartAccent),

            GeometryStroke = new SolidColorPaint(activeTheme.ChartBackground)
            {
                StrokeThickness = 2
            },

            GeometrySize = 8,

            LineSmoothness = 0
        }
            };

            valueTaskChart.Visible = true;
        }

        private void ValueChartScaleComboBox_SelectedIndexChange(
    object? sender,
    EventArgs e)
        {
            if (!taskDetailsPanel.Visible ||
                string.IsNullOrEmpty(selectedTaskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, selectedTaskId);

            if (task?.Type != TaskType.Value)
                return;

            // Remember the current scroll position.
            Point previousScrollPosition =
                taskDetailsPanel.AutoScrollPosition;

            // Update chart data without rebuilding the page layout.
            UpdateValueTaskChart(task);

            // Restore the previous scroll position.
            taskDetailsPanel.AutoScrollPosition = new Point(
                -previousScrollPosition.X,
                -previousScrollPosition.Y);
        }

        private void RefreshTaskStatisticsBar()
        {
            if (currentTaskStatistics == null ||
                !currentTaskStatistics.HasStartDate ||
                currentTaskStatistics.TotalElapsedDays == 0)
            {
                taskStatsCompletedSegment.Width = 0;
                taskStatsMissedSegment.Width = 0;
                return;
            }

            int totalWidth = taskStatsBarPanel.ClientSize.Width;
            int totalDays = currentTaskStatistics.TotalElapsedDays;
            int completedDays = currentTaskStatistics.CompletedDays;

            int completedWidth = (int)Math.Round(
                (double)completedDays / totalDays * totalWidth);

            completedWidth = Math.Clamp(completedWidth, 0, totalWidth);

            int missedWidth = totalWidth - completedWidth;

            taskStatsCompletedSegment.Location = new Point(0, 0);
            taskStatsCompletedSegment.Size = new Size(completedWidth, taskStatsBarPanel.ClientSize.Height);

            taskStatsMissedSegment.Location =
                new Point(completedWidth, 0);

            taskStatsMissedSegment.Size =
                new Size(missedWidth, taskStatsBarPanel.ClientSize.Height);
        }

       

        private void OpenTaskDetails(string taskId)
        {
            dataGridView1.EndEdit();
            SaveData();

            TaskItem? task =
                taskManager.FindTask(todoData, taskId);

            if (task == null)
                return;

            selectedTaskId = task.Id;

            Text = $"TODO / {task.Name}";

            // Display the task name.
            taskDetailstitle.Text = task.Name;
            taskDetailstitle.Visible = true;
            taskDetailsNameEditor.Visible = false;

            // Display its creation date.
            taskStartDateLabel.Text = task.StartDate.HasValue
                ? "Start date: " + task.StartDate.Value.ToString("D")
                : "Start date: Not recorded";

            TaskStatistics statistics =
    statisticsmanager.GetTaskStatistics(
        task,
        DateTime.Today);

            taskStatsStreakLabel.Text =
                statistics.HasStartDate
                    ? $"Current streak: {statistics.CurrentStreak} " +
                      (statistics.CurrentStreak == 1 ? "day" : "days")
                    : "Current streak: unavailable";

            taskStatsStreakLabel.Visible = true;

            taskStatsBestStreakLabel.Text =
                statistics.HasStartDate
                ? $"Best streak: {statistics.BestStreak} " +
                (statistics.BestStreak == 1 ? "day" : "days")
                : "Best streak: unavailable";

            taskStatsBestStreakLabel.Visible = true;

            // Display its description.
            taskDescriptionTextBox.Text = task.Description ?? "";

            isDescriptionExpanded =
                !string.IsNullOrWhiteSpace(task.Description);

            taskDescriptionLabel.Visible = isDescriptionExpanded;
            taskDescriptionTextBox.Visible = isDescriptionExpanded;
            addDescriptionButton.Visible = !isDescriptionExpanded;

            valueChartScaleComboBox.Visible = false;
            valueChartHeadingLabel.Visible = false;
            valueChartEmptyLabel.Visible = false;
            valuePeakDayLabel.Visible = false;
            valueTaskChart.Visible = false;

            if (task.Type == TaskType.Checkbox)
            {
                taskStatsHeadingLabel.Visible = true;
                taskStatsCountLabel.Visible = true;
                taskStatsRateLabel.Visible = true;
                taskStatsBarPanel.Visible = true;
                taskStatsCompletedLegend.Visible = true;
                taskStatsMissedLegend.Visible = true;
                taskStatsMessageLabel.Visible = true;

                UpdateTaskStatistics(statistics);
            }
            else
            {
     
                taskStatsHeadingLabel.Visible = true;
                taskStatsCountLabel.Visible = true;

                taskStatsCountLabel.Text = $"Unit: {task.Unit}";

                taskStatsRateLabel.Visible = false;
                taskStatsBarPanel.Visible = false;
                taskStatsCompletedLegend.Visible = false;
                taskStatsMissedLegend.Visible = false;

                taskStatsMessageLabel.Visible= false;

                UpdateValueTaskPeakDay(task);
                UpdateValueTaskChart(task);
            }

            taskDetailsPanel.Visible = true;
            taskDetailsPanel.BringToFront();

            LayoutTaskDetailsControls();
        }

        private void BtnBackToTask_Click(object? sender, EventArgs e)
        {
            SaveTaskDetails();

            taskDetailsPanel.Visible = false;
            selectedTaskId = null;

            Text = "TODO";
        }

        private void DataGridView1_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (dataGridView1.Columns[e.ColumnIndex].Name != "TaskColumn")
                return;

            if (dataGridView1.IsCurrentCellInEditMode &&
                dataGridView1.CurrentCell?.RowIndex == e.RowIndex &&
                dataGridView1.CurrentCell?.ColumnIndex == e.ColumnIndex)
            {
                return;
            }

            string? taskId = dataGridView1.Rows[e.RowIndex].Tag as string;

            if (string.IsNullOrEmpty(taskId))
                return;

            OpenTaskDetails(taskId);
        }


        private void SaveData()
        {
            if (isLoadingData || dataLoadFailed)
                return;

            try
            {
                List<TaskItem> updatedTasks = new List<TaskItem>();

                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.IsNewRow)
                        continue;

                    string taskId = row.Tag as string
                        ?? Guid.NewGuid().ToString("N");

                    row.Tag = taskId;

                    TaskItem? task =
                        taskManager.FindTask(todoData, taskId);

                    if (task == null)
                    {
                        task = taskManager.CreateTask(taskId);
                    }

                    task.Name =
                        Convert.ToString(row.Cells["TaskColumn"].Value) ?? "";

                    task.CompletedDays ??= new Dictionary<string, bool>();

                    task.DailyValues ??= new Dictionary<string, decimal>();

                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        if (!dateManager.TryGetDateFromColumnName(
    column.Name, out DateTime date))
                        {
                            continue;
                        }

                        string dateKey = dateManager.GetDateKey(date);

                        DataGridViewCell cell = row.Cells[column.Index];

                        if (task.Type == TaskType.Checkbox &&
                            cell is DataGridViewCheckBoxCell)
                        {
                            object? cellValue = cell.Value;

                            bool completed =
                                cellValue != null &&
                                Convert.ToBoolean(cellValue);

                            task.CompletedDays[dateKey] = completed;
                        }
                        else if (task.Type == TaskType.Value &&
                                 cell is DataGridViewTextBoxCell)
                        {
                            object? cellValue = cell.Value;

                            string valueText =
                                Convert.ToString(
                                    cellValue,
                                    CultureInfo.CurrentCulture) ?? "";

                            if (TryParseDailyValue(Convert.ToString(cellValue,
                                CultureInfo.CurrentCulture) ?? "",
                                task.Unit, out decimal dailyValue)
                                && dailyValue >= 0)
                            {
                                task.DailyValues[dateKey] = dailyValue;
                            }
                        }
                    }
                

                    updatedTasks.Add(task);
                }

                todoData.Tasks = updatedTasks;

                saveManager.Save(todoData);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not save the data:\n" + ex.Message,
                    "Save Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void DataGridView1_CellValueChanged(
    object? sender, DataGridViewCellEventArgs e)
        {
            if (isLoadingData)
                return;

            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            
            if (dateManager.IsDateColumn(
                dataGridView1.Columns[e.ColumnIndex].Name))
            {
                SaveData();
            }
        }


        private void DataGridView1_CellEndEdit(
    object? sender, DataGridViewCellEventArgs e)
        {
            if (isLoadingData)
                return;

            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (dataGridView1.Columns[e.ColumnIndex].Name
                == "TaskColumn")
            {
                SaveData();
            }
        }

        private void DataGridView1_CurrentCellDirtyStateChanged(
    object? sender, EventArgs e)
        {
            if (dataGridView1.IsCurrentCellDirty &&
                dataGridView1.CurrentCell is DataGridViewCheckBoxCell)
            {
                dataGridView1.CommitEdit(
                    DataGridViewDataErrorContexts.Commit
                );
            }
        }

        private void DataGridView1_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (dataGridView1.Columns[e.ColumnIndex].Name != "OptionsColumn")
                return;

            FinishTaskEditing(false);
            selectedTaskMenuId = dataGridView1.Rows[e.RowIndex].Tag as string;

            if (string.IsNullOrEmpty(selectedTaskMenuId))
                return;

            Rectangle cellRectangle = dataGridView1.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);

            taskOptionsMenu.Show(dataGridView1, new Point(cellRectangle.Left, cellRectangle.Bottom));
        }

        private void DeleteTask_Click(object? sender, EventArgs e)
        {
            string? taskId = selectedTaskMenuId;

            selectedTaskMenuId = null;

            if (string.IsNullOrEmpty(taskId))
                return;

            int rowIndex = FindTaskRowIndex(taskId);

            if (rowIndex < 0)
                return;

            if (taskDetailsPanel.Visible && selectedTaskId == taskId)
            {
                SaveTaskDetails();
            }

            bool deleted = taskManager.DeleteTask(todoData, taskId);

            if (!deleted)
                return;

            dataGridView1.Rows.RemoveAt(rowIndex);

            if (selectedTaskId == taskId)
            {
                taskDetailsPanel.Visible = false;
                selectedTaskId = null;

                Text = "TODO";
            }

            SaveData();
        }

        private void RenameTask_Click(Object? sender, EventArgs e)
        {
            string? taskId = selectedTaskMenuId;

            selectedTaskMenuId = null;

            if (string.IsNullOrEmpty(taskId))
                return;

            if (taskDetailsPanel.Visible && selectedTaskId == taskId)
            {
                BeginTaskDetailsNameEdit();
                return;
            }

            BeginTaksNameEdit(taskId);
        }

        private void AddTaskToGrid(TaskItem task, bool editName)
        {
            todoData.Tasks.Add(task);

            int rowIndex = -1;

            isLoadingData = true;

            try
            {
                rowIndex = dataGridView1.Rows.Add();

                DataGridViewRow row = dataGridView1.Rows[rowIndex];

                row.Tag = task.Id;
                row.Cells["TaskColumn"].Value = task.Name;

                foreach (DataGridViewColumn column in dataGridView1.Columns)
                {
                    if (!dateManager.TryGetDateFromColumnName(
                        column.Name, out DateTime date))
                    {
                        continue;
                    }

                    DataGridViewCell dateCell;

                    if (task.Type == TaskType.Checkbox)
                    {
                        ThemedCheckBoxCell checkCell =
                            new ThemedCheckBoxCell(activeTheme);

                        checkCell.TrueValue = true;
                        checkCell.FalseValue = false;
                        checkCell.Value = false;

                        dateCell = checkCell;
                    }
                    else
                    {
                        DataGridViewTextBoxCell valueCell =
                            new DataGridViewTextBoxCell();

                        valueCell.Value = 0m;

                        valueCell.Style.Alignment =
                            DataGridViewContentAlignment.MiddleCenter;

                        dateCell = valueCell;
                    }

                    

                    row.Cells[column.Index] = dateCell;
                }
            }
            finally
            {
                isLoadingData = false;
            }

            SaveData();

            if (editName)
            {
                BeginTaksNameEdit(task.Id);
            }
            else if (rowIndex >= 0)
            {
                dataGridView1.CurrentCell =
                    dataGridView1.Rows[rowIndex].Cells["TaskColumn"];
            }
        }

        private void ConfigureVersionDisplay()
        {
            versionStatusStrip.Dock = DockStyle.Bottom;

            versionStatusStrip.SizingGrip = false;

            versionStatusStrip.BackColor = SystemColors.Control;
            versionStatusStrip.ForeColor = SystemColors.GrayText;

            versionStatusLabel.Text = $"v{AppInfo.Version}";
            versionStatusLabel.ForeColor = SystemColors.GrayText;

            versionStatusLabel.Spring = true;
            versionStatusLabel.TextAlign = ContentAlignment.MiddleLeft;

            versionStatusStrip.Items.Add(versionStatusLabel);

            Controls.Add(versionStatusStrip);

            versionStatusStrip.BringToFront();
        }

        private void FinishTaskEditing(bool clearSelection)
        {
            if (dataGridView1.IsDisposed ||
        !dataGridView1.IsHandleCreated)
            {
                return;
            }

            // Finish editing and commit the value.
            if (dataGridView1.IsCurrentCellInEditMode)
            {
                bool editCommitted = dataGridView1.EndEdit();

                // Keep the cell active if validation failed.
                if (!editCommitted)
                    return;
            }

            // Clear the visual selection without removing
            // the DataGridView's current cell.
            if (clearSelection)
            {
                dataGridView1.ClearSelection();
            }
        }

        private void DataGridView1_CellValidating(
    object? sender,
    DataGridViewCellValidatingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (!dateManager.IsDateColumn(
                dataGridView1.Columns[e.ColumnIndex].Name))
                return;

            string? taskId =
                dataGridView1.Rows[e.RowIndex].Tag as string;

            if (string.IsNullOrEmpty(taskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, taskId);

            if (task?.Type != TaskType.Value)
                return;

            string input =
                dataGridView1.EditingControl is TextBox textBox
                    ? textBox.Text
                    : Convert.ToString(
                        e.FormattedValue,
                        CultureInfo.CurrentCulture) ?? "";

            if (!TryParseDailyValue(input, task.Unit, out decimal value)
                || value < 0)
            {
                e.Cancel = true;

                dataGridView1.Rows[e.RowIndex]
                    .Cells[e.ColumnIndex].ErrorText =
                    "Enter a valid non-negative number. Use 0 for an inactive day.";

                return;
            }

            dataGridView1.Rows[e.RowIndex]
                .Cells[e.ColumnIndex].ErrorText = "";
        }

        private void DataGridView1_CellFormatting(
    object? sender,
    DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (!dateManager.IsDateColumn(
                dataGridView1.Columns[e.ColumnIndex].Name))
                return;

            DataGridViewCell cell =
                dataGridView1.Rows[e.RowIndex].Cells[e.ColumnIndex];

            if (cell is not DataGridViewTextBoxCell)
                return;

            // Don't put the unit inside the active editing textbox.
            if (dataGridView1.IsCurrentCellInEditMode &&
                dataGridView1.CurrentCell?.RowIndex == e.RowIndex &&
                dataGridView1.CurrentCell?.ColumnIndex == e.ColumnIndex)
            {
                return;
            }

            string? taskId =
                dataGridView1.Rows[e.RowIndex].Tag as string;

            if (string.IsNullOrEmpty(taskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, taskId);

            if (task?.Type != TaskType.Value)
                return;

            if (TryParseDailyValue(
                Convert.ToString(
                    e.Value,
                    CultureInfo.CurrentCulture) ?? "",
                task.Unit,
                out decimal value))
            {
                e.Value =
                    value.ToString("0.##", CultureInfo.CurrentCulture)
                    + " " + task.Unit;

                e.FormattingApplied = true;
            }
        }

        private void OutsideControl_MouaseDown(object? sender, MouseEventArgs e)
        {
            FinishTaskEditing(true);
        }

        private void RegisterOutsideClickHandlers(Control parent)
        {
            parent.MouseDown -= OutsideControl_MouaseDown;
            parent.MouseDown += OutsideControl_MouaseDown;

            foreach (Control child in parent.Controls)
            {
                if (child == dataGridView1)
                    continue;

                RegisterOutsideClickHandlers(child);
            }
        }

        private void DataGridView1_CellParsing(
    object? sender,
    DataGridViewCellParsingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (!dateManager.IsDateColumn(
                dataGridView1.Columns[e.ColumnIndex].Name))
                return;

            string? taskId =
                dataGridView1.Rows[e.RowIndex].Tag as string;

            if (string.IsNullOrEmpty(taskId))
                return;

            TaskItem? task =
                taskManager.FindTask(todoData, taskId);

            if (task?.Type != TaskType.Value)
                return;

            string input =
                Convert.ToString(
                    e.Value,
                    CultureInfo.CurrentCulture) ?? "";

            if (TryParseDailyValue(input, task.Unit, out decimal value)
                && value >= 0)
            {
                e.Value = value;
                e.ParsingApplied = true;
            }
        }

        private void DataGridView1_MouseDown(object? sender, MouseEventArgs e)
        {
            DataGridView.HitTestInfo hit = dataGridView1.HitTest(e.X, e.Y);

            if (hit.RowIndex < 0 || hit.ColumnIndex < 0)
            {
                FinishTaskEditing(true);
            }
        }

        private int FindTaskRowIndex(string taskId)
        {
            for (int i = 0; i < dataGridView1.Rows.Count; i++)
            {
                DataGridViewRow row = dataGridView1.Rows[i];

                if (row.Tag is string rowTaskId && rowTaskId == taskId)
                {
                    return i;
                }
            }
            return -1;
        }

        private void BtnCompactMode_Click(object? sender, EventArgs e)
        {
            if (isCompactModeActive || dataLoadFailed)
                return;

            // Finish any active edit before copying the grid state into the model.
            if (dataGridView1.IsCurrentCellInEditMode &&
                !dataGridView1.EndEdit())
            {
                return;
            }

            // Save details before leaving the full view.
            if (taskDetailsPanel.Visible)
            {
                SaveTaskDetails();
                taskDetailsPanel.Visible = false;
                selectedTaskId = null;
                Text = "TODO";
            }

            if (dataGridView1.IsCurrentCellInEditMode &&
                !dataGridView1.EndEdit())
            {
                return;
            }

            // The main grid currently feeds SaveData(), so flush it once before
            // the compact window starts editing the shared task model directly.
            SaveData();

            DateTime today = DateTime.Today;
            string todayKey = dateManager.GetDateKey(today);

            try
            {
                todoData.settings ??= new AppSettings();

                Rectangle compactBounds = GetCompactWindowBounds();

                compactModeForm = new CompactModeForm(
                    todoData.Tasks,
                    today,
                    todayKey,
                    activeTheme,
                    SaveCompactModeData,
                    compactBounds,
                    todoData.settings.CompactWindowTopMost,
                    SaveCompactWindowPreferences);

                compactModeForm.FormClosed += CompactModeForm_FormClosed;
                isCompactModeActive = true;

                compactModeForm.Show();
                Hide();
            }
            catch (Exception ex)
            {
                isCompactModeActive = false;

                if (compactModeForm != null)
                {
                    compactModeForm.Dispose();
                    compactModeForm = null;
                }

                Show();

                MessageBox.Show(
                    "Could not open Compact Mode:\n" + ex.Message,
                    "Compact Mode Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private Rectangle GetCompactWindowBounds()
        {
            todoData.settings ??= new AppSettings();
            AppSettings settings = todoData.settings;

            int width = Math.Max(300, settings.CompactWindowWidth);
            int height = Math.Max(190, settings.CompactWindowHeight);

            // First launch: use the same bottom-right placement as the original compact window.
            if (!settings.HasCompactWindowPlacement)
            {
                Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;

                int defaultX = Math.Max(
                    workingArea.Left,
                    workingArea.Right - width - 16);

                int defaultY = Math.Max(
                    workingArea.Top,
                    workingArea.Bottom - height - 16);

                return new Rectangle(defaultX, defaultY, width, height);
            }

            Rectangle savedBounds = new Rectangle(
                settings.CompactWindowX,
                settings.CompactWindowY,
                width,
                height);

            // If the saved monitor is no longer connected, fall back to the current monitor.
            Screen? targetScreen = Screen.AllScreens.FirstOrDefault(
                screen => screen.WorkingArea.IntersectsWith(savedBounds));

            Rectangle targetArea =
                (targetScreen ?? Screen.FromPoint(Cursor.Position)).WorkingArea;

            // Keep the entire window reachable if screen resolution or monitor layout changed.
            width = Math.Min(width, targetArea.Width);
            height = Math.Min(height, targetArea.Height);

            int x = Math.Clamp(
                settings.CompactWindowX,
                targetArea.Left,
                Math.Max(targetArea.Left, targetArea.Right - width));

            int y = Math.Clamp(
                settings.CompactWindowY,
                targetArea.Top,
                Math.Max(targetArea.Top, targetArea.Bottom - height));

            return new Rectangle(x, y, width, height);
        }

        private bool SaveCompactWindowPreferences(
            Rectangle bounds,
            bool isPinned)
        {
            if (dataLoadFailed)
                return false;

            try
            {
                todoData.settings ??= new AppSettings();
                AppSettings settings = todoData.settings;

                // Keep the previous in-memory preferences so a failed save can be rolled back.
                bool previousHasPlacement = settings.HasCompactWindowPlacement;
                int previousX = settings.CompactWindowX;
                int previousY = settings.CompactWindowY;
                int previousWidth = settings.CompactWindowWidth;
                int previousHeight = settings.CompactWindowHeight;
                bool previousTopMost = settings.CompactWindowTopMost;

                settings.HasCompactWindowPlacement = true;
                settings.CompactWindowX = bounds.X;
                settings.CompactWindowY = bounds.Y;
                settings.CompactWindowWidth = Math.Max(300, bounds.Width);
                settings.CompactWindowHeight = Math.Max(190, bounds.Height);
                settings.CompactWindowTopMost = isPinned;

                try
                {
                    // This save includes both the task edits and the compact-window preferences.
                    saveManager.Save(todoData);
                    return true;
                }
                catch
                {
                    settings.HasCompactWindowPlacement = previousHasPlacement;
                    settings.CompactWindowX = previousX;
                    settings.CompactWindowY = previousY;
                    settings.CompactWindowWidth = previousWidth;
                    settings.CompactWindowHeight = previousHeight;
                    settings.CompactWindowTopMost = previousTopMost;
                    throw;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not save Compact Mode preferences:\n" + ex.Message,
                    "Settings Save Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        }

        private bool SaveCompactModeData()
        {
            if (dataLoadFailed)
                return false;

            try
            {
                // CompactModeForm changes the shared TODO model directly.
                // Do not call SaveData() here because the full grid is hidden
                // and would overwrite those newer values.
                saveManager.Save(todoData);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not save the compact task changes:\n" + ex.Message,
                    "Save Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        }

        private void CompactModeForm_FormClosed(
            object? sender,
            FormClosedEventArgs e)
        {
            bool returnToFullMode =
                compactModeForm?.ReturnToFullMode == true;

            compactModeForm = null;

            if (!returnToFullMode)
            {
                // Closing the compact window exits the application.
                // Form1_FormClosing skips the stale hidden grid save.
                Close();
                return;
            }

            isCompactModeActive = false;

            // Reload the grid from the shared model so compact-mode edits
            // are visible immediately in the full application.
            BuildGridFromData();
            ApplyGridTheme(activeTheme);

            Show();

            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;

            Activate();
            BringToFront();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void Form1_FormClosing(
    object? sender, FormClosingEventArgs e)
        {
            // In Compact Mode, the mini-window has already saved directly
            // from todoData. Saving the hidden grid here would overwrite it.
            if (isCompactModeActive)
                return;

            if (dataLoadFailed)
                return;

            if (taskDetailsPanel.Visible)
            {
                SaveTaskDetails();
            }

            if (dataGridView1.IsCurrentCellInEditMode)
            {
                if(!dataGridView1.EndEdit())
                {
                    e.Cancel = true;

                    MessageBox.Show(
                        "The current value is invalid. " +
                        "Please correct it or press Escape to discard the edit.",
                        "Invalid Value",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }
            }

            SaveData();
        }

        private bool TryParseDailyValue(string input, out decimal value)
        {
            return TryParseDailyValue(input, null, out value);
        }

        private bool TryParseDailyValue(
            string input,
            string? unit,
            out decimal value)
        {
            value = 0;

            input = input.Trim();

            // Remove the unit suffix if it is present.
            // Examples: "5 km" becomes "5".
            if (!string.IsNullOrWhiteSpace(unit) &&
                input.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
            {
                input = input.Substring(
                    0, input.Length - unit.Length).Trim();
            }

            if (string.IsNullOrWhiteSpace(input))
                return false;

            NumberStyles styles =
                NumberStyles.AllowLeadingWhite |
                NumberStyles.AllowTrailingWhite |
                NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint;

            // First use the user's regional decimal separator.
            if (decimal.TryParse(
                input, styles,
                CultureInfo.CurrentCulture, out value))
            {
                return true;
            }

            // Also accept invariant decimal notation.
            return decimal.TryParse(
                input, styles,
                CultureInfo.InvariantCulture, out value);
        }

    }
}
