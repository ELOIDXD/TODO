using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;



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

        private Label taskDescriptionLabel = new Label();

        private TextBox taskDescriptionTextBox = new TextBox();

        private string? selectedTaskId = null;

        private bool allowTaskNameEdit = false;

        private readonly TaskManager taskManager = new TaskManager();

        private readonly DateManager dateManager = new DateManager();

        private readonly StatisticsManager statisticsmanager;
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
        public Form1()
        {
            InitializeComponent();

            statisticsmanager = new StatisticsManager(dateManager);

            ConfigureVersionDisplay();

            btnAddDay.Visible = false;
            btnAddDay.Enabled = false;

            ConfigureGrid();

            LoadData();

            BuildGridFromData();

            ConfigureTaskDetailsView();

            RegisterOutsideClickHandlers(this);

            btnAddTask.Click += btnAddTask_Click;

            dataGridView1.CellContentClick += DataGridView1_CellContentClick;

            dataGridView1.CellValueChanged += DataGridView1_CellValueChanged;

            dataGridView1.CellEndEdit += DataGridView1_CellEndEdit;

            dataGridView1.CellBeginEdit += DataGridView1_CellBeginEdit;

            dataGridView1.EditingControlShowing += DataGridView1_EdittingControlShowing;

            dataGridView1.MouseDown += DataGridView1_MouseDown;

            dataGridView1.CurrentCellDirtyStateChanged += DataGridView1_CurrentCellDirtyStateChanged;

            dataGridView1.CellClick += DataGridView1_CellClick;

            FormClosing += Form1_FormClosing;

            taskOptionsMenu.Items.Clear();

            taskOptionsMenu.Items.Add("Rename Task", null, RenameTask_Click);

            taskOptionsMenu.Items.Add("Delete Task", null, DeleteTask_Click);
        }

        public void ConfigureGrid()
        {
            dataGridView1.Columns.Clear();

            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;

            dataGridView1.RowHeadersVisible = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            DataGridViewTextBoxColumn taskColumn =
                new DataGridViewTextBoxColumn();

            taskColumn.Name = "TaskColumn";

            taskColumn.HeaderText = "Task";

            taskColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            taskColumn.MinimumWidth = 180;

            dataGridView1.Columns.Add(taskColumn);

            

            DataGridViewButtonColumn optionsColumn = new DataGridViewButtonColumn();

            optionsColumn.Name = "OptionsColumn";
            optionsColumn.HeaderText = "";
            optionsColumn.Text = "...";
            optionsColumn.UseColumnTextForButtonValue = true;
            optionsColumn.Width = 45;
            optionsColumn.SortMode = DataGridViewColumnSortMode.NotSortable;

            
            // Options column.
            DataGridViewButtonColumn OptionsColumn =
                new DataGridViewButtonColumn();

            optionsColumn.Name = "OptionsColumn";
            optionsColumn.HeaderText = "";
            optionsColumn.Text = "...";
            optionsColumn.UseColumnTextForButtonValue = true;
            optionsColumn.Width = 45;
            optionsColumn.SortMode =
                DataGridViewColumnSortMode.NotSortable;

            dataGridView1.Columns.Add(optionsColumn);

        }

        private void DataGridView1_CellBeginEdit(object? sender, DataGridViewCellCancelEventArgs e)
        {
            if (dataGridView1.Columns[e.ColumnIndex].Name == "TaskColumn" && !allowTaskNameEdit)
            {
                e.Cancel = true;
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
                task.Description ??= "";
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
                for (int i = dataGridView1.Columns.Count -1; i >= 0; i--)
                {
                    if (dateManager.IsDateColumn(
                        dataGridView1.Columns[i].Name))
                    {
                        dataGridView1.Columns.RemoveAt(i);
                    }
                }

                DateTime today = DateTime.Today;

                foreach (DateTime date in dateManager.GetVisibleDates(today))
                {
                    AddDayColumn(date, today);
                }

                foreach (TaskItem task in todoData.Tasks)
                {
                    int rowindex = dataGridView1.Rows.Add();

                    DataGridViewRow row = dataGridView1.Rows[rowindex];

                    row.Tag = task.Id;
                    row.Cells["TaskColumn"].Value = task.Name;

                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        if (column is DataGridViewCheckBoxColumn && dateManager.TryGetDateFromColumnName(
                            column.Name, out DateTime date))
                        {
                            string datakey = dateManager.GetDateKey(date);

                            bool completed = false;

                            if(task.CompletedDays != null)
                            {
                                task.CompletedDays.TryGetValue(datakey, out completed);
                            }

                            row.Cells[column.Index].Value = completed;
                        }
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
            DataGridViewCheckBoxColumn dayColumn =
                new DataGridViewCheckBoxColumn();

            dayColumn.Name = dateManager.GetColumnName(date);
            dayColumn.HeaderText = dateManager.GetHeaderText(date);
            dayColumn.Width = 80;

            dayColumn.ReadOnly =
                !dateManager.IsEditable(date, today);

            dayColumn.TrueValue = true;
            dayColumn.FalseValue = false;

            int optionsIndex =
                dataGridView1.Columns["OptionsColumn"].Index;

            dataGridView1.Columns.Insert(optionsIndex, dayColumn);
        }

        private void btnAddTask_Click(object? sender, EventArgs e)
        {
            TaskItem newTask = taskManager.CreateTask();

            todoData.Tasks.Add(newTask);

            int rowIndex;

            isLoadingData = true;

            try
            {
                rowIndex = dataGridView1.Rows.Add();

                DataGridViewRow newRow = dataGridView1.Rows[rowIndex];

                newRow.Tag = newTask.Id;

                newRow.Cells["TaskColumn"].Value = newTask.Name;

                foreach (DataGridViewColumn column in dataGridView1.Columns)
                {
                    if (column is DataGridViewCheckBoxColumn)
                    {
                        newRow.Cells[column.Index].Value = false;
                    }
                }
            }
            finally
            {
                isLoadingData = false;
            }

            SaveData();

            BeginTaksNameEdit(newTask.Id);
        }

        private void DataGridView1_EdittingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if(e.Control is TextBox textBox)
            {
                textBox.KeyDown -= TaskNameTextBox_keyDown;
                textBox.KeyDown += TaskNameTextBox_keyDown;
            }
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

            SaveData();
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

            Button backButton = new Button();

            backButton.Text = "← Back to Tasks";
            backButton.AutoSize = true;
            backButton.Location = new Point(20, 20);
            backButton.Click += BtnBackToTask_Click;

            taskDetailsOptionsButton.Text = "...";
            taskDetailsOptionsButton.Size = new Size(45, 30);
            taskDetailsOptionsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            taskDetailsOptionsButton.Click +=
                 TaskDetailsOptionsButton_Click;

            taskDetailstitle.AutoSize = true;
            taskDetailstitle.Font = new Font("Segoe UI", 18, FontStyle.Bold);

            taskDetailstitle.Location = new Point(20, 75);
            //

            taskDescriptionTextBox.Font =
                new Font("Segoe UI", 18, FontStyle.Bold);

            taskDetailsNameEditor.Location = new Point(20, 75);
            taskDetailsNameEditor.Width = 450;
            taskDetailsNameEditor.Visible = false;

            taskDetailsNameEditor.KeyDown +=
                TaskDetailsNameEditor_KeyDown;

            taskDetailsNameEditor.Leave +=
                TaskDetailsNameEditor_Leave;

            //

            taskStartDateLabel.AutoSize = true;
            taskStartDateLabel.Location = new Point(20, 130);
            taskStartDateLabel.Font =
                new Font("Segoe UI", 10, FontStyle.Regular);

            //

            taskDescriptionLabel.Text = "Description";
            taskDescriptionLabel.AutoSize = true;
            taskDescriptionLabel.Location = new Point(20, 180);
            taskDescriptionLabel.Font =
                new Font("Segoe UI", 11, FontStyle.Bold);

            //

            taskDescriptionTextBox.Location = new Point(20, 210);
            taskDescriptionTextBox.Size = new Size(600, 180);
            taskDescriptionTextBox.Multiline = true;
            taskDescriptionTextBox.ScrollBars = ScrollBars.Vertical;
            taskDescriptionTextBox.Anchor =
                AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            taskDescriptionTextBox.Leave +=
                TaskDescriptionTextBox_Leave;

            //

            taskStatsHeadingLabel.Text = "Completion history";
            taskStatsHeadingLabel.AutoSize = true;
            taskStatsHeadingLabel.Location = new Point(20, 240);
            taskStatsHeadingLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);

            taskStatsCountLabel.AutoSize = true;
            taskStatsCountLabel.Location = new Point(20, 450);
            taskStatsCountLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);

            taskStatsRateLabel.AutoSize = true;
            taskStatsRateLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            taskStatsRateLabel.Location = new Point(520, 450);
            taskStatsRateLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);

            taskStatsBarPanel.Location = new Point(20, 485);
            taskStatsBarPanel.Size = new Size(600, 20);
            taskStatsBarPanel.BackColor = SystemColors.ControlLight;
            taskStatsBarPanel.BorderStyle = BorderStyle.FixedSingle;

            taskStatsCompletedSegment.BackColor = Color.SeaGreen;

            taskStatsMissedSegment.BackColor = Color.Gray;

            taskStatsBarPanel.Controls.Add(taskStatsCompletedSegment);
            taskStatsBarPanel.Controls.Add(taskStatsMissedSegment);

            taskStatsCompletedLegend.AutoSize = true;
            taskStatsCompletedLegend.Location = new Point(20, 515);
            taskStatsCompletedLegend.ForeColor = Color.SeaGreen;

            taskStatsMissedLegend.AutoSize = true;
            taskStatsMissedLegend.Location = new Point(200, 515);
            taskStatsMissedLegend.ForeColor = Color.Gray;

            taskStatsMessageLabel.AutoSize = true;
            taskStatsMessageLabel.Location = new Point(20, 545);
            taskStatsMessageLabel.ForeColor = SystemColors.GrayText;

            //

            taskDetailsPanel.SizeChanged += (s, e) =>
            {
                taskDetailsOptionsButton.Left =
                    taskDetailsPanel.ClientSize.Width -
                    taskDetailsOptionsButton.Width - 20;

                taskDescriptionTextBox.Width =
                    Math.Max(200, taskDetailsPanel.ClientSize.Width - 40);

                taskStatsBarPanel.Width =
                    Math.Max(100, taskDetailsPanel.ClientSize.Width - 40);

                RefreshTaskStatisticsBar();
            };

            taskDetailsPanel.Controls.Add(backButton);
            taskDetailsPanel.Controls.Add(taskDetailsOptionsButton);
            taskDetailsPanel.Controls.Add(taskDetailstitle);
            taskDetailsPanel.Controls.Add(taskDetailsNameEditor);
            taskDetailsPanel.Controls.Add(taskStartDateLabel);
            taskDetailsPanel.Controls.Add(taskDescriptionLabel);
            taskDetailsPanel.Controls.Add(taskDescriptionTextBox);

            taskDetailsPanel.Controls.Add(taskStatsHeadingLabel);
            taskDetailsPanel.Controls.Add(taskStatsCountLabel);
            taskDetailsPanel.Controls.Add(taskStatsRateLabel);
            taskDetailsPanel.Controls.Add(taskStatsBarPanel);
            taskDetailsPanel.Controls.Add(taskStatsCompletedLegend);
            taskDetailsPanel.Controls.Add(taskStatsMissedLegend);
            taskDetailsPanel.Controls.Add(taskStatsMessageLabel);

            Controls.Add(taskDetailsPanel);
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

            RefreshTaskStatisticsBar();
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

            // Display the task name.
            taskDetailstitle.Text = task.Name;
            taskDetailstitle.Visible = true;
            taskDetailsNameEditor.Visible = false;

            // Display its creation date.
            taskStartDateLabel.Text = task.StartDate.HasValue
                ? "Start date: " + task.StartDate.Value.ToString("D")
                : "Start date: Not recorded";

            // Display its description.
            taskDescriptionTextBox.Text = task.Description ?? "";
            TaskStatistics statistics =
                statisticsmanager.GetTaskStatistics(
                    task,
                    DateTime.Today);
            UpdateTaskStatistics(statistics);

            taskDetailsPanel.Visible = true;
            taskDetailsPanel.BringToFront();
        }

        private void BtnBackToTask_Click(object? sender, EventArgs e)
        {
            SaveTaskDetails();

            taskDetailsPanel.Visible = false;
            selectedTaskId = null;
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

                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        if (column is DataGridViewCheckBoxColumn &&
                            dateManager.TryGetDateFromColumnName(
                                column.Name, out DateTime date))
                        {
                            string dateKey =
                                dateManager.GetDateKey(date);

                            object? cellValue = row.Cells[column.Index].Value;

                            bool completed = cellValue != null &&
                                             Convert.ToBoolean(cellValue);

                            // Update this date without deleting older records.
                            task.CompletedDays[dateKey] = completed;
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

            // Only save checkbox changes here.
            if (dataGridView1.Columns[e.ColumnIndex]
                is DataGridViewCheckBoxColumn)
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
            if (dataGridView1.IsCurrentCellInEditMode)
            {
                dataGridView1.EndEdit();
            }

            if (clearSelection)
            {
                dataGridView1.CurrentCell = null;
                dataGridView1.ClearSelection();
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

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void Form1_FormClosing(
    object? sender, FormClosingEventArgs e)
        {
            if (dataLoadFailed)
                return;

            if (taskDetailsPanel.Visible)
            {
                SaveTaskDetails();
            }

            dataGridView1.EndEdit();

            SaveData();
        }

    }
}
