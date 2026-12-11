namespace NetDb.Management.Studio;

internal sealed class ExplorerDetailsWindow : Form
{
    private readonly TreeView tree;
    private readonly ListView items = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false
    };

    public ExplorerDetailsWindow(TreeView tree)
    {
        this.tree = tree;
        Text = "Object Explorer Details";
        Size = new Size(600, 400);
        items.Columns.Add("Name", 400);
        items.Columns.Add("Children", 80);
        items.DoubleClick += (_, _) =>
        {
            if (items.SelectedItems.Count > 0 && items.SelectedItems[0].Tag is TreeNode node)
            {
                tree.SelectedNode = node;
                node.Expand();
                node.EnsureVisible();
            }
        };
        Controls.Add(items);
        tree.AfterSelect += OnSelectionChanged;
        FormClosed += (_, _) => tree.AfterSelect -= OnSelectionChanged;
        UpdateItems();
    }

    public void UpdateItems()
    {
        items.BeginUpdate();
        try
        {
            items.Items.Clear();
            TreeNode? selected = tree.SelectedNode;
            Text = selected is null ? "Object Explorer Details" : $"Object Explorer Details - {selected.Text}";
            TreeNodeCollection nodes = selected is null ? tree.Nodes : selected.Nodes;
            foreach (TreeNode child in nodes)
            {
                var item = new ListViewItem(child.Text) { Tag = child };
                item.SubItems.Add(child.Nodes.Count.ToString());
                items.Items.Add(item);
            }
        }
        finally
        {
            items.EndUpdate();
        }
    }

    private void OnSelectionChanged(object? sender, TreeViewEventArgs e) => UpdateItems();
}
