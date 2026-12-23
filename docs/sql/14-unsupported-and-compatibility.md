# 14. Unsupported features and compatibility

This page lists what the engine does not do, what it accepts but ignores, and where its behaviour
differs from other SQL databases. Check it before you port a script from another database.

## Rejected statements and clauses

These raise an error. Syntax the engine does not support raises `FormatException`. A statement that is valid
but breaks a rule, such as a duplicate key, raises `InvalidOperationException`.

| Feature | Error | Notes |
|---------|-------|-------|
| `RIGHT JOIN` | `FormatException` | Rewrite as `LEFT JOIN` with the tables swapped. |
| `FULL JOIN` | `FormatException` | |
| `CROSS JOIN` | `FormatException` | |
| Comma joins (`FROM a, b`) | `FormatException` | Use `INNER JOIN ... ON`. |
| Subqueries in expressions other than `EXISTS` (`IN (SELECT ...)`, scalar) | `FormatException` | `EXISTS` and `NOT EXISTS` are supported; otherwise a subquery is allowed only in `FROM` and `JOIN`; see [Joins](08-joins.md). |
| `UNION` | `FormatException` | Run the queries separately and combine the results in the application. |
| `EXCEPT` and `INTERSECT` | Not supported | Not separately tested. Run the queries separately instead. |
| `UPDATE ... FROM` | `FormatException` | Put the matching condition in `WHERE`. |
| Partial index (`CREATE INDEX ... WHERE`) | `FormatException` | Create a full index. |
| `TIME WITH TIME ZONE` | `FormatException` | Store the value as `TIME` without a zone, or as `DATETIME`. |
| A `TIME` literal with fractional seconds, such as `'13:45:00.5'` | Error | Use whole seconds. `TIME(0)` is accepted. |
| Function defaults such as `DEFAULT now()` or `DEFAULT GETDATE()` | `FormatException` | A default is a literal value. Set the date in the `INSERT` statement. |
| `ALTER TABLE ... DROP COLUMN c CASCADE` | `FormatException` | Drop the dependent keys first, or use `DROP TABLE ... CASCADE` for a whole table. |
| `ALTER COLUMN c ... USING expr` | `FormatException` | Change the type with `ALTER COLUMN c TYPE t`. |

```sql
-- Rejected: FULL JOIN is not supported.
SELECT c.name, o.total
FROM customers c FULL JOIN orders o ON o.customer_id = c.id;

-- Works: the same rows that matched, plus the customers with no orders.
SELECT c.name, o.total
FROM customers c LEFT JOIN orders o ON o.customer_id = c.id;
```

## Accepted but ignored

These parse without error, but the engine does not act on them.

| Syntax | What happens |
|--------|--------------|
| `SET ...` statements (for example `SET NOCOUNT ON`) | Read and ignored. |
| Table hints after `FROM` (for example `WITH (NOLOCK)`) | Skipped. |
| `CONCURRENTLY` in `CREATE INDEX` and `DROP INDEX` | Accepted and ignored. |
| `USING method` in `CREATE INDEX` | Read and dropped. |
| `CLUSTERED` and `NONCLUSTERED` in `CREATE INDEX` | Read and dropped. |
| `INCLUDE (...)` in `CREATE INDEX` | Read and dropped. |
| `TABLESPACE`, `WITH (...)`, `ON filegroup` and `TEXTIMAGE_ON` in `CREATE TABLE` | Accepted for compatibility. |
| Precision and scale, such as `DECIMAL(10,2)` | Read and dropped. The column is a `decimal`. |
| `CHECK` constraints | Read and discarded. **Not enforced.** |
| `::` casts in column definitions | Read and discarded. |
| A time-zone suffix on a type other than `TIME` | Read and dropped. The value has no time zone. |

`CHECK` is the one to plan around. Check the rule in your application before each `INSERT` or `UPDATE`
until the engine supports it.

```sql
CREATE TABLE payments (
	id INT PRIMARY KEY,
	amount DECIMAL(10,2) NOT NULL CHECK (amount > 0)   -- the CHECK is not enforced
);

INSERT INTO payments (id, amount) VALUES (1, -5);      -- succeeds
```

## Behaviour that differs from other databases

| Topic | This engine | Other databases |
|-------|-------------|-----------------|
| Sort order of NULLs | NULLs sort first in ascending order and last in descending order. `NULLS FIRST` and `NULLS LAST` override it. | PostgreSQL sorts NULLs last in ascending order. SQL Server sorts them first. |
| Text comparison | `=`, `<`, `LIKE` and unique keys ignore case. | Many databases compare text case-sensitively by default. |
| Unique key and NULL | One NULL is allowed in a unique key column, and a second NULL is a duplicate. | PostgreSQL allows any number of NULLs by default. SQL Server allows one, like this engine. |
| Default names for keys and indexes | `table_pkey`, `table_columns_key`, `table_columns_idx` and `child_columns_fkey`. | Each database has its own naming scheme. |
| Identity columns | An explicit value can be inserted. | Some databases refuse it unless a setting is changed. |
| `REPLACE` | Case-insensitive. | Usually case-sensitive. |

Two of these need extra care when you port SQL:

- **Unique keys with NULLs.** Code that expects many NULLs in a unique column will fail on the second NULL.
  Use a filtered or partial unique index on another database, or make the column `NOT NULL` here.
- **Case-insensitive comparison.** `WHERE name = 'ann'` matches `'Ann'`. Code that depends on case must
  compare in another way.

## Dates and times

- `DATE` is stored as a `DateOnly`. Converting a `DATETIME` to `DATE` discards the time.
- `DATE` converted to `DATETIME` uses midnight.
- `TIME` is stored as whole seconds with no time zone. `TIME(0)` is accepted.
- Date and time strings are read with the invariant culture.
- `SYSDATETIME` and `GETDATE` return local time. `GETUTCDATE`, `SYSUTCDATETIME` and `NOW` return UTC.

## File-format compatibility

- The file format is version 2. This build reads versions 1 and 2 and writes version 2.
- A `DATE` column is written with type code 103. Older builds do not know this code, so reading such a table
  there is expected to fail. This is not tested against an older build.
- A `DATE` column written by an older build as `DateTime` is still a `DateTime` after loading. It is not
  converted.
- A file whose format version this build does not know cannot be opened. The error names the supported range.

Keep a copy of the file before you upgrade the library, and open upgraded files with the new build before
you share them with systems that still use the older one.

## Known limits

- There are no tablespaces, filegroups or storage options. The clauses that name them are accepted and ignored.
- There are no `IN (SELECT ...)` or scalar subqueries, set operations or the join types listed above. Plan queries that need them as
  two or more statements.
- A file-backed database may be open in multiple processes. Writers are serialized across processes; a process reloads the latest snapshot and log before writing, and refreshes reads when the snapshot or log changes. A read already in progress keeps its consistent in-memory view while another process commits. Named in-memory databases are described in [Connections and modes](02-connections-and-modes.md).
