# NetDb Management Studio

A Windows Forms application for working with one local NetDb database at a time.

## Build and run

On Windows with the .NET 11 SDK, open `Provident.Foundations.NetDb\Provident.Foundations.NetDb.slnx` in Visual Studio and run the `NetDb.Management.Studio` project. Alternatively, from the repository root, run `dotnet run --project .\NetDb.Management.Studio\NetDb.Management.Studio.csproj`.

## Getting started

1. Use **File > New Database** to create a file-backed database, **Open Database** to open an existing file, or **New In-Memory Database** for a temporary database.
2. Use **New Query** to open an MDI SQL editor. Enter a script or select part of it, then choose **Query > Execute** or press **F5**.
3. Results appear in separate tabs below the editor; affected-row counts and errors appear on the **Messages** tab. Object Explorer refreshes after execution. Double-click a table to generate a SELECT query.
4. Open and save `.sql` files from the File menu. The application prompts before discarding unsaved query text.
5. Use **Database > Checkpoint** to save changes to a file-backed database, or **Back Up** to save a snapshot of either database type. A backup path with an existing companion `.log` is rejected to avoid replaying an unrelated log.

Queries execute in the background, but NetDb does not support cancelling a running command. Wait for execution to finish before closing the query or database. Recovery notices are shown when opening. Automatic checkpoint failures are reported in the status bar and can be inspected with **Database > Last Checkpoint Error**; the most recent error remains available even after a later successful checkpoint. After a committed or uncertain write failure, reopen the database and inspect its contents before retrying.

This application uses NetDb's SQL dialect and local, single-process storage. It is not a SQL Server client and does not provide SQL Server authentication, server connections, or transactions across commands. See `ISqlDatabase` and `ITransactionalDatabase` in the NetDb library for supported SQL and transaction semantics.
