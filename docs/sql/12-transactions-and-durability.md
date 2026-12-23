# 12. Transactions and durability

This page covers the C# calls that group work into a transaction, and how a file-backed database
keeps its data across a restart. SQL statements run inside these calls; the calls themselves are not
SQL.

## Read and Write

```csharp
database.Read(db => { ... });         // shared read lock
database.Read<T>(db => { return ...; });

database.Write(db => { ... });        // exclusive write lock; rolls back if the body throws
database.Write<T>(db => { return ...; });
```

Inside a `Read` or `Write` body, use `Table(name)` to reach a table directly. Outside those calls, use
`GetTableSnapshot(name)` to get a detached copy of a table.

```csharp
using var database = new Database();
database.Execute("CREATE TABLE accounts (id INT PRIMARY KEY, balance INT NOT NULL)");

database.Write(db =>
{
	db.Execute("INSERT INTO accounts (id, balance) VALUES (1, 100), (2, 50)");
	db.Execute("UPDATE accounts SET balance = balance - 30 WHERE id = 1");
	db.Execute("UPDATE accounts SET balance = balance + 30 WHERE id = 2");
});
```

If the body throws, every change made inside the `Write` is undone, including schema changes:

```csharp
try
{
	database.Write(db =>
	{
		db.Execute("CREATE TABLE temp_report (id INT)");
		db.Execute("INSERT INTO accounts (id, balance) VALUES (1, 0)");  // duplicate key: throws
	});
}
catch (Exception)
{
	// temp_report does not exist afterwards.
}
```

Many threads can read at once. One thread writes at a time, and no reads run while that process writes. File-backed databases may be open in multiple processes: writers are serialized across processes, and each process reloads external commits before its next write. Reads refresh when a changed snapshot or log is detected; an already-running read keeps its in-memory view while another process commits.

A `Read` or `Write` started inside another one on the same thread simply joins it.

### Changing rows

Rows change only inside a `Write`. Inside a `Write`, delete a row with `DataRow.Delete()`. The
`DataRowCollection.Remove`, `DataTable.Clear`, `AcceptChanges` and `RejectChanges` methods cannot be
undone, so they throw.

```csharp
database.Write(db =>
{
    DataTable orders = db.Table("orders");
    orders.Rows.Find(3)?.Delete();   // undone if the write fails
});
```

A `Read` body may look at rows but must not change them.

### Calls that are refused inside a read or write

- `Checkpoint()` throws `InvalidOperationException` if the thread is inside a read or write.
- `Backup(fileName)` throws `InvalidOperationException` if the thread is inside a read or write.
- Starting a `Write` inside a `Read` on the same thread throws `InvalidOperationException`. The read lock
  cannot be raised to a write lock.

### Failures

- A `Write` whose body throws is rolled back, schema changes included.
- If the rollback itself fails, the body's exception is wrapped in an `AggregateException`, and the
  database instance is unavailable. Dispose it and reopen the file.
- A `DatabaseCommitException` means the write reached its commit point, or its outcome is unknown.
  Do not retry the write without reopening the file and checking the data.

### Rules

- `Read` takes a shared lock, and `Write` takes an exclusive lock.
- `Table(name)` is valid only inside `Read` or `Write`, and only until that call ends. Do not keep the
  table, its rows, or its mutable values.
- Change the schema only through the schema methods. Direct schema changes through `Table` are not tracked
  and cannot be rolled back.
- `Checkpoint()` and `Backup()` are refused inside `Read` or `Write`.

## Cancellable writes and commands

`ExecuteAsync`, `QueryAsync` and `ScalarAsync` accept a `CancellationToken`. Cancellation is checked during parsing, while waiting for the database lock, and while processing statements and rows. `ITransactionalDatabase.WriteAsync` runs a synchronous callback on a worker thread and supplies the token to that callback:

```csharp
using var cancellation = new CancellationTokenSource();
Task<int> write = database.WriteAsync(token =>
{
    token.ThrowIfCancellationRequested();
    database.Table("accounts").Rows.Add(3, 25);
    return 1;
}, cancellation.Token);
```

If cancellation is observed before persistence begins, the entire write is rolled back. Once persistence starts, it is allowed to finish and the operation may complete successfully; this avoids reporting cancellation after a change may already be durable. ADO.NET commands also honor their async cancellation token, `Cancel()`, and `CommandTimeout` (30 seconds by default; zero disables the timeout). ADO.NET transactions spanning multiple commands remain unsupported; each command or script is its own atomic write.

## File-backed databases

A database created with a file name keeps its data in that file. A change log sits beside it, named
`FileName.log`.

```csharp
using var database = new Database("orders.netdb");
database.Execute("INSERT INTO orders (id, total) VALUES (1, 10)");
// The row is in orders.netdb.log before the INSERT returns.
```

- Each write that changes rows appends those rows to `orders.netdb.log` before the write is accepted.
- A write that changes the schema (for example `CREATE TABLE` or `ALTER TABLE`) saves the whole file.
  The change is committed when the new snapshot replaces the old one.
- Opening a file loads the file and then replays the log over it.
- Files are written beside their final name and then moved into place, so a half-written file does
  not replace a good one.

## Checkpoints

A checkpoint saves every table to the file and then empties the log. Checkpoints happen:

| When | Setting |
|------|---------|
| On a timer, while there are logged changes | `CheckpointInterval` (default one minute for files; `TimeSpan.Zero` disables the timer) |
| After a write, when the log grows past a size | `CheckpointLogSize` (default 16 MiB; zero checkpoints after any write if the log is not empty) |
| When the database is disposed | Always |
| When you call it | `Checkpoint()` |

```csharp
using var database = new Database("orders.netdb");
database.CheckpointInterval = TimeSpan.FromSeconds(30);
database.CheckpointLogSize = 4 * 1024 * 1024;   // 4 MiB

database.Checkpoint();   // save now and empty the log
```

Automatic checkpoints run on a timer. If one fails, the error is kept in
`database.LastCheckpointException` instead of being thrown to your code. Check that property when a
long-running application needs to know that checkpoints are succeeding.

### Rules

- `Checkpoint()` needs a file. An in-memory database throws `InvalidOperationException`.
- Committed changes are either in the snapshot or still in the log until a checkpoint succeeds.
- If a checkpoint fails after the snapshot is saved but before the log is cleaned up, the instance
  becomes unusable. Dispose it and open the file again.

## Sync to disk

```csharp
database.SyncToDisk = true;
```

- `SyncToDisk = true` (the default): a disk flush is requested before each log write returns.
- `SyncToDisk = false`: log data is flushed to the operating system without requesting a disk flush.

A disk flush improves durability, but the result still depends on the operating system, filesystem,
and storage hardware. Snapshot files are also flushed before they replace the prior snapshot. Neither
setting can protect against every device or media failure; keep independent backups. Disabling
`SyncToDisk` may improve write throughput but increases the risk of losing recent writes after power loss.

## Recovery

When a file is opened:

1. The snapshot is loaded.
2. The log is replayed over it. Log records that are already in the snapshot are skipped.
3. An incomplete final log record (for example, one cut off by a crash mid-write) is discarded.
   The number of discarded bytes is reported by `database.DiscardedLogTailBytes`.

A checksum mismatch in the file or in a complete log record prevents the database from opening. The
format cannot tell every corrupted length apart from an incomplete final record. When recovery matters,
check `DiscardedLogTailBytes` after opening.

## Backup

```csharp
using var database = new Database("orders.netdb");
database.Backup("orders-copy.netdb");

using var copy = new Database("orders-copy.netdb");
```

- `Backup` saves a copy of every table to another file. The copy replaces an existing snapshot, clears its change log, and refuses to replace a database currently open by another instance.
- The copy is written beside its name and then moved into place.
- `Backup` also works on an in-memory database, which is one way to keep one.
- `Backup` throws `InvalidOperationException` if the target is the database's own file.
- `Backup` throws `InvalidOperationException` inside `Read` or `Write`.

## Disposing

```csharp
database.Dispose();
```

Disposing a file-backed database saves a final checkpoint and releases the file. Calling `Dispose`
more than once is safe. Dispose each database when you finish with it, or use a `using` declaration.

## Rules

- Keep a `using` declaration on each file-backed database so the final checkpoint runs.
- Use `Write` for changes that must succeed or fail together.
- Use `Checkpoint()` before a long idle period, or when you want the log emptied.
- Use `Backup` to copy a live database. Do not copy the `.netdb` and `.log` files by hand while the
  database is open.
- Keep `SyncToDisk = true` (the default) when durability matters; this requests a disk flush but is not an absolute hardware guarantee.
- Check `LastCheckpointException` and `DiscardedLogTailBytes` when you need to confirm that checkpoints
  and recovery are working.
