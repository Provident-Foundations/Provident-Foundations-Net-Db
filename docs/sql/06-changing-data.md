# 6. Changing data

## INSERT

```sql
INSERT [INTO] t [ ( c, ... ) ] [OUTPUT list]
	{ VALUES ( expr | DEFAULT, ... ) [, ( ... )]... | DEFAULT VALUES | SELECT ... } [RETURNING list]
```

`VALUES` takes one or more rows. A column that is not listed takes its default, or NULL when it has none.
`DEFAULT` in a value position uses the column's default. `DEFAULT VALUES` inserts one row made entirely of
defaults.

```sql
INSERT INTO customers (name, city) VALUES ('Eve', 'Bath'), ('Finn', NULL);
INSERT INTO notes DEFAULT VALUES;
INSERT INTO notes (note) VALUES (DEFAULT);
```

### INSERT ... SELECT

An `INSERT` can take its rows from a `SELECT`. The return value is the number of rows inserted.

```sql
CREATE TABLE archive (id INT PRIMARY KEY, name VARCHAR(50) NOT NULL);
INSERT INTO archive (id, name) SELECT id, name FROM customers WHERE city = 'Leeds';   -- 2 rows
```

### RETURNING

`RETURNING` sends back the inserted row, so the caller gets generated values such as identity numbers without a
second query. Use `Query` to read it; `Execute` only returns the count.

```sql
INSERT INTO customers (name) VALUES ('Eve') RETURNING id, name;   -- (5, 'Eve')
```

## UPDATE

```sql
UPDATE t [AS alias] SET c = expr | DEFAULT [, ...]
	[OUTPUT list] [WHERE condition] [RETURNING list]
```

`UPDATE` returns the number of rows changed. `SET` accepts `DEFAULT` to reset a column to its default, and a
table alias can be used in `WHERE`.

```sql
UPDATE customers SET city = 'Leeds' WHERE city IS NULL;                    -- 1 row
UPDATE tasks AS t SET status = DEFAULT WHERE t.id = 1;                     -- resets to 'open'
```

### OUTPUT with DELETED and INSERTED

`OUTPUT` returns values from the rows that were changed. `DELETED.column` is the value before the change and
`INSERTED.column` is the value after it. Use the `AS` form to name the returned columns.

```sql
UPDATE customers SET city = 'Bath' OUTPUT DELETED.city AS old_city, INSERTED.city AS new_city WHERE id = 1;
-- old_city = 'Leeds', new_city = 'Bath'
```

## DELETE

```sql
DELETE [FROM] t [AS alias] [OUTPUT list] [WHERE condition] [RETURNING list]
```

`DELETE` returns the number of rows removed. Use `OUTPUT DELETED.column` to return the values of the removed rows.

```sql
DELETE FROM customers WHERE id = 4;                                        -- 1 row
DELETE FROM customers AS c OUTPUT DELETED.name WHERE c.city IS NULL;       -- returns 'Dee'
```

Rows that are referenced by a foreign key are handled by the rule on that key. See
[Indexes, keys, and comments](05-indexes-keys-and-comments.md#keys).

## TRUNCATE

```sql
TRUNCATE [TABLE] t
```

`TRUNCATE` removes every row in the table. The table and its definition stay in place.

```sql
TRUNCATE TABLE customers;
```

## Key checks

Primary key, unique, and foreign key rules are checked as each row changes, not once at the end of the
statement. Because of this, a single `UPDATE` can fail even when the final result would be valid.

```sql
CREATE TABLE slots (n INT PRIMARY KEY);
INSERT INTO slots (n) VALUES (1), (2);
UPDATE slots SET n = n + 1;   -- fails: 1 becomes 2 while 2 still exists
```

The failed statement changes no rows. The table still holds 1 and 2.

## Rules

- `Execute` returns the number of rows affected. `Query` returns the rows named in `OUTPUT` or `RETURNING`.
- `OUTPUT` goes before `VALUES`, `WHERE`, or `RETURNING`. `RETURNING` goes last.
- A statement that fails changes no rows. The failed `UPDATE` above is an example.
- `UPDATE ... FROM` is not supported. See [Unsupported features](14-unsupported-and-compatibility.md).
