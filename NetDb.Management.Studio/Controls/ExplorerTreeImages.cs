using System.ComponentModel;
using NetDb.Management.Studio.Properties;

namespace NetDb.Management.Studio.Controls;

/// <summary>
/// Defines the images used by the database object tree.
/// </summary>
internal static class ExplorerTreeImages
{
    public const string Database = "database";
    public const string Folder = "folder";
    public const string Table = "table";
    public const string Column = "column";
    public const string Constraint = "constraint";
    public const string Index = "index";

    /// <summary>
    /// Creates a component-owned image list for a database tree.
    /// </summary>
    public static ImageList Create(IContainer components)
    {
        ImageList images = new ImageList(components)
        {
            ColorDepth = ColorDepth.Depth32Bit,
            ImageSize = new Size(16, 16)
        };
        images.Images.Add(Database, Resources.Database16);
        images.Images.Add(Folder, Resources.Folder);
        images.Images.Add(Table, Resources.Table);
        images.Images.Add(Column, Resources.Column16);
        images.Images.Add(Constraint, Resources.Checkmark);
        images.Images.Add(Index, Resources.Index16);
        return images;
    }
}
