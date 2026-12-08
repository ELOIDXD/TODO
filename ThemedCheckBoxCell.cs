using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TODO
{
    /// <summary>
    /// A boolean DataGridView checkbox cell with an appearance that follows
    /// the application's current light or dark theme.
    /// </summary>
    internal sealed class ThemedCheckBoxCell : DataGridViewCheckBoxCell
    {
        public ThemePalette Palette { get; set; } = ThemePalette.Light;

        public ThemedCheckBoxCell()
        {
            TrueValue = true;
            FalseValue = false;
            ThreeState = false;
            FlatStyle = FlatStyle.Flat;
        }

        public ThemedCheckBoxCell(ThemePalette palette) : this()
        {
            Palette = palette ?? ThemePalette.Light;
        }

        public override object Clone()
        {
            ThemedCheckBoxCell clone =
                (ThemedCheckBoxCell)base.Clone();

            clone.Palette = Palette;

            return clone;
        }

        protected override void Paint(
            Graphics graphics,
            Rectangle clipBounds,
            Rectangle cellBounds,
            int rowIndex,
            DataGridViewElementStates cellState,
            object value,
            object formattedValue,
            string errorText,
            DataGridViewCellStyle cellStyle,
            DataGridViewAdvancedBorderStyle advancedBorderStyle,
            DataGridViewPaintParts paintParts)
        {
            // Let DataGridView draw the cell background, borders, focus,
            // and error icon. We replace only the native checkbox glyph.
            DataGridViewPaintParts basePaintParts =
                paintParts & ~DataGridViewPaintParts.ContentForeground;

            base.Paint(
                graphics,
                clipBounds,
                cellBounds,
                rowIndex,
                cellState,
                value,
                formattedValue,
                errorText,
                cellStyle,
                advancedBorderStyle,
                basePaintParts);

            if ((paintParts & DataGridViewPaintParts.ContentForeground) == 0)
                return;

            bool isChecked = formattedValue switch
            {
                bool booleanValue => booleanValue,
                CheckState checkState => checkState == CheckState.Checked,
                _ => false
            };

            bool isReadOnly =
                ReadOnly ||
                (DataGridView != null && !DataGridView.Enabled);

            bool isSelected =
                (cellState & DataGridViewElementStates.Selected) != 0;

            Color cellBackground =
                isSelected
                    ? cellStyle.SelectionBackColor
                    : cellStyle.BackColor;

            Color fillColor;
            Color borderColor;

            if (isChecked)
            {
                fillColor = Palette.Accent;

                if (isReadOnly)
                {
                    fillColor = Blend(
                        Palette.Accent,
                        cellBackground,
                        0.62f);
                }

                borderColor = fillColor;
            }
            else
            {
                fillColor = isSelected
                    ? cellBackground
                    : Palette.InputBackground;

                if (isReadOnly)
                {
                    fillColor = Blend(
                        fillColor,
                        cellBackground,
                        0.45f);
                }

                borderColor =
                    isReadOnly
                        ? Palette.Inactive
                        : Palette.Border;
            }

            const int preferredSize = 17;

            int boxSize = Math.Min(
                preferredSize,
                Math.Min(cellBounds.Width - 8, cellBounds.Height - 8));

            if (boxSize < 10)
                return;

            Rectangle boxBounds = new Rectangle(
                cellBounds.Left + (cellBounds.Width - boxSize) / 2,
                cellBounds.Top + (cellBounds.Height - boxSize) / 2,
                boxSize,
                boxSize);

            GraphicsState state = graphics.Save();

            try
            {
                graphics.SetClip(clipBounds);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using GraphicsPath boxPath =
                    CreateRoundedRectangle(boxBounds, 4);

                using (SolidBrush fillBrush =
                    new SolidBrush(fillColor))
                using (Pen borderPen =
                    new Pen(borderColor, 1.15f))
                {
                    graphics.FillPath(fillBrush, boxPath);
                    graphics.DrawPath(borderPen, boxPath);
                }

                if (isChecked)
                {
                    Color checkColor =
                        GetCheckmarkColor(fillColor);

                    using Pen checkPen =
                        new Pen(checkColor, 2.0f)
                        {
                            StartCap = LineCap.Round,
                            EndCap = LineCap.Round,
                            LineJoin = LineJoin.Round
                        };

                    PointF[] checkPoints =
                    {
                        new PointF(
                            boxBounds.Left + boxSize * 0.24f,
                            boxBounds.Top + boxSize * 0.52f),

                        new PointF(
                            boxBounds.Left + boxSize * 0.43f,
                            boxBounds.Top + boxSize * 0.70f),

                        new PointF(
                            boxBounds.Left + boxSize * 0.77f,
                            boxBounds.Top + boxSize * 0.32f)
                    };

                    graphics.DrawLines(checkPen, checkPoints);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private static GraphicsPath CreateRoundedRectangle(
            Rectangle bounds,
            int radius)
        {
            int diameter = radius * 2;

            GraphicsPath path = new GraphicsPath();

            path.AddArc(
                bounds.Left,
                bounds.Top,
                diameter,
                diameter,
                180,
                90);

            path.AddArc(
                bounds.Right - diameter,
                bounds.Top,
                diameter,
                diameter,
                270,
                90);

            path.AddArc(
                bounds.Right - diameter,
                bounds.Bottom - diameter,
                diameter,
                diameter,
                0,
                90);

            path.AddArc(
                bounds.Left,
                bounds.Bottom - diameter,
                diameter,
                diameter,
                90,
                90);

            path.CloseFigure();

            return path;
        }

        private static Color GetCheckmarkColor(Color fillColor)
        {
            double brightness =
                (0.299 * fillColor.R) +
                (0.587 * fillColor.G) +
                (0.114 * fillColor.B);

            // Use a dark mark on the lighter green used by the dark theme.
            return brightness >= 145
                ? Color.FromArgb(22, 53, 38)
                : Color.White;
        }

        private static Color Blend(
            Color foreground,
            Color background,
            float foregroundAmount)
        {
            foregroundAmount =
                Math.Clamp(foregroundAmount, 0f, 1f);

            float backgroundAmount = 1f - foregroundAmount;

            return Color.FromArgb(
                (int)Math.Round(
                    foreground.R * foregroundAmount +
                    background.R * backgroundAmount),

                (int)Math.Round(
                    foreground.G * foregroundAmount +
                    background.G * backgroundAmount),

                (int)Math.Round(
                    foreground.B * foregroundAmount +
                    background.B * backgroundAmount));
        }
    }
}
