# 8. Joins

The engine supports two join types: `INNER JOIN` and `LEFT JOIN`. Both require an `ON` condition.

## Syntax

```sql
FROM t1 [AS a1]
	{ [INNER] JOIN | LEFT [OUTER] JOIN } t2 [AS a2] ON condition
	[ { [INNER] JOIN | LEFT [OUTER] JOIN } t3 [AS a3] ON condition ]...
```

`INNER` and `OUTER` are optional. `LEFT JOIN` and `LEFT OUTER JOIN` mean the same thing.

## INNER JOIN

An `INNER JOIN` keeps only the pairs of rows that satisfy the condition.

```sql
SELECT c.name, o.total
FROM customers c
INNER JOIN orders o ON o.customer_id = c.id
ORDER BY o.id;
-- Ann 10, Ann 20, Cy 5
```

Bob and Dee have no orders, and order 4 has no customer, so none of them appear.

## LEFT JOIN

A `LEFT JOIN` keeps every row from the left table. Where no matching row exists on the right, the right-hand
columns are NULL.

```sql
SELECT c.name, o.total
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
ORDER BY c.id, o.id;
-- Ann 10, Ann 20, Bob NULL, Cy 5, Dee NULL
```

## Chaining joins

More than one join can be used in the same `FROM` clause. Each join can refer to any table named before it.

```sql
CREATE TABLE regions (city VARCHAR(40) PRIMARY KEY, region VARCHAR(10) NOT NULL);
INSERT INTO regions (city, region) VALUES ('Leeds', 'North'), ('York', 'North');

SELECT c.name, o.total, r.region
FROM customers c
INNER JOIN orders o ON o.customer_id = c.id
LEFT JOIN regions r ON r.city = c.city
ORDER BY o.id;
-- Ann 10 North, Ann 20 North, Cy 5 North
```

## Column names

When two tables have a column with the same name, qualify it with the table alias, as `c.id` and `o.id` do above.

## Join types that are not supported

These join types raise an error:

- `RIGHT JOIN` and `FULL JOIN`
- `CROSS JOIN`
- Comma joins, such as `FROM a, b`
- A join without an `ON` condition

Rewrite a `RIGHT JOIN` as a `LEFT JOIN` with the tables in the other order. See
[Unsupported features](14-unsupported-and-compatibility.md).

## Rules

- A join condition is any expression that returns true or false. Rows where it is NULL do not match.
- `INNER JOIN` and `LEFT JOIN` can be mixed in one statement, as in the chained example.
