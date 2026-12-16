# 3. Data types

Each SQL type name maps to a .NET type. The name is read by the type parser, so any spelling in the
table below works in `CREATE TABLE`, `ALTER TABLE`, and `CAST` or `CONVERT`.

## Type names

| .NET type | SQL names accepted |
|-----------|--------------------|
| `long` | `LONG`, `BIGINT`, `INT8` |
| `int` | `INT`, `INTEGER`, `INT4` |
| `short` | `SHORT`, `SMALLINT`, `INT2` |
| `byte` | `BYTE`, `TINYINT` |
| `bool` | `BOOL`, `BOOLEAN`, `BIT` |
| `decimal` | `DECIMAL`, `NUMERIC`, `MONEY` |
| `float` | `FLOAT`, `REAL`, `FLOAT4` |
| `double` | `DOUBLE`, `DOUBLE PRECISION`, `FLOAT8` |
| `string` | `STRING`, `VARCHAR`, `NVARCHAR`, `CHAR`, `NCHAR`, `TEXT`, `NTEXT`, `CHARACTER VARYING` |
| `DateTime` | `DATETIME`, `DATETIME2`, `SMALLDATETIME`, `TIMESTAMP`, `TIMESTAMPTZ` |
| `DateOnly` | `DATE` |
| `Provident.Foundations.Common.Time` | `TIME`, `TIME(0)` |
| `Guid` | `GUID`, `UNIQUEIDENTIFIER`, `UUID` |

Note that `FLOAT` and `REAL` are 32-bit `float` values, as in C#, not the SQL meaning of `FLOAT` as a
64-bit value. Use `DOUBLE` or `FLOAT8` for a 64-bit value.

```sql
CREATE TABLE measurements (
	id BIGINT PRIMARY KEY,
	label NVARCHAR(100) NOT NULL,
	reading DOUBLE PRECISION,
	price DECIMAL(10, 2),
	taken_at DATETIME2,
	taken_on DATE,
	at_time TIME,
	sensor UNIQUEIDENTIFIER
);
```

## Lengths and precision

- For text types, the length in parentheses becomes the column's maximum length. `VARCHAR(50)` allows
  up to 50 characters. `MAX` removes the limit, as in `NVARCHAR(MAX)`.
- Precision and scale, as in `DECIMAL(10, 2)`, are read and then dropped. A `DECIMAL` column holds a
  .NET `decimal`, with the precision that type supports.

## Date and time types

- `DATE` columns hold `DateOnly` values. Date strings such as
  `'2024-03-15'` are parsed with the invariant culture.
- `DATETIME`-family columns hold `DateTime` values. Converting a timestamp to `DATE` discards its time.
  Converting a `DATE` to a timestamp uses midnight.
- Whole days can be added to or subtracted from a date.
- `TIME` holds a `Provident.Foundations.Common.Time`, with whole-second precision and no time zone. Text
  values use `HH:mm` or `HH:mm:ss`. `TIME(0)` is also accepted. Fractional seconds and time zones are
  rejected.

```sql
SELECT YEAR(CAST('2024-03-15' AS DATE));                  -- 2024
SELECT CAST('13:45' AS TIME) = CAST('13:45:00' AS TIME);  -- true
```

Earlier versions stored `DATE` columns as `DateTime`, and the original SQL type was not kept. Such columns
remain `DateTime`. Change them explicitly with `ALTER COLUMN ... TYPE DATE` to migrate them. Older
readers cannot read the newer `DATE` storage encoding.

`TIME WITH TIME ZONE` and `TIMESTAMP WITH TIME ZONE` syntax is not supported. `TIMESTAMPTZ` is accepted as
a name for `DateTime`. See [Unsupported features](14-unsupported-and-compatibility.md).

## Conversions

`CAST(expr AS type)`, `CONVERT(type, expr)`, and `expr::type` convert values. A conversion that
cannot be done raises an error. Text values are parsed with the invariant culture.

```sql
SELECT CAST('42' AS INT);        -- 42
SELECT '42'::INT;                -- 42
SELECT CONVERT(INT, '7');        -- 7
```

## Null values

Every column allows NULL unless it is declared `NOT NULL` or is a primary key. See
[Expressions and operators](09-expressions.md) for how NULL behaves in comparisons.
