
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.ComponentModel;

namespace TODO
{
    internal sealed class ThemeToggleSwitch : Control
    {
        private bool isDarkMode;
        private ThemePalette palette = ThemePalette.Light;
        private bool isHovered;

        public event EventHandler? CheckedChanged;

        [Browsable(false)]
        [DesignerSerializationVisibility(
    DesignerSerializationVisibility.Hidden)]
        public bool IsDarkMode
        {
            get => isDarkMode;

            set
            {
                if (isDarkMode == value)
                    return;

                isDarkMode = value;
                UpdateAccessibleDescription();
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(
    DesignerSerializationVisibility.Hidden)]
        public ThemePalette Palette
        {
            get => palette;

            set
            {
                palette = value ?? ThemePalette.Light;
                BackColor = palette.ToolbarBackground;
                Invalidate();
            }
        }
        public ThemeToggleSwitch()
        {
            Size = new Size(110, 30);

            BackColor = palette.ToolbarBackground;
            Cursor = Cursors.Hand;

            TabStop = true;

            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleName = "Appearance theme";

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            UpdateAccessibleDescription();
        }

        protected override void OnClick(EventArgs e)
        {
            IsDarkMode = !IsDarkMode;

            base.OnClick(e);

            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space ||
                e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                OnClick(EventArgs.Empty);
                return;
            }

            base.OnKeyDown(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            isHovered = true;
            Invalidate();

            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            isHovered = false;
            Invalidate();

            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;

            graphics.SmoothingMode =
                SmoothingMode.AntiAlias;

            Color background = palette.ToolbarBackground;

            Color activeIcon = palette.Accent;
            Color inactiveIcon = palette.SecondaryText;

            Color sunColor =
                isDarkMode ? inactiveIcon : activeIcon;

            Color moonColor =
                isDarkMode ? activeIcon : inactiveIcon;

            // Draw the sun on the left.
            DrawSun(
                graphics,
                13,
                Height / 2,
                sunColor);

            // Draw the switch track.
            Rectangle track = new Rectangle(
                31, 7, 48, 16);

            Color trackColor =
                isDarkMode
                    ? palette.Accent
                    : palette.Border;

            if (isHovered)
            {
                trackColor = isDarkMode
                    ? ControlPaint.Light(palette.Accent)
                    : palette.Inactive;
            }

            using (SolidBrush trackBrush =
                new SolidBrush(trackColor))
            {
                int radius = track.Height / 2;

                graphics.FillEllipse(
                    trackBrush,
                    track.X,
                    track.Y,
                    track.Height,
                    track.Height);

                graphics.FillEllipse(
                    trackBrush,
                    track.Right - track.Height,
                    track.Y,
                    track.Height,
                    track.Height);

                graphics.FillRectangle(
                    trackBrush,
                    track.X + radius,
                    track.Y,
                    track.Width - track.Height,
                    track.Height);
            }

            // Sliding thumb.
            int thumbSize = 12;

            int thumbX = isDarkMode
                ? track.Right - thumbSize - 3
                : track.X + 3;

            Rectangle thumb = new Rectangle(
                thumbX,
                track.Y + 2,
                thumbSize,
                thumbSize);

            using (SolidBrush thumbBrush =
                new SolidBrush(palette.SurfaceBackground))
            using (Pen thumbPen =
                new Pen(palette.Border, 0.8f))
            {
                graphics.FillEllipse(thumbBrush, thumb);
                graphics.DrawEllipse(thumbPen, thumb);
            }

            // Draw the moon on the right.
            DrawMoon(
                graphics,
                96,
                Height / 2,
                moonColor,
                background);

            // Keyboard focus indicator.
            if (Focused)
            {
                Rectangle focusRectangle = new Rectangle(
                    1, 1, Width - 3, Height - 3);

                ControlPaint.DrawFocusRectangle(
                    graphics,
                    focusRectangle,
                    palette.Text,
                    background);
            }
        }

        private void DrawSun(
            Graphics graphics,
            int centerX,
            int centerY,
            Color color)
        {
            using (Pen pen = new Pen(color, 1.5f))
            using (SolidBrush brush = new SolidBrush(color))
            {
                // Sun rays.
                for (int angle = 0; angle < 360; angle += 45)
                {
                    double radians =
                        angle * Math.PI / 180.0;

                    float innerX =
                        centerX + (float)Math.Cos(radians) * 5;

                    float innerY =
                        centerY + (float)Math.Sin(radians) * 5;

                    float outerX =
                        centerX + (float)Math.Cos(radians) * 8;

                    float outerY =
                        centerY + (float)Math.Sin(radians) * 8;

                    graphics.DrawLine(
                        pen,
                        innerX,
                        innerY,
                        outerX,
                        outerY);
                }

                // Sun center.
                graphics.FillEllipse(
                    brush,
                    centerX - 3,
                    centerY - 3,
                    6,
                    6);
            }
        }

        private void DrawMoon(
            Graphics graphics,
            int centerX,
            int centerY,
            Color color,
            Color background)
        {
            using (SolidBrush moonBrush =
                new SolidBrush(color))
            using (SolidBrush cutoutBrush =
                new SolidBrush(background))
            {
                graphics.FillEllipse(
                    moonBrush,
                    centerX - 6,
                    centerY - 7,
                    13,
                    13);

                // Create the crescent shape.
                graphics.FillEllipse(
                    cutoutBrush,
                    centerX - 2,
                    centerY - 10,
                    12,
                    12);
            }
        }

        private void UpdateAccessibleDescription()
        {
            AccessibleDescription =
                isDarkMode
                    ? "Dark mode is active. Activate to switch to light mode."
                    : "Light mode is active. Activate to switch to dark mode.";
        }
    }
}
