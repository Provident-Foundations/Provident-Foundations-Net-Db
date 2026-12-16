# 11. Parameters and scripts

## Parameters

A statement can use parameters in place of literal values. Three forms are accepted: `@name`, `:name`, and `$name`.
Pass the values as a dictionary or as an anonymous object.

```sql
SELECT name FROM customers WHERE id = @id;
SELECT name FROM customers WHERE id = :id;
SELECT name FROM customers WHERE id = $id;
```

```csharp
db.Scalar("SELECT name FROM customers WHERE id = @id", new Dictionary<string, object?> { ["id"] = 2 });   // "Bob"
db.Scalar("SELECT name FROM customers WHERE id = :id", new { id = 2 });                                 // "Bob"
db.Scalar("SELECT name FROM customers WHERE id = $id", new { id = 2 });                                 // "Bob"
```

The three forms are interchangeable. Use one style throughout a statement.

## Statement separators

Statements are separated by `;`. `GO` also separates statements, as in SQL Server.

```sql
SELECT 1 GO SELECT 2;                      -- Scalar returns 2
```

## Return values

`Execute` returns the number of rows changed, summed over every statement in the script. `Query` returns the
result of the last statement that produced one. `Scalar` returns the first column of the first row of that same
result, or NULL when there are no rows.

```sql
SELECT 1 GO SELECT 2;                      -- Scalar: 2
```

## SET statements

`SET` statements are read and ignored. This lets scripts written for SQL Server run unchanged.

```sql
SET NOCOUNT ON; SELECT 1;                  -- Scalar: 1
```

## Script atomicity

A script is parsed in full before any statement runs. If a statement fails at run time, the statements before it
in the same script are rolled back.

```sql
INSERT INTO customers (name) VALUES ('Zed');
INSERT INTO customers (id, name) VALUES (1, 'Dup');   -- fails: id 1 already exists
```

After the failure, the `Zed` row is not present. The customers table still holds its original four rows.

A syntax error anywhere in the script means nothing runs.

## Rules

- Keywords are case-insensitive. Text comparisons ignore case (see [Expressions](09-expressions.md)).
- A quoted identifier, `[name]` or `"name"`, can use a reserved word. See
  [Appendix A: Reserved words](appendix-a-reserved-words.md).
- Pass parameters, not string concatenation, when a value comes from outside the program.
