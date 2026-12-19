# NetDb Management Studio

A Windows Forms application for working with one local NetDb database at a time.

## Build and run

On Windows with the .NET 11 SDK, open `Provident.Foundations.NetDb\Provident.Foundations.NetDb.slnx` in Visual Studio and run the `NetDb.Management.Studio` project. Alternatively, from the repository root, run `dotnet run --project .\NetDb.Management.Studio\NetDb.Management.Studio.csproj`.

To build the x64 installer, install the Visual Studio Installer Projects extension, select Release and build **NetDB Studio Installer** in Visual Studio. From a Developer Command Prompt, the equivalent is `devenv Provident.Foundations.NetDb\Provident.Foundations.NetDb.slnx /Build "Release|Any CPU" /Project "NetDB Studio Installer" /ProjectConfig Release`. It packages self-contained Studio and CLI publish outputs; no separate .NET runtime is required on the target machine. The Start menu shortcut opens Studio, and `Cli\NetDb.Example.Cli.exe` under the installation directory runs the example CLI from a command prompt. The installer registers Studio to open `.netdb` files. Windows may retain an existing user-selected default, in which case choose Studio using **Open with** or Default Apps.

At startup Studio registers `.netdb` as a **NetDB file** for the current Windows user, without administrator privileges. It adds Studio to **Open with** and becomes the default only if no association or user choice already exists. Windows may require choosing Studio in **Open with** or Default Apps. Opening a file this way starts Studio with that database; an unavailable file is reported rather than created. Registration errors are shown without preventing Studio from starting. Registration points to the executable used most recently, so moved or removed builds should be started again from their new location.

## Getting started

1. Use **File > Create New Database** to create a file-backed database or **File > Open Database** to open an existing file.
2. Use **New Query** to open an MDI SQL editor. Enter a script or select part of it, then choose **Execute** on the toolbar or press **F5** in the editor.
3. Results appear in separate tabs below the editor; affected-row counts and errors appear on the **Messages** tab. Object Explorer shows tables, columns, constraints and indexes and refreshes after execution. Right-click a node for query and refresh commands, or double-click a table to open its rows in a read-only grid (see **Table Data Grid**). **View > Object Explorer** toggles the explorer, and **Object Explorer Details** lists the selected node's children.
4. Open and save `.sql` files from the File menu. **Save All** saves modified query documents, and the application prompts before discarding unsaved query text. The View menu's Output and Error List commands open the active query's Messages tab; Error List is available after a query fails.
5. Use **File > Checkpoint** to save changes to a file-backed database, or **Database > Backup** to save a snapshot. A backup path with an existing companion `.log` is rejected to avoid replaying an unrelated log. **File > Reload Database** closes the current database and reopens its saved file after prompting to close query documents.

The File menu keeps up to ten **Recent Databases** and ten **Recent SQL Files**, ordered by most recent use. Opening a recent SQL file requires an open database. If a recent file is unavailable, you can remove it from the list. The lists are stored per Windows user under `%LOCALAPPDATA%\Provident Foundations\NetDb Management Studio` and contain full file paths.

The SQL editor colors keywords, functions, strings, comments, numbers and parameters as you type. Its gutter shows line numbers and highlights the current line number. Use **Ctrl+Plus**, **Ctrl+Minus**, and **Ctrl+0** to adjust or reset the editor zoom. Use **Query > Parse**, the **Parse** toolbar button, or **Ctrl+F5** to check the selected text, or the whole script if nothing is selected. Parse does not execute statements or verify schema names, function binding, or runtime behavior; its result appears on the **Messages** tab.

The main menu and toolbars use subtle gradients based on Windows system colors. In Windows high-contrast mode, they use system rendering instead.

Use the Object Explorer search box to filter tables and columns by name. Matching objects retain their context-menu actions; clear the search to restore the full tree. Select a table and use **Table > Create Table Script** in a query document to insert its CREATE script at the selection, or right-click it and choose **Script CREATE TABLE** to open the script in a new query. Scripts include supported columns, keys, indexes and descriptions; referenced parent tables must already exist when running them.

Use **Edit > Replace** to find and replace text, with case and whole-word options. **Replace All** searches the entire query. **Table > Save SQL as Template** saves the selected SQL, or the whole query if none is selected, as a reusable `.sql` file. **Table > Use Template** opens a template file and inserts it at the editor selection; templates can be stored wherever you choose.

## Import data

Choose **Database > Import...** while a database is open to start the import wizard. Choose a `.csv`, `.tsv`, `.txt`, or unencrypted `.xlsx` file and review the first five rows. For a workbook, select a worksheet. Use **Import options...** on the source page if the default settings cannot read the file. Map fields to a new or existing table (leave a destination blank to skip a source field), choose whether the first row contains headers and select a comma, tab, or semicolon delimiter. Automatic uses tab for `.tsv` and comma for `.csv` and `.txt`. Changing options reloads the file and returns to mapping for confirmation. The reviewed data is held in memory and imported as a snapshot. Sources are limited to 1,024 fields, 2,000,000 rectangular cells and 32,000,000 UTF-16 characters, including the header.

New-table columns are created as text. For existing tables, values use the same invariant parsing as the table data grid; unmapped columns use their defaults or NULL, and required fields must be supplied. XLSX imports use stored values and cached formula results, not Excel's display formats: dates stored as numbers remain serial numbers. Empty worksheet cells become empty text and absent worksheet rows are skipped. Legacy `.xls`, Access, encrypted or macro-enabled workbooks, and workbook features requiring formatting or formula evaluation are not supported.

The import is one atomic database write. A validation or constraint error before persistence rolls back the operation; cancellation is honored before persistence, and an in-progress commit is allowed to finish. If the commit outcome is uncertain, close and reopen the database and inspect it before retrying.

## Table Designer

Choose **Database > New Table...** (or right-click in Object Explorer) to design a new table, or right-click a table and choose **Design Table...** to edit an existing one. The designer opens as a document alongside the query editors.

- **Columns** tab: type a name in the last row ("Click here to add a column") to add a column, then pick a type, length, nullability, default and description. The properties panel on the right shows the selected column's details, including identity seed and step. Use **Primary Key**, **Delete**, **Move Up/Down** (or Alt+Up/Down, or drag a row) on the toolbar.
- **Keys & Indexes** tab: name the primary key and add indexes; the check order of the column list is the column order of the index.
- **Relationships** tab: add foreign keys, choose the parent table, column pairs and the delete/update rules.
- **SQL Preview** tab shows exactly the script that **Save** runs. **Copy Script** puts it on the clipboard.
- The **Types** drop-down at the right of the toolbar switches the Data Type column between SQL names (`VARCHAR`, `INT`, `BIT`) and .NET names (`String`, `Int32`, `Boolean`). It only changes what is displayed; saved tables and the SQL script are unaffected, and either kind of name can be typed into the cell. The choice applies to every open designer and lasts until the application closes.
- Column descriptions and the table description are saved with the table (`COMMENT ON`) and are included in generated table scripts. Problems appear in a bar above the tabs, and clicking one jumps to the offending cell. Changes can be undone and redone until saved.

Limits imposed by the NetDb engine: columns of a saved table cannot be reordered, and identity cannot be added to, removed from, or changed on a saved column. A column used by a key or index can't be retyped directly, so the designer drops and recreates that key. A NOT NULL column without a default cannot be added to a table that already has rows. CHECK constraints are not editable here, and defaults are literal values only.

## Table Data Grid

Double-click a table, or right-click it and choose **Select Rows** or **Select Top Rows**, to see its rows in a read-only grid. Right-click and choose **Edit Rows**, or use **Database > Edit Rows...**, to open the grid with editing on. Each table has one grid; opening it again shows the existing window.

- Click **Edit** on the toolbar to turn editing on or off. While editing, the last row of the grid is an empty row: type in it to add a row. Identity columns are filled in by the table, and a blank cell takes the column's default value; defaults and identity show as `(default)` and `(auto)` hints.
- A row is saved when you move to another row, or when you press **Save** (Ctrl+S). Rows that are new or changed but not saved are tinted green or amber and counted in the banner and the window title. A row the table refuses (for example a duplicate key or a missing required value) stays in the grid, tinted red, with the reason in the information bar and in the row's tooltip; click the bar to jump to it. **Revert Row** puts it back as it was saved, or removes it when it is new.
- **Delete** (or the Delete key) removes the rows selected through their row headers, after a confirmation, in one all-or-nothing step. **Set NULL** (Ctrl+0) sets the selected cells to NULL. **Refresh** (F5) reads the rows again, and the **Up to N rows** drop-down at the right chooses how many rows to load (200 to 50,000). Click a column header to sort what is loaded; sorting is only a view and does not change the table.
- Updates and deletes find a row by its primary key. A table without one is matched on every column, and a row that has an identical twin cannot be changed or deleted (add a key to the table).
- Cells are edited as text in an invariant format (`2026-12-31 14:30:00`, `true` / `false`); empty text is NULL for every type except text columns, where it is an empty string. Press Esc to put an old value back.

The grid shows a snapshot; it does not refresh when another window changes the table, and a save reports a row that has since been removed.

Queries execute in the background. Use **Query > Cancel/Stop** to request cancellation; the engine checks the request while parsing and processing rows. A write cancelled before persistence is rolled back. If the write has entered persistence, it is allowed to finish; cancellation cannot guarantee that an already-committing write is undone. Closing the application requests cancellation of a running query, waits for it to stop, prompts for open query documents, and waits for database disposal/final checkpoint before exiting. If the final checkpoint fails, the failure is shown and the application does not silently report a successful shutdown. Recovery notices are shown when opening. Automatic checkpoint failures are reported in the status bar and can be inspected with **Database > Last Checkpoint Error**; the most recent error remains available even after a later successful checkpoint. The Studio requests a disk flush for each change-log record. This improves durability but cannot guarantee survival of every power, OS, filesystem, or hardware failure; keep independent backups. After an uncertain write failure, reopen the database and inspect its contents before retrying.

This application uses NetDb's SQL dialect and local, single-process storage. It is not a SQL Server client and does not provide SQL Server authentication, server connections, stored procedures, or ADO.NET transactions spanning multiple commands. Individual writes and scripts are atomic; cancellation before persistence rolls them back. See `ISqlDatabase` and `ITransactionalDatabase` in the NetDb library for supported SQL and transaction semantics.

## Application structure

`MainDialog` hosts the menus, database operations, and explorer. `QueryDialogManager` coordinates the MDI query documents and their execution; `QueryDocumentDialog` owns each editor and its results, while `QueryRunner` materializes database results. `SqlSyntaxEditor` uses the NetDb `SqlSyntax` tokenizer and syntax validator. `ObjectExplorerControl` owns the database tree, and `DatabaseFileDialogs` provides the create/open database file pickers. The `TableDesigner` folder holds the table designer: a UI-free model, validator and script builder (covered by `NetDb.Management.Studio.Test`) and the `TableDesignerDialog` window that edits it. The `TableData` folder holds the row grid: `TableDataStore` (UI-free, parameterized SQL) and `CellValueText` (text parsing and formatting) are covered by tests, and `TableDataDialog` is the virtual-mode grid window that `TableDataManager` opens.
