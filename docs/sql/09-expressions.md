# 9. Expressions and operators

An expression is a value built from literals, column names, parameters, operators, functions, `CASE`, and
`CAST`. Expressions appear in the select list, in `WHERE`, `HAVING`, `ON`, `ORDER BY`, `SET`, and `VALUES`.

## Operators

| Group | Operators |
|-------|-----------|
| Logical | `NOT`, `AND`, `OR` |
| Comparison | `=`, `<>`, `!=`, `<`, `<=`, `>`, `>=` |
| Arithmetic | `+`, `-`, `*`, `/`, `%` (remainder) |
| Text | `\|\|` (concatenation) |
| Null test | `IS NULL`, `IS NOT NULL` |
| Range and list | `[NOT] BETWEEN a AND b`, `[NOT] IN (...)` |
| Pattern | `[NOT] LIKE`, `[NOT] ILIKE`, with optional `ESCAPE` |
| Conditional | `CASE ... END` |
| Conversion | `CAST(x AS type)`, `CONVERT(type, x)`, `x::type` |

`<>` and `!=` mean the same thing.

```sql
SELECT COUNT(*) FROM customers WHERE city <> 'Leeds';    -- 1
SELECT COUNT(*) FROM customers WHERE city != 'Leeds';    -- 1
SELECT COUNT(*) FROM customers WHERE city IS NOT NULL;   -- 3
```

## Precedence

`*`, `/` and `%` bind more tightly than `+` and `-`. `NOT` applies to the result of the comparison after it.

```sql
SELECT 1 + 2 * 3;             -- 7
SELECT 7 % 3;                 -- 1
SELECT NOT 1 = 2;             -- true
```

Use parentheses whenever the order matters. They are never wrong.

## NULL rules

A comparison with NULL is neither true nor false, so the row is not returned. This includes `=` and `<>`.
To test for NULL, use `IS NULL` or `IS NOT NULL`.

```sql
SELECT COUNT(*) FROM customers WHERE city = NULL;        -- 0: matches nothing
SELECT COUNT(*) FROM customers WHERE city IS NULL;       -- 1
```

Other NULL rules are in [Functions and aggregates](10-functions-and-aggregates.md). In `ORDER BY`, NULL values
sort first in ascending order and last in descending order. See [SELECT](07-select.md#order-by).

## BETWEEN, IN, and LIKE

`BETWEEN` includes both ends. `IN` tests against a list of values.

```sql
SELECT COUNT(*) FROM customers WHERE id BETWEEN 2 AND 3;                -- 2
SELECT COUNT(*) FROM customers WHERE name IN ('Ann', 'Dee');            -- 2
```

`LIKE` matches a pattern. `%` matches any run of characters and `_` matches one character. Matching ignores
case, so `LIKE` and `ILIKE` behave the same.

```sql
SELECT COUNT(*) FROM customers WHERE name LIKE 'a%';                    -- 1 (Ann)
```

`ESCAPE` names a character that makes the next `%` or `_` a literal.

```sql
SELECT 'discount 50%' LIKE '%50!%' ESCAPE '!';                          -- true
```

## CASE

`CASE` returns the value of the first `WHEN` that is true. Without a match and without `ELSE`, the result is NULL.

```sql
SELECT name,
	CASE WHEN city IS NULL THEN 'unknown' WHEN city = 'York' THEN 'north' ELSE 'south' END AS area
FROM customers
ORDER BY id;
-- Ann south, Bob south, Cy north, Dee unknown
```

## CAST, CONVERT, and ::

The three forms convert a value to a type. The target type names are listed in
[Data types](03-data-types.md).

```sql
SELECT CAST('42' AS INT);        -- 42
SELECT '42'::INT;                -- 42
SELECT CONVERT(INT, '7');        -- 7
SELECT CAST('abc' AS INT);       -- error: the text is not a number
```

A value that cannot be converted raises an error. It does not become NULL.

## Text comparison

Text comparisons ignore case. This applies to `=`, `<>`, `LIKE`, and unique keys on text columns.

```sql
SELECT COUNT(*) FROM customers WHERE name = 'ANN';    -- 1
```

## Times and dates

Dates and times can be compared after conversion. A `TIME` value has whole seconds only, so `13:45` and `13:45:00` are equal.

```sql
SELECT CAST('13:45' AS TIME) = CAST('13:45:00' AS TIME);   -- true
SELECT YEAR(CAST('2024-03-15' AS DATE));                    -- 2024
```

## Rules

- `||` joins text. Use `CONCAT` when a NULL argument should be skipped rather than making the result NULL.
- A parameter can stand wherever a literal can. See [Parameters and scripts](11-parameters-and-scripts.md).
