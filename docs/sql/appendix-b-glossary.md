# Appendix B. Glossary

Terms as they are used in this reference.

| Term | Meaning |
|------|---------|
| **Backup** | A copy of a file database, written with `Backup(file)`. The copy opens with the same data. See [Transactions and durability](12-transactions-and-durability.md#backup). |
| **Change log** | The `FileName.log` file. Committed data changes are appended to it before they are accepted, and it is replayed after a restart. |
| **Checkpoint** | Writing the current state to the database file and clearing the change log. Runs on a timer, when the log gets large, or when `Checkpoint()` is called. |
| **Column description** | Text attached to a column with `COMMENT ON COLUMN`, or with `SetDescription(table, column, text)`. |
| **Commit** | The point at which a write is saved. After it, the change is kept even if the process stops. |
| **Connection string** | Text such as `Data Source=orders.netdb;Mode=Memory` that names the database and the open mode. See [Connections and modes](02-connections-and-modes.md). |
| **Data Source** | The connection string keyword that names the file or the in-memory database. |
| **DatabaseCommitException** | Raised when a write has reached its commit point, or when its outcome cannot be known. Do not retry the same write on the same instance. Reopen the database first. |
| **Detached result** | A `DataTable` returned by `Query` or `GetTableSnapshot`. Changing it does not change the stored rows. |
| **Foreign key** | A column, or group of columns, that must match a row in another table. Created with `REFERENCES`. |
| **Identity column** | A column that gets a new whole number on each insert when no value is given. Created with `IDENTITY(seed, increment)`. |
| **Memory mode** | Keeps the database in memory and loses it when the last connection closes. A named memory database is shared by all connections in the process that use that name. |
| **Parameter** | A value passed into a statement by name, with `@name`, `:name`, or `$name`. See [Parameters and scripts](11-parameters-and-scripts.md). |
| **Plain index** | An index created with `CREATE INDEX`. It speeds up lookups but does not stop duplicates. |
| **Primary key** | The column or columns that identify a row. Cannot be `NULL`. |
| **Read lock** | The shared lock taken by `Read`. Several reads can run at the same time. |
| **Script** | Several statements in one string, separated by `;` or `GO`. A script runs all or nothing. |
| **Snapshot** | The saved copy of a file database's tables, written at each checkpoint. |
| **Statement separator** | `;` or `GO`. `GO` is a separator only, not a statement. |
| **Sync to disk** | The `SyncToDisk` setting. When it is on, each write waits until it reaches the disk before it returns. |
| **Table description** | Text attached to a table with `COMMENT ON TABLE`, or with `SetDescription(table, null, text)`. |
| **Unique key** | A `UNIQUE` constraint. It rejects a second row with the same value. Text comparison ignores case. |
| **Write lock** | The exclusive lock taken by `Write`. Only one write runs at a time, and it blocks reads. |

## Related

- [Reserved words](appendix-a-reserved-words.md)
- [Unsupported features and compatibility](14-unsupported-and-compatibility.md)
