# 10. Functions and aggregates

## Scalar functions

Scalar functions return one value for each row. Function names are case-insensitive.

| Group | Functions |
|-------|-----------|
| NULL handling | `COALESCE(a, b, ...)`, `ISNULL(a, b)`, `IFNULL(a, b)`, `NVL(a, b)`, `NULLIF(a, b)` |
| Text | `CONCAT(a, b, ...)`, `UPPER`, `UCASE`, `LOWER`, `LCASE`, `LEN`, `LENGTH`, `CHAR_LENGTH`, `TRIM`, `LTRIM`, `RTRIM`, `SUBSTRING(s, start, n)`, `SUBSTR`, `LEFT(s, n)`, `RIGHT(s, n)`, `REPLACE(s, from, to)`, `CHARINDEX(find, s)` |
| Numeric | `ABS`, `ROUND(x, digits)`, `FLOOR`, `CEILING`, `CEIL` |
| Date parts | `YEAR`, `MONTH`, `DAY` |
| Current time | `GETDATE()`, `SYSDATETIME()`, `CURRENT_TIMESTAMP`, `LOCALTIMESTAMP` (local time); `NOW()`, `GETUTCDATE()`, `SYSUTCDATETIME()` (UTC) |
| Identity | `SCOPE_IDENTITY()`, `@@IDENTITY`, `LASTVAL()`, `LAST_INSERT_ROWID()`, `LAST_INSERT_ID()` |
| Unique IDs | `NEWID()`, `GEN_RANDOM_UUID()` |

Each function call is fixed when the statement is compiled, so `NOW()` gives one value for the whole statement.

```sql
SELECT UPPER('abc'), SUBSTRING('database', 1, 4), LEFT('database', 4), REPLACE('a-b-c', '-', '+');
-- ABC, data, data, a+b+c

SELECT CHARINDEX('b', 'abc'), LEN('abc   ');    -- 2, 3 (LEN ignores trailing spaces)
SELECT ROUND(2.567, 2), FLOOR(2.9), CEILING(2.1), ABS(-3);   -- 2.57, 2, 3, 3
SELECT LOWER('ABC'), RTRIM('ab  '), RIGHT('database', 4), TRIM('  xy  ');   -- abc, ab, base, xy
```

`SUBSTRING` and `CHARINDEX` count characters from 1.

### NULL handling

Most functions return NULL when any argument is NULL. These functions are the exceptions:

- `COALESCE` returns the first argument that is not NULL.
- `ISNULL`, `IFNULL`, and `NVL` return the second argument when the first is NULL.
- `CONCAT` skips NULL arguments.

```sql
SELECT COALESCE(NULL, 'x');                -- x
SELECT CONCAT('a', NULL, 'b');             -- ab
SELECT NULLIF('a', 'a');                   -- NULL
SELECT 'a' || 'b';                         -- ab
```

`NULLIF(a, b)` returns NULL when the two arguments are equal.

### Identity values

`SCOPE_IDENTITY()` and its aliases return the identity value of the row most recently inserted by the same
script. Call it in the same script, after the insert.

```sql
INSERT INTO customers (name) VALUES ('Eve');
SELECT SCOPE_IDENTITY();                   -- 5
```

### Date and time

```sql
SELECT YEAR(CAST('2024-03-15' AS DATE));   -- 2024
SELECT MONTH(CAST('2024-03-15' AS DATE));  -- 3
SELECT DAY(CAST('2024-03-15' AS DATE));    -- 15
```

`GETDATE()` returns local time. `NOW()` and `GETUTCDATE()` return UTC. Store UTC when values must be compared
across time zones.

## Aggregate functions

Aggregates combine the rows of a group. Without `GROUP BY`, the whole table is one group.

| Function | Result type |
|----------|-------------|
| `COUNT(*)`, `COUNT(expr)`, `COUNT(DISTINCT expr)` | `int` |
| `SUM(int)` | `long` |
| `AVG(int)` | `decimal` |
| `MIN(expr)`, `MAX(expr)` | the type of `expr`; works on text too |

`COUNT(*)` counts every row.

```sql
SELECT COUNT(*), SUM(id), AVG(id), MIN(name), MAX(id) FROM customers;
-- 4 (int), 10 (long), 2.5 (decimal), Ann (text), 4 (int)
```

## Rules

- Use `GROUP BY` and `HAVING` to filter on aggregates. See [SELECT](07-select.md#group-by-and-having).
- Only the functions in the tables above are documented on this page.
