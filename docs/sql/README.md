# NetDb SQL Reference

This reference describes the SQL language and the options supported by `Provident.Foundations.NetDb`,
the in-process database engine. It covers what the engine accepts, what each statement does, the
values it returns, and what it rejects.

The reference is written in Markdown. `build.ps1` produces HTML and Word (DOCX) copies from the same
files. The Markdown is the source of truth.

## Contents

| # | Page | Covers |
|---|------|--------|
| 1 | [Getting started](01-getting-started.md) | Creating a database, running statements, reading results |
| 2 | [Connections and modes](02-connections-and-modes.md) | Connection strings, in-memory and file databases, durability settings |
| 3 | [Data types](03-data-types.md) | SQL type names, .NET types, lengths, and the TIME and DATE types |
| 4 | [Tables](04-tables.md) | `CREATE TABLE`, `ALTER TABLE`, `DROP TABLE`, column keys |
| 5 | [Indexes, keys, and comments](05-indexes-keys-and-comments.md) | `CREATE INDEX`, `DROP INDEX`, constraints, `COMMENT ON` |
| 6 | [Changing data](06-changing-data.md) | `INSERT`, `UPDATE`, `DELETE`, `TRUNCATE`, `OUTPUT`, `RETURNING` |
| 7 | [SELECT](07-select.md) | Projection, filtering, grouping, ordering, paging |
| 8 | [Joins](08-joins.md) | `INNER JOIN` and `LEFT JOIN` |
| 9 | [Expressions and operators](09-expressions.md) | Operators, precedence, NULL rules, `CASE`, `CAST`, `LIKE` |
| 10 | [Functions and aggregates](10-functions-and-aggregates.md) | Built-in scalar functions and aggregates, with result types |
| 11 | [Parameters and scripts](11-parameters-and-scripts.md) | Parameter syntax, statement separators, `SET`, script rules |
| 12 | [Transactions and durability](12-transactions-and-durability.md) | Script atomicity, locking, checkpoints, backups |
| 13 | [Schema API](13-schema-api.md) | `IDatabaseSchema` methods and their SQL equivalents |
| 14 | [Unsupported features and compatibility](14-unsupported-and-compatibility.md) | What is rejected, and where the dialect differs from SQL Server or PostgreSQL |
| A | [Appendix A: Reserved words](appendix-a-reserved-words.md) | Words the parser treats as keywords |
| B | [Appendix B: Glossary](appendix-b-glossary.md) | Terms used in this reference |
| - | [Examples matrix](examples-matrix.md) | Each documented example mapped to the test that runs it |

## Conventions

- Keywords are shown in upper case. They are case-insensitive in the engine.
- In syntax blocks, `[ ]` marks an optional part, `{ a | b }` marks a choice, and `...` marks a
  repeatable part. Those characters are notation only; do not type them.
- Each example is run by `SqlReferenceExamplesTests` in the library's test project. When an example
  changes, its test changes with it.
- Examples use the sample database below unless the page says otherwise.
- Anything not listed as supported is rejected with an error. See
  [Unsupported features](14-unsupported-and-compatibility.md).

## The sample database

Most examples run against this script. It creates two tables, `customers` and `orders`, with four
customers and four orders. Order 4 has no customer, and customer Dee has no city.

```sql
CREATE TABLE customers (
	id INT IDENTITY(1,1) PRIMARY KEY,
	name VARCHAR(50) NOT NULL,
	city VARCHAR(40) NULL
);
INSERT INTO customers (name, city) VALUES ('Ann', 'Leeds'), ('Bob', 'Leeds'), ('Cy', 'York'), ('Dee', NULL);

CREATE TABLE orders (id INT PRIMARY KEY, customer_id INT NULL, total INT NOT NULL);
INSERT INTO orders (id, customer_id, total) VALUES (1, 1, 10), (2, 1, 20), (3, 3, 5), (4, NULL, 7);
```

| id | name | city |
|----|------|------|
| 1 | Ann | Leeds |
| 2 | Bob | Leeds |
| 3 | Cy | York |
| 4 | Dee | *(NULL)* |

| id | customer_id | total |
|----|-------------|-------|
| 1 | 1 | 10 |
| 2 | 1 | 20 |
| 3 | 3 | 5 |
| 4 | *(NULL)* | 7 |
