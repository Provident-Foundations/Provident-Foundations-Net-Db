# 5. Indexes, keys, and comments

## CREATE INDEX

```sql
CREATE [UNIQUE] [CLUSTERED | NONCLUSTERED] INDEX [IF NOT EXISTS] [name] ON t [USING method]
	   ( c [ASC | DESC], ... ) [INCLUDE ( c, ... )] [option]...
```

```sql
CREATE UNIQUE INDEX ix_customers_name ON customers (name);
CREATE NONCLUSTERED INDEX ix_orders_total ON orders (total DESC) INCLUDE (customer_id);
CREATE INDEX ON customers (city);   -- named customers_city_idx
```

A `UNIQUE` index rejects a second row with the same key. Text keys compare without regard to case, so
`'ANN'` is a duplicate of `'Ann'`.

```sql
CREATE UNIQUE INDEX ix_customers_name ON customers (name);
INSERT INTO customers (name) VALUES ('Ann');   -- error: duplicate key
```

The `CLUSTERED`, `NONCLUSTERED`, `USING`, `ASC`, `DESC`, `INCLUDE`, and `option` parts are read and then
dropped. They are accepted so that scripts written for other servers run unchanged. Equality predicates on
the first column of an index (or key) use a cached in-memory lookup; the lookup is rebuilt after row changes.
Other index features, including ordering and covering columns, do not affect query execution.

Indexes are not partial. `CREATE INDEX ... WHERE` is rejected; see [Unsupported features](14-unsupported-and-compatibility.md).

## DROP INDEX

```sql
DROP INDEX [IF EXISTS] name [ON t] [CASCADE | RESTRICT]
```

```sql
DROP INDEX ix_customers_name ON customers;
```

The `ON t` part is optional.

## Naming of unnamed keys and indexes

When a key or index has no name, the engine gives it a PostgreSQL-style name. The table name comes first.

| Object | Pattern | Example |
|--------|---------|---------|
| Primary key | `t_pkey` | `customers_pkey` |
| Unique key | `t_c_key` | `customers_name_key` |
| Foreign key | `t_c_fkey` | `invoices_customer_id_fkey` |
| Index | `t_c_idx` | `customers_city_idx` |

The pattern shows a single column. Names for several columns are not covered here, so give an object a
name if you need to know it. `GetIndexes(table)` lists the indexes and their names.

```sql
CREATE INDEX ON customers (city);
```

After this statement the index is named `customers_city_idx`.

```sql
ALTER TABLE customers DROP CONSTRAINT customers_pkey;
INSERT INTO customers (id, name) VALUES (1, 'Dup');   -- accepted: the primary key is gone
```

`DROP CONSTRAINT` removes a primary key or a unique key by name.

## Keys

| Key | Column form | Table form |
|-----|-------------|------------|
| Primary key | `id INT PRIMARY KEY` | `PRIMARY KEY (a, b)` |
| Unique | `name VARCHAR(50) UNIQUE` | `UNIQUE (a, b)` |
| Foreign key | `customer_id INT REFERENCES customers (id)` | `FOREIGN KEY (customer_id) REFERENCES customers (id)` |

A primary key column never allows NULL. A unique key allows one NULL in a column, and a second NULL is a
duplicate. PostgreSQL, by contrast, allows many NULLs in a unique key.

Foreign keys accept `ON DELETE` and `ON UPDATE` rules: `CASCADE`, `SET NULL`, `SET DEFAULT`, `NO ACTION`,
and `RESTRICT`.

```sql
CREATE TABLE invoices (
	id INT PRIMARY KEY,
	customer_id INT REFERENCES customers (id) ON DELETE CASCADE
);
INSERT INTO invoices (id, customer_id) VALUES (1, 1), (2, 3);
DELETE FROM customers WHERE id = 1;   -- invoice 1 is deleted too
```

To drop a table that a foreign key refers to, see [DROP TABLE](04-tables.md#drop-table).

## COMMENT ON

A table or column can carry a description. The description is saved with the database and is read with
`GetDescription`.

```sql
COMMENT ON TABLE customers IS 'People who buy';
COMMENT ON COLUMN customers.city IS 'Home city';
COMMENT ON TABLE customers IS NULL;   -- removes the table's description
```

The text is a single-quoted string. `NULL` removes the description. Descriptions are kept in the database
file, so they survive a reopen.

Using the API:

```csharp
db.SetDescription("customers", null, "People who buy");     // table
db.SetDescription("customers", "city", "Home city");        // column
string? text = db.GetDescription("customers", "city");
```

Pass `null` for the text to remove a description.

## Rules to know

- A unique index or key is checked on every insert and update, and when it is created. Creating a unique
  index on a table that already holds duplicates fails.
- The `INCLUDE` list is read and dropped; it does not change results.
