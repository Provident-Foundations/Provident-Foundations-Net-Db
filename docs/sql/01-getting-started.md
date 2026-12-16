# 1. Getting started

## Create a database

A database is a `Provident.Foundations.NetDb.Database`. Pass no name for a private in-memory database,
or a file name for a database that is saved to disk.

```csharp
using Provident.Foundations.NetDb;

using var memory = new Database();                  // private, in memory
using var file = new Database("orders.netdb");      // saved to orders.netdb
```

A connection string does the same through ADO.NET. See [Connections and modes](02-connections-and-modes.md).

## Run statements

There are three ways to run SQL.

| Method | Returns | Use it for |
|--------|---------|------------|
| `Execute(sql, parameters)` | `int`: rows inserted, updated, and deleted | `CREATE`, `INSERT`, `UPDATE`, `DELETE`, and other statements |
| `Query(sql, parameters)` | `DataTable`: rows of the last `SELECT`, or of the last `OUTPUT` or `RETURNING` clause | Reading rows |
| `Scalar(sql, parameters)` | `object?`: first column of the first row of the last result, or `null` | One value |

`QueryAsync` and `ScalarAsync` accept a `CancellationToken`. `ExecuteAsync(sql, parameters)` has no `CancellationToken` parameter.

```csharp
db.Execute("""
	CREATE TABLE customers (
		id INT IDENTITY(1,1) PRIMARY KEY,
		name VARCHAR(50) NOT NULL,
		city VARCHAR(40) NULL
	);
	INSERT INTO customers (name, city) VALUES ('Ann', 'Leeds'), ('Bob', 'Leeds'), ('Cy', 'York'), ('Dee', NULL);
	""");

DataTable rows = db.Query("SELECT id, name FROM customers ORDER BY id");
// rows: (1, Ann), (2, Bob), (3, Cy), (4, Dee)
```

The example above is the start of the [sample database](README.md#the-sample-database).

## Read the results

`Query` returns a `DataTable` that is not connected to the database, so changing it does not change
stored rows.

For the type of each result column, see [Data types](03-data-types.md) and
[Functions and aggregates](10-functions-and-aggregates.md).

`Scalar` returns `null` when no rows come back, and also when the value is SQL NULL. Test for NULL with
`IS NULL` in the SQL if the difference matters.

```csharp
object? count = db.Scalar("SELECT COUNT(*) FROM customers");   // 4
```

## Next steps

- Choose a storage mode: [Connections and modes](02-connections-and-modes.md).
- Learn the type names: [Data types](03-data-types.md).
- Write queries: [SELECT](07-select.md), then [Joins](08-joins.md).
