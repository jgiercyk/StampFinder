using StampFinder.Core;

namespace StampFinder.App;

/// <summary>
/// Picks a topic of the dealer catalogue and reads its stamps, or (given a topic) reads that one
/// again to bring its list up to date. The topics below a category are read when it is opened.
/// Everything runs on the UI thread; the reads are awaited. <see cref="Result"/> is set only when
/// the whole topic was read.
/// </summary>
public partial class CatalogTopicForm : Form
{
    private const string ReadingNode = "Reading...";

    private readonly AppSettings _settings;
    private readonly IPageFetcher _fetcher;
    private readonly string _updatePath;
    private readonly CancellationTokenSource _closing = new();
    private bool _busy;

    public CatalogTopicImport? Result { get; private set; }

    public CatalogTopicForm(AppSettings settings, IPageFetcher fetcher, string? updatePath = null)
    {
        InitializeComponent();
        _settings = settings;
        _fetcher = fetcher;
        _updatePath = updatePath?.Trim() ?? "";
        Theme.StylePrimary(makeButton, Theme.SearchGlyph);
        Theme.StyleSecondary(closeButton);
        hintLabel.ForeColor = statusLabel.ForeColor = Theme.MutedText;
        BackColor = Theme.Surface;

        if (_updatePath.Length > 0)
        {
            Text = "Update from Mystic: " + CatalogTopics.NameOf(settings, _updatePath);
            hintLabel.Text = "Reading this topic from the catalogue again. Numbers the list does not have yet are added; nothing on it is changed or removed.";
            tree.Visible = makeButton.Visible = false;
        }
        else
        {
            foreach (var root in settings.CatalogTopicRoots)
                tree.Nodes.Add(NodeFor(new CatalogTopic(root.Trim(), CatalogTopics.NameOf(settings, root), 0)));
        }
        UpdateButtons();
    }

    private async void CatalogTopicForm_Shown(object sender, EventArgs e)
    {
        if (_updatePath.Length > 0) await ReadTopicAsync(_updatePath);
    }

    /// <summary>A category's node, with a stand-in child so it can be opened; the real ones are read then.</summary>
    private static TreeNode NodeFor(CatalogTopic topic)
    {
        var node = new TreeNode(topic.Count > 0 ? $"{topic.Name} ({topic.Count:N0})" : topic.Name) { Tag = topic };
        node.Nodes.Add(new TreeNode(ReadingNode));
        return node;
    }

    private static bool NotReadYet(TreeNode node) => node.Nodes.Count == 1 && node.Nodes[0].Tag is null;

    private async void tree_BeforeExpand(object sender, TreeViewCancelEventArgs e)
    {
        if (e.Node is not { Tag: CatalogTopic topic } node || !NotReadYet(node)) return;
        try
        {
            var (children, error) = await CatalogTopics.ChildrenAsync(_fetcher, topic.Path, _settings, _closing.Token);
            if (!NotReadYet(node)) return;   // opened twice before the first answer came
            if (error.Length > 0)
            {
                statusLabel.Text = $"The topics under \"{topic.Name}\" could not be read: {error}. Close it and open it to try again.";
                return;
            }
            tree.BeginUpdate();
            node.Nodes.Clear();
            node.Nodes.AddRange(children.Select(NodeFor).ToArray());
            tree.EndUpdate();
            if (children.Count == 0)
            {
                // Nothing to open: the category is itself the topic. Select it, so Make List reads this one and not whatever was selected before.
                tree.SelectedNode = node;
                statusLabel.Text = $"\"{topic.Name}\" is a topic on its own, with no topics below it, so there is nothing to open. It is selected: click Make List to read its {topic.Count:N0} catalogue item(s).";
            }
        }
        catch (OperationCanceledException)
        {
            // The window is closing.
        }
    }

    private void tree_AfterSelect(object sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is CatalogTopic topic && !_busy)
            statusLabel.Text = topic.Count > 0 ? $"{topic.Name}: {topic.Count:N0} catalogue item(s)." : topic.Name;
        UpdateButtons();
    }

    private void tree_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
    {
        // A double click on a topic with nothing below it reads it; on any other it only opens or closes it.
        if (e.Node is { Tag: CatalogTopic, Nodes.Count: 0 } && makeButton.Enabled) makeButton_Click(sender, e);
    }

    private async void makeButton_Click(object sender, EventArgs e)
    {
        if (!_busy && tree.SelectedNode?.Tag is CatalogTopic topic) await ReadTopicAsync(topic.Path);
    }

    /// <summary>Reads the whole topic; closes with the result when every page came, and says why not otherwise.</summary>
    private async Task ReadTopicAsync(string path)
    {
        var name = CatalogTopics.NameOf(_settings, path);
        SetBusy(true, $"Reading \"{name}\"...");
        try
        {
            var progress = new Progress<string>(line => statusLabel.Text = $"\"{name}\": {line}");
            var import = await CatalogTopics.ReadAsync(_fetcher, path, _settings, progress, _closing.Token);
            if (!import.Ok)
            {
                // Honest state: nothing was made or changed, and the window stays to say so.
                BeginInvoke(() => statusLabel.Text = $"\"{name}\" was NOT read: {import.Error}");
                return;
            }
            Result = import;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException)
        {
            // The window is closing.
        }
        finally
        {
            if (!IsDisposed) SetBusy(false);
        }
    }

    private void SetBusy(bool busy, string message = "")
    {
        _busy = busy;
        if (message.Length > 0) statusLabel.Text = message;
        tree.Enabled = !busy;
        UseWaitCursor = busy;
        UpdateButtons();
    }

    private void UpdateButtons() => makeButton.Enabled = !_busy && tree.SelectedNode?.Tag is CatalogTopic;

    private void closeButton_Click(object sender, EventArgs e) => Close();

    private void CatalogTopicForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        _closing.Cancel();
        _closing.Dispose();
    }
}
