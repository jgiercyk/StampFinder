namespace StampFinder.App;

/// <summary>
/// Lets a table with a tick-box column tick or untick every highlighted row at once: press
/// Space, or right-click and choose from the menu. Rows are highlighted the usual way (drag,
/// Shift+click for a range, Ctrl+click for single rows). The table's owner applies the change,
/// so it can save once for the whole range instead of once per row.
/// </summary>
internal static class TickRange
{
    private const string TickText = "Tick the {0} highlighted row(s)";
    private const string UntickText = "Untick the {0} highlighted row(s)";

    /// <param name="apply">Sets the tick of the given rows (in table order) to the given value.</param>
    public static void Attach(DataGridView grid, DataGridViewCheckBoxColumn tickColumn, Action<IReadOnlyList<DataGridViewRow>, bool> apply)
    {
        grid.MultiSelect = true;

        IReadOnlyList<DataGridViewRow> Highlighted() =>
            grid.SelectedRows.Cast<DataGridViewRow>().OrderBy(r => r.Index).ToList();
        bool IsTicked(DataGridViewRow row) => row.Cells[tickColumn.Index].Value is true;

        var tick = new ToolStripMenuItem();
        var untick = new ToolStripMenuItem();
        tick.Click += (_, _) => apply(Highlighted(), true);
        untick.Click += (_, _) => apply(Highlighted(), false);
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(new ToolStripItem[] { tick, untick });
        menu.Opening += (_, e) =>
        {
            var rows = Highlighted();
            if (rows.Count == 0 || !grid.Enabled)
            {
                e.Cancel = true;
                return;
            }
            tick.Text = string.Format(TickText, rows.Count);
            untick.Text = string.Format(UntickText, rows.Count);
            tick.Enabled = rows.Any(r => !IsTicked(r));
            untick.Enabled = rows.Any(IsTicked);
        };
        grid.ContextMenuStrip = menu;
        grid.Disposed += (_, _) => menu.Dispose();

        // Space: tick them all, or untick them all when every one is already ticked.
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Space || e.Modifiers != Keys.None) return;
            var rows = Highlighted();
            if (rows.Count == 0) return;
            e.Handled = e.SuppressKeyPress = true;   // or the current tick box would toggle a second time
            apply(rows, rows.Any(r => !IsTicked(r)));
        };
    }
}
