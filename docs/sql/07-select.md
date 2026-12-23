# 7. SELECT

## Syntax

```sql
SELECT [DISTINCT | ALL] [TOP n | TOP (expr)] item [, item]...
	[FROM t [AS alias] [WITH (hint, ...)]
		[{ [INNER] JOIN | LEFT [OUTER] JOIN } t [AS alias] ON condition]...]
	[WHERE condition]
	[GROUP BY expr [, expr]...]
	[HAVING condition]
	[ORDER BY expr [ASC | DESC] [NULLS { FIRST | LAST }] [, ...]]
	[LIMIT n [OFFSET m] | [OFFSET m { ROW | ROWS }] [FETCH { FIRST | NEXT } [n] { ROW | ROWS } ONLY]]

item := * | alias.* | expr [[AS] alias]
```

A `SELECT` without `FROM` is allowed, which is useful for evaluating expressions:

```sql
SELECT 1 + 2 * 3;   -- 7
```

## Choosing columns

`*` returns every column of the table. `alias.*` returns every column of one table, which matters when a
join brings in more than one table. Each item may be given a name with `AS`.

```sql
SELECT name AS customer FROM customers;
SELECT c.* FROM customers c WHERE c.id = 1;
```

## Filtering

`WHERE` keeps the rows for which the condition is true. Rows where it is NULL are not kept. Equality
predicates on the leading column of an index can use the index to narrow candidates; simple equality
joins can do the same for an indexed column on the joined table. The full condition is still checked.
See [Indexes, keys, and comments](05-indexes-keys-and-comments.md) and
[Expressions and operators](09-expressions.md) for how NULL behaves.

```sql
SELECT name FROM customers WHERE city IS NOT NULL;
```

## Row limits and paging

`TOP n` returns the first `n` rows of the sorted result. `LIMIT n [OFFSET m]` and
`OFFSET m ROWS FETCH NEXT n ROWS ONLY` page through the result in the PostgreSQL and SQL-standard styles.
`OFFSET` and `FETCH` may each be used alone, as Entity Framework writes them for `Skip` and `Take`; `FETCH FIRST ROW ONLY`
without a count fetches one row.

```sql
SELECT TOP 2 name FROM customers ORDER BY name;                    -- Ann, Bob
SELECT name FROM customers ORDER BY name LIMIT 2 OFFSET 1;         -- Bob, Cy
SELECT name FROM customers ORDER BY id OFFSET 2 ROWS FETCH NEXT 1 ROWS ONLY;   -- Cy
SELECT name FROM customers ORDER BY name FETCH FIRST 2 ROWS ONLY;               -- Ann, Bob
```

## DISTINCT

`DISTINCT` removes duplicate rows from the result. `COUNT(DISTINCT expr)` counts the distinct non-NULL values of
an expression.

```sql
SELECT DISTINCT city FROM customers ORDER BY city;          -- NULL, Leeds, York
SELECT COUNT(DISTINCT city) FROM customers;                  -- 2
```

## ORDER BY

`ORDER BY` accepts column names, expressions, output aliases, and column positions. `ASC` is the default.

```sql
SELECT name AS n FROM customers ORDER BY n DESC;            -- by alias
SELECT name, city FROM customers ORDER BY 2, 1;             -- by position
```

### NULL ordering

By default, NULL values sort first in ascending order and last in descending order. `NULLS FIRST` and
`NULLS LAST` override this for each column.

```sql
SELECT name FROM customers ORDER BY city, name;          -- Dee first (NULL city)
SELECT name FROM customers ORDER BY city DESC, name;     -- Dee last
```

## GROUP BY and HAVING

`GROUP BY` combines rows that share the same values. `HAVING` filters the groups after they are formed. Use
`WHERE` to filter rows before grouping.

```sql
SELECT city, COUNT(*) AS n FROM customers GROUP BY city HAVING COUNT(*) > 1;   -- Leeds, 2
```

Aggregate functions and their result types are described in
[Functions and aggregates](10-functions-and-aggregates.md).

## Table hints

A `WITH (...)` list after a table name is accepted and ignored, so SQL Server code that uses hints such as
`NOLOCK` runs unchanged. The hint has no effect.

```sql
SELECT name FROM customers WITH (NOLOCK);
```

## Rules

- A `SELECT` returns a detached table. Changing the result does not change the stored rows.
- A subquery is allowed as a table in `FROM` or `JOIN`; see [Joins](08-joins.md). In expressions only
  `EXISTS (SELECT ...)` and `NOT EXISTS (SELECT ...)` are supported, in `WHERE`, `HAVING`, `ON`, the select list and
  so on; its subquery may refer to columns of the statement around it. `IN (SELECT ...)` and scalar subqueries are not
  supported. See [Unsupported features](14-unsupported-and-compatibility.md).
- Use `ORDER BY` whenever the order of the rows matters.
