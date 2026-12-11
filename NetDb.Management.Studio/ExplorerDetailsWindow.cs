namespace NetDb.Management.Studio;

/// <summary>
/// Displays the children of the selected Object Explorer node.
/// </summary>
internal sealed class ExplorerDetailsWindow : Form
{
    #region Private Member Declarations
    private readonly TreeView _tree;
    private readonly ListView _items = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false
    };
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new instance of the <see cref="ExplorerDetailsWindow"/> class.
    /// </summary>
    /// <param name="tree">The Object Explorer tree.</param>
    public ExplorerDetailsWindow(TreeView tree)
    {
        _tree = tree;
        Text = "Object Explorer Details";
        Size = new Size(600, 400);
        _items.Columns.Add("Name", 400);
        _items.Columns.Add("Children", 80);
        _items.DoubleClick += HandleItemDoubleClick;
        Controls.Add(_items);
        _tree.AfterSelect += HandleSelectionChanged;
        FormClosed += HandleFormClosed;
        UpdateItems();
    }
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Updates the list to show the selected node's children.
    /// </summary>
    public void UpdateItems()
    {
        _items.BeginUpdate();
        try
        {
            _items.Items.Clear();
            TreeNode? selected = _tree.SelectedNode;
            Text = selected is null ? "Object Explorer Details" : $"Object Explorer Details - {selected.Text}";
            TreeNodeCollection nodes = selected is null ? _tree.Nodes : selected.Nodes;
            foreach (TreeNode child in nodes)
            {
                ListViewItem item = new ListViewItem(child.Text) { Tag = child };
                item.SubItems.Add(child.Nodes.Count.ToString());
                _items.Items.Add(item);
            }
        }
        finally
        {
            _items.EndUpdate();
        }
    }
    #endregion

    #region Private Event Handlers
    private void HandleSelectionChanged(object? sender, TreeViewEventArgs e)
    {
        UpdateItems();
    }

    private void HandleItemDoubleClick(object? sender, EventArgs e)
    {
        if (_items.SelectedItems.Count > 0 && _items.SelectedItems[0].Tag is TreeNode node)
        {
            _tree.SelectedNode = node;
            node.Expand();
            node.EnsureVisible();
        }
    }

    private void HandleFormClosed(object? sender, FormClosedEventArgs e)
    {
        _tree.AfterSelect -= HandleSelectionChanged;
    }
    #endregion
}
