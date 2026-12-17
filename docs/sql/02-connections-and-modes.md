# 2. Connections and modes

## Connection string keywords

`NetDbConnectionStringBuilder` reads a connection string with two keywords. Any other keyword is an
error.

| Keyword | Aliases | Meaning | Default |
|---------|---------|---------|---------|
| `Data Source` | `DataSource`, `Filename` | The file name, the in-memory name, or `:memory:` | None |
| `Mode` | | `ReadWriteCreate` or `Memory` | `ReadWriteCreate` |

An invalid `Mode` value and an unknown keyword both raise `ArgumentException`.

```text
Data Source=orders.netdb
Data Source=orders.netdb;Mode=ReadWriteCreate
Data Source=:memory:
Data Source=scratch;Mode=Memory
```

## Open modes

`NetDbOpenMode` has two values.

| Mode | Meaning |
|------|---------|
| `ReadWriteCreate` | Opens a file, creating it when it does not exist. This is the default. |
| `Memory` | Keeps the database in memory. A database given a name is shared by every connection in the process that uses that name, for as long as one of them is open. |

`Data Source=:memory:` creates a private in-memory database. No other connection can see it.

`Data Source=scratch;Mode=Memory` creates or joins the in-memory database named `scratch`. Every
connection to `scratch` sees the same tables until the last one closes.

## Connect through ADO.NET

`NetDbConnection`, `NetDbCommand`, and `NetDbProviderFactory` implement the usual ADO.NET types. Use them
when a component expects `DbConnection`. Use `Database` directly in new code; it has the full API.

```csharp
using var connection = new NetDbConnection("Data Source=orders.netdb");
connection.Open();
```

## Durability settings

A file database is saved by checkpoints. The following settings are on the `Database` instance
(`IDurableDatabase`).

| Property | Default | Meaning |
|----------|---------|---------|
| `FileName` | Set by the constructor or `Data Source` | The database file. The log is `FileName.log`. |
| `CheckpointInterval` | 1 minute for files; 0 (off) for memory | How often changes are written to the file |
| `CheckpointLogSize` | 16 MiB | The log size that also triggers a checkpoint |
| `SyncToDisk` | `true` | Whether each write requests a disk flush before returning |

Schema changes, such as `CREATE TABLE` or `ALTER TABLE`, save the whole file. Data changes are appended to
the log (`FileName.log`) before they are accepted, and are folded into the file at the next checkpoint. See [Transactions and durability](12-transactions-and-durability.md)
for the details.

## Closing

Call `Dispose` or `DisposeAsync` when finished. Both are safe to call more than once. Disposing a file
database writes its pending changes first.
