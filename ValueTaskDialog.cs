
using System;
using System.Drawing;
using System.Windows.Forms;

namespace TODO
{
    internal sealed class ValueTaskDialog : Form
    {
        private readonly TextBox nameTextBox = new TextBox();
        private readonly TextBox descriptionTextBox = new TextBox();
        private readonly ComboBox unitComboBox = new ComboBox();

        public string TaskName => nameTextBox.Text.Trim();
        public string Description => descriptionTextBox.Text.Trim();
        public string Unit => unitComboBox.Text.Trim();

        public ValueTaskDialog(ThemePalette palette)
        {
            Text = "Create Value Task";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            ClientSize = new Size(420, 390);
            Font = new Font("Segoe UI", 9);

            // Task name.
            Label nameLabel = new Label
            {
                Text = "Task name",
                Location = new Point(20, 20),
                AutoSize = true
            };

            nameTextBox.Location = new Point(20, 45);
            nameTextBox.Size = new Size(380, 28);
            nameTextBox.Font = new Font("Segoe UI", 10);

            // Description.
            Label descriptionLabel = new Label
            {
                Text = "Description (optional)",
                Location = new Point(20, 85),
                AutoSize = true
            };

            descriptionTextBox.Location = new Point(20, 110);
            descriptionTextBox.Size = new Size(380, 110);
            descriptionTextBox.Multiline = true;
            descriptionTextBox.AcceptsReturn = true;
            descriptionTextBox.ScrollBars = ScrollBars.Vertical;
            descriptionTextBox.Font = new Font("Segoe UI", 10);

            // Unit.
            Label unitLabel = new Label
            {
                Text = "Measurement unit",
                Location = new Point(20, 235),
                AutoSize = true
            };

            unitComboBox.Location = new Point(20, 260);
            unitComboBox.Size = new Size(380, 28);
            unitComboBox.DropDownStyle = ComboBoxStyle.DropDown;
            unitComboBox.Font = new Font("Segoe UI", 10);

            unitComboBox.Items.AddRange(new object[]
            {
                "km",
                "miles",
                "meters",
                "minutes",
                "hours",
                "pages",
                "reps",
                "steps",
                "kg",
                "items"
            });

            // Create button.
            Button createButton = new Button
            {
                Text = "Create Task",
                Location = new Point(210, 330),
                Size = new Size(110, 35),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false
            };

            createButton.FlatAppearance.BorderSize = 0;

            createButton.Click += (sender, e) =>
            {
                if (string.IsNullOrWhiteSpace(TaskName))
                {
                    MessageBox.Show(
                        this,
                        "Please enter a task name.",
                        "Missing Task Name",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    nameTextBox.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(Unit))
                {
                    MessageBox.Show(
                        this,
                        "Please enter a measurement unit.",
                        "Missing Unit",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    unitComboBox.Focus();
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            // Cancel button.
            Button cancelButton = new Button
            {
                Text = "Cancel",
                Location = new Point(330, 330),
                Size = new Size(70, 35),
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false
            };

            Controls.Add(nameLabel);
            Controls.Add(nameTextBox);

            Controls.Add(descriptionLabel);
            Controls.Add(descriptionTextBox);

            Controls.Add(unitLabel);
            Controls.Add(unitComboBox);

            Controls.Add(createButton);
            Controls.Add(cancelButton);

            AcceptButton = createButton;
            CancelButton = cancelButton;

            ApplyDialogTheme(palette, createButton);

            // Apply the native Windows title-bar appearance.
            Shown += (sender, e) =>
                WindowChromeTheme.Apply(this, palette);
        }

        private void ApplyDialogTheme(
            ThemePalette palette,
            Button createButton)
        {
            BackColor = palette.WindowBackground;
            ForeColor = palette.Text;

            // Labels.
            foreach (Control control in Controls)
            {
                if (control is Label label)
                {
                    label.ForeColor = palette.Text;
                    continue;
                }

                if (control is TextBox textBox)
                {
                    textBox.BackColor = palette.InputBackground;
                    textBox.ForeColor = palette.Text;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    continue;
                }

                if (control is ComboBox comboBox)
                {
                    comboBox.BackColor = palette.InputBackground;
                    comboBox.ForeColor = palette.Text;
                    comboBox.FlatStyle = FlatStyle.Flat;
                    continue;
                }

                if (control is Button button)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.UseVisualStyleBackColor = false;

                    if (button == createButton)
                    {
                        button.BackColor = palette.Accent;

                        button.ForeColor =
                            ReferenceEquals(
                                palette, ThemePalette.Dark)
                                ? Color.FromArgb(27, 33, 42)
                                : Color.White;

                        button.FlatAppearance.BorderSize = 0;
                    }
                    else
                    {
                        button.BackColor = palette.SurfaceBackground;
                        button.ForeColor = palette.Text;

                        button.FlatAppearance.BorderSize = 1;
                        button.FlatAppearance.BorderColor = palette.Border;
                        button.FlatAppearance.MouseOverBackColor =
                            palette.MenuHover;
                    }
                }
            }
        }
    }
}
