using System.Windows.Forms;
using System.Drawing;
using SkiaSharp;

namespace TODO
{
    internal sealed class ThemePalette
    {
        public Color WindowBackground { get; private set; }
        public Color SurfaceBackground { get; private set; }
        public Color ToolbarBackground { get; private set; }
        public Color InputBackground { get; private set; }
        public Color HeaderBackground { get; private set; }
        public Color AlternateRowBackground { get; private set; }
        public Color Border { get; private set; }
        public Color Text { get; private set; }
        public Color SecondaryText { get; private set; }
        public Color Accent { get; private set; }
        public Color SelectionBackground { get; private set; }
        public Color ProgressTrack { get; private set; }
        public Color Inactive { get; private set; }
        public Color Link { get; private set; }
        public Color MenuHover { get; private set; }

        public SKColor ChartBackground { get; private set; }
        public SKColor ChartLabel { get; private set; }
        public SKColor ChartGrid { get; private set; }
        public SKColor ChartAccent { get; private set; }
        public SKColor ChartTooltipBackground { get; private set; }
        public SKColor ChartTooltipText { get; private set; }

        public static ThemePalette Light { get; } =
            new ThemePalette
            {
                WindowBackground = Color.FromArgb(243, 245, 248),
                SurfaceBackground = Color.White,
                ToolbarBackground = Color.FromArgb(232, 237, 243),
                InputBackground = Color.White,
                HeaderBackground = Color.FromArgb(232, 237, 243),
                AlternateRowBackground = Color.FromArgb(248, 250, 252),
                Border = Color.FromArgb(213, 220, 229),
                Text = Color.FromArgb(38, 52, 69),
                SecondaryText = Color.FromArgb(104, 119, 138),
                Accent = Color.FromArgb(39, 139, 92),
                SelectionBackground = Color.FromArgb(220, 235, 250),
                ProgressTrack = Color.FromArgb(225, 229, 235),
                Inactive = Color.FromArgb(170, 177, 187),
                Link = Color.FromArgb(35, 105, 170),
                MenuHover = Color.FromArgb(220, 235, 250),

                ChartBackground = new SKColor(255, 255, 255),
                ChartLabel = new SKColor(104, 119, 138),
                ChartGrid = new SKColor(222, 228, 234),
                ChartAccent = new SKColor(39, 139, 92),
                ChartTooltipBackground = new SKColor(38, 52, 69),
                ChartTooltipText = new SKColor(245, 247, 250)
            };

        public static ThemePalette Dark { get; } =
            new ThemePalette
            {
                WindowBackground = Color.FromArgb(27, 33, 42),
                SurfaceBackground = Color.FromArgb(36, 45, 56),
                ToolbarBackground = Color.FromArgb(43, 53, 66),
                InputBackground = Color.FromArgb(28, 36, 46),
                HeaderBackground = Color.FromArgb(43, 53, 66),
                AlternateRowBackground = Color.FromArgb(31, 40, 50),
                Border = Color.FromArgb(60, 72, 86),
                Text = Color.FromArgb(230, 237, 245),
                SecondaryText = Color.FromArgb(166, 180, 197),
                Accent = Color.FromArgb(98, 201, 146),
                SelectionBackground = Color.FromArgb(51, 73, 65),
                ProgressTrack = Color.FromArgb(57, 69, 83),
                Inactive = Color.FromArgb(91, 106, 122),
                Link = Color.FromArgb(119, 184, 255),
                MenuHover = Color.FromArgb(52, 66, 82),

                ChartBackground = new SKColor(36, 45, 56),
                ChartLabel = new SKColor(166, 180, 197),
                ChartGrid = new SKColor(65, 78, 94),
                ChartAccent = new SKColor(98, 201, 146),
                ChartTooltipBackground = new SKColor(18, 24, 31),
                ChartTooltipText = new SKColor(240, 245, 249)
            };
    }


    internal sealed class ThemeProfessionalColorTable : ProfessionalColorTable
    {
        private readonly ThemePalette palette;

        public ThemeProfessionalColorTable(ThemePalette palette)
        {
            this.palette = palette;
        }

        public override Color ToolStripDropDownBackground =>
            palette.SurfaceBackground;

        public override Color MenuBorder =>
            palette.Border;

        public override Color MenuItemBorder =>
            palette.Border;

        public override Color MenuItemSelected =>
            palette.MenuHover;

        public override Color MenuItemSelectedGradientBegin =>
            palette.MenuHover;

        public override Color MenuItemSelectedGradientEnd =>
            palette.MenuHover;

        public override Color MenuItemPressedGradientBegin =>
            palette.SelectionBackground;

        public override Color MenuItemPressedGradientMiddle =>
            palette.SelectionBackground;

        public override Color MenuItemPressedGradientEnd =>
            palette.SelectionBackground;

        public override Color ImageMarginGradientBegin =>
            palette.SurfaceBackground;

        public override Color ImageMarginGradientMiddle =>
            palette.SurfaceBackground;

        public override Color ImageMarginGradientEnd =>
            palette.SurfaceBackground;
    }

}
