using System.Drawing.Text;
using System.Reflection;

namespace StampFinder.App;

/// <summary>The look of the main window: colours, fonts and the styling applied to its buttons and grids.</summary>
internal static class Theme
{
    public static readonly Color Background = ColorTranslator.FromHtml("#F3F4F6");
    public static readonly Color Surface = Color.White;
    public static readonly Color Border = ColorTranslator.FromHtml("#D1D5DB");
    public static readonly Color GridLine = ColorTranslator.FromHtml("#E5E7EB");
    public static readonly Color Text = ColorTranslator.FromHtml("#111827");
    public static readonly Color MutedText = ColorTranslator.FromHtml("#6B7280");
    public static readonly Color Accent = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color AccentHover = ColorTranslator.FromHtml("#1D4ED8");
    public static readonly Color Hover = ColorTranslator.FromHtml("#EEF2FF");
    public static readonly Color Disabled = ColorTranslator.FromHtml("#E5E7EB");
    public static readonly Color Selection = ColorTranslator.FromHtml("#DBEAFE");
    /// <summary>Row tint for something the user already has (a checklist stamp that is on the custom list).</summary>
    public static readonly Color Owned = ColorTranslator.FromHtml("#DCFCE7");
    public static readonly Color OwnedSelected = ColorTranslator.FromHtml("#BBF7D0");

    public const string SearchGlyph = "\uE721";
    public const string CancelGlyph = "\uE711";
    public const string ClearGlyph = "\uE74D";
    public const string TopicGlyph = "\uE8FD";
    public const string ExportGlyph = "\uE74E";

    private const string TextFontName = "Segoe UI";
    private const string StrongFontName = "Segoe UI Semibold";
    private const string IconFontName = "Segoe MDL2 Assets";
    private const float TextPoints = 9F;
    private const float TitlePoints = 11F;
    private const int GlyphPixels = 16;
    public const int StandardDpi = 96;
    private const int GridRowHeight = 28;
    private const int GridHeaderHeight = 32;
    private static readonly Padding GridCellPadding = new(4, 0, 4, 0);

    public static readonly Font StrongFont = new(StrongFontName, TextPoints);
    public static readonly Font TitleFont = new(StrongFontName, TitlePoints);

    /// <summary>The filled button for the window's main action.</summary>
    public static void StylePrimary(Button button, string glyph)
    {
        Flatten(button, glyph, Color.White);
        button.Font = StrongFont;
        button.ForeColor = Color.White;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentHover;
        button.FlatAppearance.MouseDownBackColor = AccentHover;
        void Paint() => button.BackColor = button.Enabled ? Accent : Disabled;
        button.EnabledChanged += (_, _) => Paint();
        Paint();
    }

    /// <summary>An outlined button for every other action.</summary>
    public static void StyleSecondary(Button button, string glyph = "")
    {
        Flatten(button, glyph, Text);
        button.ForeColor = Text;
        button.BackColor = Surface;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = Hover;
        button.FlatAppearance.MouseDownBackColor = Selection;
    }

    private static void Flatten(Button button, string glyph, Color glyphColor)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.Cursor = Cursors.Hand;
        if (glyph.Length == 0 || Glyph(glyph, glyphColor, button.DeviceDpi) is not { } image) return;
        button.Image = image;
        button.Disposed += (_, _) => image.Dispose();
        button.TextImageRelation = TextImageRelation.ImageBeforeText;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextAlign = ContentAlignment.MiddleCenter;
    }

    /// <summary>A symbol from the Windows icon font as a picture; null when that font is not installed (the button then shows text only).</summary>
    private static Bitmap? Glyph(string glyph, Color color, int dpi)
    {
        var size = GlyphPixels * dpi / StandardDpi;
        using var font = new Font(IconFontName, size, GraphicsUnit.Pixel);
        if (!string.Equals(font.Name, IconFontName, StringComparison.OrdinalIgnoreCase)) return null;

        var image = new Bitmap(size * 3 / 2, size * 3 / 2);
        using var graphics = Graphics.FromImage(image);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        graphics.DrawString(glyph, font, brush, new RectangleF(0, 0, image.Width, image.Height), format);
        return image;
    }

    /// <summary>Flat headers, light row lines, a soft selection colour that leaves row highlights readable.</summary>
    public static void StyleGrid(DataGridView grid)
    {
        grid.EnableHeadersVisualStyles = false;
        grid.BackgroundColor = Surface;
        grid.GridColor = GridLine;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = GridHeaderHeight * grid.DeviceDpi / StandardDpi;
        grid.RowTemplate.Height = GridRowHeight * grid.DeviceDpi / StandardDpi;

        var header = grid.ColumnHeadersDefaultCellStyle;
        header.BackColor = header.SelectionBackColor = Background;
        header.ForeColor = header.SelectionForeColor = Text;
        header.Font = StrongFont;
        header.Padding = GridCellPadding;

        var cell = grid.DefaultCellStyle;
        cell.BackColor = Surface;
        cell.ForeColor = Text;
        cell.SelectionBackColor = Selection;
        cell.SelectionForeColor = Text;
        cell.Padding = GridCellPadding;

        // DoubleBuffered is protected on DataGridView; turning it on stops flicker while rows are refilled.
        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(grid, true);
    }
}
