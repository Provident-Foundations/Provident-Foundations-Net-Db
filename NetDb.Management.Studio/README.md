# NetDb Management Studio

A Windows Forms application for working with one local NetDb database at a time.

## Build and run

On Windows with the .NET 11 SDK, open `Provident.Foundations.NetDb\Provident.Foundations.NetDb.slnx` in Visual Studio and run the `NetDb.Management.Studio` project. Alternatively, from the repository root, run `dotnet run --project .\NetDb.Management.Studio\NetDb.Management.Studio.csproj`.

## Getting started

1. Use **File > Create New Database** to create a file-backed database or **File > Open Database** to open an existing file.
2. Use **New Query** to open an MDI SQL editor. Enter a script or select part of it, then choose **Execute** on the toolbar or press **F5** in the editor.
3. Results appear in separate tabs below the editor; affected-row counts and errors appear on the **Messages** tab. Object Explorer shows tables, columns, constraints and indexes and refreshes after execution. Right-click a node for query and refresh commands, or double-click a table to generate a SELECT query. **View > Object Explorer** toggles the explorer, and **Object Explorer Details** lists the selected node's children.
4. Open and save `.sql` files from the File menu. **Save All** saves modified query documents, and the application prompts before discarding unsaved query text. The View menu's Output and Error List commands open the active query's Messages tab; Error List is available after a query fails.
5. Use **File > Checkpoint** to save changes to a file-backed database, or **Database > Backup** to save a snapshot. A backup path with an existing companion `.log` is rejected to avoid replaying an unrelated log. **File > Reload Database** closes the current database and reopens its saved file after prompting to close query documents.

The SQL editor colors keywords, functions, strings, comments, numbers and parameters as you type. Its gutter shows line numbers and highlights the current line number. Use **Ctrl+Plus**, **Ctrl+Minus**, and **Ctrl+0** to adjust or reset the editor zoom. Use **Query > Parse**, the **Parse** toolbar button, or **Ctrl+F5** to check the selected text, or the whole script if nothing is selected. Parse does not execute statements or verify schema names, function binding, or runtime behavior; its result appears on the **Messages** tab.

Use the Object Explorer search box to filter tables and columns by name. Matching objects retain their context-menu actions; clear the search to restore the full tree.

## Table Designer

Choose **Database > New Table...** (or right-click in Object Explorer) to design a new table, or right-click a table and choose **Design Table...** to edit an existing one. The designer opens as a document alongside the query editors.

- **Columns** tab: type a name in the last row ("Click here to add a column") to add a column, then pick a type, length, nullability, default and description. The properties panel on the right shows the selected column's details, including identity seed and step. Use **Primary Key**, **Delete**, **Move Up/Down** (or Alt+Up/Down, or drag a row) on the toolbar.
- **Keys & Indexes** tab: name the primary key and add indexes; the check order of the column list is the column order of the index.
- **Relationships** tab: add foreign keys, choose the parent table, column pairs and the delete/update rules.
- **SQL Preview** tab shows exactly the script that **Save** runs. **Copy Script** puts it on the clipboard.
- The **Types** drop-down at the right of the toolbar switches the Data Type column between SQL names (`VARCHAR`, `INT`, `BIT`) and .NET names (`String`, `Int32`, `Boolean`). It only changes what is displayed; saved tables and the SQL script are unaffected, and either kind of name can be typed into the cell. The choice applies to every open designer and lasts until the application closes.
- Column descriptions and the table description are saved with the table (`COMMENT ON`) and are included in generated table scripts. Problems appear in a bar above the tabs, and clicking one jumps to the offending cell. Changes can be undone and redone until saved.

Limits imposed by the NetDb engine: columns of a saved table cannot be reordered, and identity cannot be added to, removed from, or changed on a saved column. A column used by a key or index can't be retyped directly, so the designer drops and recreates that key. A NOT NULL column without a default cannot be added to a table that already has rows. CHECK constraints are not editable here, and defaults are literal values only.

Queries execute in the background, but NetDb does not support cancelling a running command. Wait for execution to finish before closing the query or database. Recovery notices are shown when opening. Automatic checkpoint failures are reported in the status bar and can be inspected with **Database > Last Checkpoint Error**; the most recent error remains available even after a later successful checkpoint. After a committed or uncertain write failure, reopen the database and inspect its contents before retrying.

This application uses NetDb's SQL dialect and local, single-process storage. It is not a SQL Server client and does not provide SQL Server authentication, server connections, or transactions across commands. See `ISqlDatabase` and `ITransactionalDatabase` in the NetDb library for supported SQL and transaction semantics.

## Application structure

`MainDialog` hosts the menus, database operations, and explorer. `QueryWorkspace` coordinates the MDI query documents and their execution; `QueryDocumentDialog` owns each editor and its results, while `QueryRunner` materializes database results. `SqlSyntaxEditor` uses the NetDb `SqlSyntax` tokenizer and syntax validator. `ObjectExplorerControl` owns the database tree, and `DatabaseFileDialogs` provides the create/open database file pickers. The `TableDesigner` folder holds the table designer: a UI-free model, validator and script builder (covered by `NetDb.Management.Studio.Test`) and the `TableDesignerDialog` window that edits it.
