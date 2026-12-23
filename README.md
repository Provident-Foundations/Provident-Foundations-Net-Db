# Provident Foundations NetDB

Provident Foundations NetDB is a .NET local relational database library and a Windows Forms management application. The engine stores typed tables in memory or in a file-backed snapshot and change log. A file may be opened by multiple processes; writes are serialized, and each process refreshes from committed file changes before reads when it detects them and before writes. It is intended for embedded local use, not as a database server or SQL Server client.

## Library

The library provides SQL parsing and execution, schema operations, ADO.NET connections, parameters and data readers, thread-safe reads, and atomic individual writes/scripts. File-backed databases use a snapshot plus a recovery log, with checkpoints and backup support. `SyncToDisk` defaults to requesting a disk flush for each log write, but actual power-loss durability still depends on the operating system and storage hardware. No software can guarantee recovery from every hardware, filesystem, or media failure; keep independent backups of important data.

The SQL dialect supports common DDL, DML, SELECT, expressions, aggregates, parameters, INNER/LEFT joins, subqueries in FROM and JOIN, EXISTS subqueries, keys and indexes. It is not full ANSI SQL compatibility: features such as IN and scalar subqueries, set operations, views, triggers, window functions, and enforced CHECK constraints are not supported. See the [SQL language reference](docs/sql/README.md), especially [unsupported features and compatibility](docs/sql/14-unsupported-and-compatibility.md).

Transactions are atomic per write or SQL script. `ITransactionalDatabase.WriteAsync` and asynchronous SQL/ADO.NET command APIs support cooperative cancellation; a write cancelled before persistence is rolled back. Once persistence begins, it is allowed to finish to avoid an uncertain partial commit. ADO.NET transactions spanning multiple commands and stored procedures are not supported.

## Management Studio

The Windows Forms Studio can create and open database files, run and parse SQL scripts, browse schemas, design tables, edit table rows, checkpoint, and create snapshot backups. It does not provide generic CSV/data import-export, report generation, restore wizard, or SQL Server authentication/server connections. Queries run in the background and can be cancelled cooperatively; cancelling a write before persistence rolls it back. Closing the Studio waits for a running query to stop, closes the database, and reports final-checkpoint failures rather than silently treating them as successful.

For Studio setup, build requirements, and feature details, see [NetDb Management Studio](NetDb.Management.Studio/README.md).

## Build

On Windows with the .NET 11 SDK, build the library and Studio projects from Visual Studio or the .NET CLI. The Studio depends on a WinForms controls project elsewhere in the Provident Foundations framework, so a standalone clone of this repository may need that project available at the referenced path.
