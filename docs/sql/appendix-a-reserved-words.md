# Appendix A. Reserved words

The parser keeps a fixed set of 58 words. It treats each one as the end of an expression or a clause.
A word in this set cannot be used as a bare column name, table name, or alias. The set is not a full
list of SQL keywords. Words such as `KEY`, `PRIMARY`, `TABLE`, `NULL`, and `TRUE` are not in it, and the
parser handles them by position.

Matching is case-insensitive, so `select` and `SELECT` are the same word.

| | | | |
|---|---|---|---|
| `ALL` | `ALTER` | `AND` | `AS` |
| `ASC` | `BETWEEN` | `BY` | `COMMENT` |
| `CREATE` | `CROSS` | `DEFAULT` | `DELETE` |
| `DESC` | `DISTINCT` | `DROP` | `ELSE` |
| `END` | `ESCAPE` | `EXCEPT` | `FETCH` |
| `FROM` | `FULL` | `GO` | `GROUP` |
| `HAVING` | `ILIKE` | `IN` | `INNER` |
| `INSERT` | `INTERSECT` | `INTO` | `IS` |
| `JOIN` | `LEFT` | `LIKE` | `LIMIT` |
| `NOT` | `NULLS` | `OFFSET` | `ON` |
| `OR` | `ORDER` | `OUTER` | `OUTPUT` |
| `RETURNING` | `RIGHT` | `ROWS` | `SELECT` |
| `SET` | `THEN` | `TRUNCATE` | `UNION` |
| `UPDATE` | `USING` | `VALUES` | `WHEN` |
| `WHERE` | `WITH` | | |

## Using a reserved word as a name

Put the name in square brackets or in double quotes. Both forms are accepted for table names, column names,
and aliases.

```sql
CREATE TABLE [order] ([select] INT PRIMARY KEY, "from" VARCHAR(10) NULL);
INSERT INTO [order] ([select], "from") VALUES (1, 'x');
SELECT [select], "from" FROM [order];   -- 1, x
```

Quoting is only needed where the parser would otherwise stop at the word. If a statement fails with a
`FormatException` at a name, quote that name.

## Rules

- The list is fixed. It cannot be changed from the application.
- `GO` is also a statement separator in scripts. See [Parameters and scripts](11-parameters-and-scripts.md).
- Use `[name]` or `"name"` in a script that must run on another database. Both forms are accepted here.
