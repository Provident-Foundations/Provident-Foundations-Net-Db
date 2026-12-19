using System.Data;

namespace Provident.Foundations.NetDb;

/// <summary>
/// Reads and changes a database's schema: its tables, columns, keys and indexes.
/// </summary>
/// <remarks>
/// Table, column, constraint and index names are matched without regard to case, as unquoted SQL
/// names are. Plain (non-unique) indexes have no .NET equivalent, so each is recorded as an entry in
/// its table's <see cref="DataTable.ExtendedProperties"/>, keyed <c>Provident.Foundations.NetDb.Index:</c> plus its name,
/// holding its column names; a unique index is a <see cref="UniqueConstraint"/> of the same name.
/// Each change is one write, all or nothing, or joins the write already under way.
/// </remarks>
public interface IDatabaseSchema
{
    /// <summary>
    /// The number of tables.
    /// </summary>
    int Count
    {
        get;
    }

    /// <summary>
    /// The names of the tables, in alphabetical order, ignoring case.
    /// </summary>
    IReadOnlyList<string> TableNames
    {
        get;
    }

    /// <summary>
    /// Adds a table built in code. Rows it already holds are accepted along with the write.
    /// </summary>
    /// <param name="table">The table; it must not belong to a <see cref="DataSet"/>.</param>
    /// <exception cref="InvalidOperationException">
    /// A table of that name already exists.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="table"/> already belongs to a <see cref="DataSet"/>.
    /// </exception>
    void Add(DataTable table);

    /// <summary>
    /// Drops every table.
    /// </summary>
    void Clear();

    /// <summary>
    /// Drops a table.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="cascade">
    /// True to drop the foreign keys in other tables that reference this one; false to refuse
    /// while there are any.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The table does not exist, or another table references it and <paramref name="cascade"/> is false.
    /// </exception>
    void DropTable(string table, bool cascade = false);

    /// <summary>
    /// Renames a table.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="newName">The new name.</param>
    /// <exception cref="InvalidOperationException">
    /// The table does not exist, or another table already has <paramref name="newName"/>.
    /// </exception>
    void RenameTable(string table, string newName);

    /// <summary>
    /// Adds a column to a table that may already have rows.
    /// </summary>
    /// <remarks>
    /// Existing rows get the column's <see cref="DataColumn.DefaultValue"/>. An
    /// <see cref="DataColumn.AutoIncrement"/> column numbers them from its seed, in row order, as
    /// SQL Server does.
    /// </remarks>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column; it must not belong to a table.</param>
    /// <returns>
    /// <paramref name="column"/>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The table does not exist, already has a column of that name, or has rows and the column is
    /// NOT NULL with no default.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="column"/> already belongs to a table.
    /// </exception>
    DataColumn AddColumn(string table, DataColumn column);

    /// <summary>
    /// Drops a column.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist, or a key, index or expression uses the column.
    /// </exception>
    void DropColumn(string table, string column);

    /// <summary>
    /// Renames a column, and the column in any plain index that names it.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name.</param>
    /// <param name="newName">The new name.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist, or another column already has <paramref name="newName"/>.
    /// </exception>
    void RenameColumn(string table, string column, string newName);

    /// <summary>
    /// Changes a column's type, converting the values already stored.
    /// </summary>
    /// <remarks>
    /// .NET cannot change the type of a column that holds data, so a table with rows gets a new
    /// column in the old one's place, with the same name, position and settings; a
    /// <see cref="DataColumn"/> fetched earlier is then no longer part of the table.
    /// A change of <paramref name="maxLength"/> alone keeps the column.
    /// </remarks>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name.</param>
    /// <param name="type">The new type.</param>
    /// <param name="maxLength">For a string column, the longest value allowed; -1 for no limit.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist; the type changes and a key, index or expression uses the
    /// column; or a stored value or the default does not convert or fit.
    /// </exception>
    void ChangeColumnType(string table, string column, Type type, int maxLength = -1);

    /// <summary>
    /// Sets whether a column accepts nulls.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name.</param>
    /// <param name="allowNull">True to accept nulls.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist; nulls are to be allowed in a primary key column; or
    /// nulls are to be refused and a row holds one.
    /// </exception>
    void SetColumnNullable(string table, string column, bool allowNull);

    /// <summary>
    /// Sets or removes a column's default value.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name.</param>
    /// <param name="value">The default, converted to the column's type; null or <see cref="DBNull"/> for none.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist, <paramref name="value"/> does not convert, or the column is an identity.
    /// </exception>
    void SetColumnDefault(string table, string column, object? value);

    /// <summary>
    /// Gives a table its primary key.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="name">The key's name; null for <c>table_pkey</c>.</param>
    /// <param name="columns">The key's column names.</param>
    /// <returns>
    /// The key, which also sets <see cref="DataTable.PrimaryKey"/> and makes its columns NOT NULL.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The table or a column does not exist, the table already has a primary key, the name is taken,
    /// or the rows hold nulls or repeated values in the key.
    /// </exception>
    UniqueConstraint SetPrimaryKey(string table, string? name, params string[] columns);

    /// <summary>
    /// Adds a unique key to a table.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="name">The key's name; null for <c>table_columns_key</c>.</param>
    /// <param name="columns">The key's column names.</param>
    /// <returns>
    /// The key.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The table or a column does not exist, the name is taken, the same columns already form a key,
    /// or the rows repeat values in the key.
    /// </exception>
    UniqueConstraint AddUnique(string table, string? name, params string[] columns);

    /// <summary>
    /// Adds a foreign key: every non-null value of <paramref name="childColumns"/> must appear in
    /// <paramref name="parentColumns"/>.
    /// </summary>
    /// <param name="name">The key's name; null for <c>child_columns_fkey</c>.</param>
    /// <param name="childTable">The referencing table's name.</param>
    /// <param name="childColumns">The referencing column names.</param>
    /// <param name="parentTable">The referenced table's name; it may be <paramref name="childTable"/>.</param>
    /// <param name="parentColumns">
    /// The referenced column names, which must be the parent's primary key or a unique key; null or
    /// empty for its primary key.
    /// </param>
    /// <param name="deleteRule">What deleting a parent row does to its children; <see cref="Rule.None"/> refuses, as SQL's NO ACTION does.</param>
    /// <param name="updateRule">What changing a parent key does to its children.</param>
    /// <returns>
    /// The key, held by the child table.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// A table or column does not exist; the column counts or types differ; the parent columns are
    /// not a key; the name is taken; or a child row has no parent.
    /// </exception>
    ForeignKeyConstraint AddForeignKey(string? name, string childTable, string[] childColumns, string parentTable,
        string[]? parentColumns = null, Rule deleteRule = Rule.None, Rule updateRule = Rule.None);

    /// <summary>
    /// Drops a primary key, unique key or foreign key.
    /// </summary>
    /// <param name="table">The name of the table that holds it (for a foreign key, the referencing table).</param>
    /// <param name="name">The key's name.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or key does not exist, or a foreign key references the key.
    /// </exception>
    void DropConstraint(string table, string name);

    /// <summary>
    /// Creates an index.
    /// </summary>
    /// <param name="name">The index's name; null for <c>table_columns_idx</c> (unique: <c>table_columns_key</c>).</param>
    /// <param name="table">The table's name.</param>
    /// <param name="unique">True for a unique index, which is a <see cref="UniqueConstraint"/>; false for a plain one.</param>
    /// <param name="columns">The indexed column names.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or a column does not exist, the name is taken in the table, or (unique) the rows repeat values.
    /// </exception>
    void CreateIndex(string? name, string table, bool unique, params string[] columns);

    /// <summary>
    /// Drops an index: a plain index, or a unique key that is not the primary key.
    /// </summary>
    /// <param name="name">The index's name.</param>
    /// <param name="table">The table's name; null to search every table.</param>
    /// <exception cref="InvalidOperationException">
    /// No index has that name, more than one table has one and <paramref name="table"/> is null, or a
    /// foreign key references the unique key.
    /// </exception>
    void DropIndex(string name, string? table = null);

    /// <summary>
    /// Lists a table's plain indexes. Unique indexes are the table's <see cref="UniqueConstraint"/>s.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <returns>
    /// Each index's name and column names, in no particular order.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The table does not exist.
    /// </exception>
    IReadOnlyList<(string Name, string[] Columns)> GetIndexes(string table);

    /// <summary>
    /// Gets the description of a table or column.
    /// </summary>
    /// <remarks>
    /// Descriptions are saved in the table's <see cref="DataTable.ExtendedProperties"/>, keyed
    /// <c>Provident.Foundations.NetDb.Description</c> for the table and that plus <c>:</c> and the column's
    /// name for a column. Renaming a column moves its description and dropping it removes it.
    /// </remarks>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name; null for the table's description.</param>
    /// <returns>
    /// The description, or null when there is none.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist.
    /// </exception>
    string? GetDescription(string table, string? column = null);

    /// <summary>
    /// Sets or removes the description of a table or column, as <c>COMMENT ON</c> does.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name; null for the table's description.</param>
    /// <param name="text">The description; null or empty to remove it.</param>
    /// <exception cref="InvalidOperationException">
    /// The table or column does not exist.
    /// </exception>
    void SetDescription(string table, string? column, string? text);
}
