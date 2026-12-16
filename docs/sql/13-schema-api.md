# 13. Schema API

Every SQL statement that changes a table has a matching C# method on the database. Use the methods when
the schema is built in code, and use SQL when the change comes from a script or user input. The two
routes make the same change and follow the same rules.

```csharp
using System.Data;
using Provident.Foundations.NetDb;

using var db = new Database();
db.Execute("CREATE TABLE customers (id INT PRIMARY KEY, name VARCHAR(50) NOT NULL)");
db.Execute("CREATE TABLE orders (id INT PRIMARY KEY, customer_id INT NULL, total INT NOT NULL)");

// Either the method or the statement adds the key; both have the same effect.
db.AddForeignKey(null, "orders", ["customer_id"], "customers", ["id"], Rule.Cascade);
```

```sql
ALTER TABLE orders ADD FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE;
```

Each schema method is one write. It runs all or nothing, or joins the write already in progress on the
thread. See [Transactions and durability](12-transactions-and-durability.md).

## Method to SQL

| C# method | SQL equivalent |
|-----------|----------------|
| `Add(DataTable)` | `CREATE TABLE` |
| `Clear()` | No single statement. Drops every table; a script can list them in `DROP TABLE a, b, c`. |
| `DropTable(table, cascade)` | `DROP TABLE [IF EXISTS] t [CASCADE \| RESTRICT]` |
| `RenameTable(table, newName)` | `ALTER TABLE t RENAME TO t2` |
| `AddColumn(table, column)` | `ALTER TABLE t ADD column_definition` |
| `DropColumn(table, column)` | `ALTER TABLE t DROP COLUMN c` |
| `RenameColumn(table, column, newName)` | `ALTER TABLE t RENAME COLUMN c TO c2` |
| `ChangeColumnType(table, column, type, maxLength)` | `ALTER TABLE t ALTER COLUMN c TYPE type` |
| `SetColumnNullable(table, column, allowNull)` | `ALTER TABLE t ALTER COLUMN c SET NOT NULL` or `DROP NOT NULL` |
| `SetColumnDefault(table, column, value)` | `ALTER TABLE t ALTER COLUMN c SET DEFAULT literal` or `DROP DEFAULT` |
| `SetPrimaryKey(table, name, columns)` | `ALTER TABLE t ADD [CONSTRAINT n] PRIMARY KEY (c, ...)` |
| `AddUnique(table, name, columns)` | `ALTER TABLE t ADD [CONSTRAINT n] UNIQUE (c, ...)` |
| `AddForeignKey(name, child, childColumns, parent, parentColumns, deleteRule, updateRule)` | `ALTER TABLE child ADD [CONSTRAINT n] FOREIGN KEY (c, ...) REFERENCES parent [(c, ...)] [ON DELETE rule] [ON UPDATE rule]` |
| `DropConstraint(table, name)` | `ALTER TABLE t DROP CONSTRAINT n` |
| `CreateIndex(name, table, unique, columns)` | `CREATE [UNIQUE] INDEX [name] ON t (c, ...)` |
| `DropIndex(name, table)` | `DROP INDEX [IF EXISTS] name [ON t]` |
| `SetDescription(table, column, text)` | `COMMENT ON TABLE t IS 'text'` or `COMMENT ON COLUMN t.c IS 'text'` |
| `GetDescription(table, column)` | No SQL statement. Read it from the API. |
| `GetIndexes(table)` | No SQL statement. Read it from the API. |
| `Count` and `TableNames` | No SQL statement. Read them from the API. |

## Reading the schema

```csharp
int tableCount = db.Count;
IReadOnlyList<string> names = db.TableNames;          // alphabetical, ignoring case

foreach ((string indexName, string[] columns) in db.GetIndexes("orders"))
{
	Console.WriteLine($"{indexName}: {string.Join(", ", columns)}");
}

string? note = db.GetDescription("orders", "total");  // null when there is none
```

`GetIndexes` lists only plain indexes. A unique index is a unique key on the table, and the primary key is
also a unique key.

## Names and defaults

- Table, column, constraint and index names are matched without regard to case, as unquoted SQL names are.
- A `null` name gets a generated name:

| Object | Generated name |
|--------|----------------|
| Primary key | `table_pkey` |
| Unique key | `table_columns_key` |
| Plain index | `table_columns_idx` |
| Foreign key | `child_columns_fkey` |

  The placeholders are the table and column names.

## Behaviour that differs from a plain SQL reading

- **`ChangeColumnType` on a column that holds data.** .NET cannot change the type of a `DataColumn` that
  has values. The method replaces the column with a new one in the same place, with the same name and
  settings. A `DataColumn` fetched before the change is no longer part of the table.
- **`ChangeColumnType` and nullability.** The method keeps the column's settings. In SQL, use the `TYPE`
  keyword, which keeps NOT NULL. A bare type without `TYPE` makes the column nullable:

  ```sql
  ALTER TABLE customers ALTER COLUMN name SET NOT NULL;
  ALTER TABLE customers ALTER COLUMN name TYPE VARCHAR(200);   -- still NOT NULL
  ALTER TABLE customers ALTER COLUMN name VARCHAR(200);        -- now nullable
  ```

- **`SetPrimaryKey`** makes its columns NOT NULL.
- **`AddForeignKey`** with `Rule.None` (the default) refuses a parent delete or key change while child rows
  refer to the parent row. It is the same as `NO ACTION`.
- **`DropIndex(name)` without a table** searches every table. It throws if more than one table has an
  index with that name. Pass the table name to avoid this.
- **`DropConstraint` on a foreign key** uses the referencing (child) table's name.
- **`SetColumnDefault`** converts the value to the column's type. Passing `null` or `DBNull` removes the
  default. A column that is an identity cannot have a default.
- **`SetDescription`** with `null` or an empty string removes the description, like `COMMENT ... IS NULL`.
- **Column rename** also renames the column in any plain index that names it.

## Where the metadata is kept

Plain indexes and descriptions are stored in each table's `ExtendedProperties`, because .NET has no
built-in place for them. A unique index is a `UniqueConstraint`.

- A plain index is stored under the key `Provident.Foundations.NetDb.Index:` followed by its name.
- A table description is stored under `Provident.Foundations.NetDb.Description`. A column description is
  stored under that key, then `:`, then the column name.

Use `GetIndexes` and `GetDescription` rather than reading these keys directly.

## Rules

- Call the schema methods on the database object. A method call is one write.
- Do not hold on to a `DataColumn` across a type change, because the change replaces the column.
- Put several related changes in one `Write`, so they succeed or fail together.
- Prefer `DropIndex(name, table)` with the table name when more than one table might have the same index name.
- Use `SetDescription` or `COMMENT ON` to describe tables and columns. Passing `null` or an empty string removes the description.
