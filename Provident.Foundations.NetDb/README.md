# Provident Foundations NetDB Library

Provident Foundations NetDB is an embedded .NET relational database for local use. It represents tables with `DataTable` and `DataSet` objects and supports file-backed snapshots with a write-ahead change log. Multiple processes may open the same file; their writes are serialized, and each process reloads externally committed changes before writing and refreshes reads when it detects changed files.

The library includes SQL parsing and execution for DDL, DML, SELECT queries, parameters, expressions, aggregates, supported joins, keys and indexes. The SQL dialect is intentionally a subset; it does not implement full ANSI SQL or SQL Server compatibility. See the [SQL language reference](../docs/sql/README.md) and its [unsupported features and compatibility notes](../docs/sql/14-unsupported-and-compatibility.md).

Individual database writes and multi-statement scripts are atomic. Async operations support cancellation, and a write cancelled before persistence is rolled back. Once persistence starts, it runs to completion so cancellation cannot create an uncertain partial commit. ADO.NET transactions spanning multiple commands and stored procedures are not supported.

## Entity Framework Core foundations

The `EntityFramework` namespace contains the beginnings of an EF Core 11 relational provider: options configuration and a NetDB relational connection. The provider is **not yet usable**: EF service registration intentionally throws `NotSupportedException` until NetDB-specific query translation, type mapping, update, and other required services are implemented and tested. Do not use it for queries, changes, schema creation, migrations, or scaffolding. In particular, future write support must account for the lack of transactions across commands. Use NetDB's ADO.NET API for database access in the meantime.

For file-backed databases, `SyncToDisk` defaults to true and requests a disk flush for each change-log record. Checkpoint snapshots are flushed before replacement. These measures improve durability but cannot guarantee survival of every OS, filesystem, device, or power failure; keep independent backups of important data. The library supports checkpointing and creating backup snapshots, but does not include a backup-restore wizard.

The `NetDb.Management.Studio` Windows Forms application can create/open databases, browse schemas, run SQL, design tables, edit rows, import delimited text and XLSX worksheets, checkpoint and create backups. It does not provide generic data export, report generation, or server connections. See the [Studio README](../NetDb.Management.Studio/README.md) for user-facing details.

