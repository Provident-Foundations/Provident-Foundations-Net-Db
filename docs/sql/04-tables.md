# 4. Tables

## CREATE TABLE

```sql
CREATE TABLE [IF NOT EXISTS] t (
	element [, element]... [,]
) [option]...

element  := column | tableKey
column   := name type columnKey...
type     := word [ VARYING | PRECISION ] [ ( n [, m] ) ] [ WITH | WITHOUT TIME ZONE ]
columnKey:= NULL | NOT NULL | IDENTITY [ ( seed, step ) ] | DEFAULT literal [ :: type ]...
		  | [CONSTRAINT n] PRIMARY KEY | [CONSTRAINT n] UNIQUE | [CONSTRAINT n] REFERENCES p [ ( c ) ] rule...
		  | [CONSTRAINT n] CHECK ( expression )
tableKey := [CONSTRAINT n] { PRIMARY KEY ( c, ... ) | UNIQUE ( c, ... ) | CHECK ( expression )
		  | FOREIGN KEY ( c, ... ) REFERENCES p [ ( c, ... ) ] rule... }
rule     := ON { DELETE | UPDATE } { CASCADE | SET NULL | SET DEFAULT | NO ACTION | RESTRICT }
option   := TABLESPACE n | WITH ( ... ) | ON filegroup | TEXTIMAGE_ON filegroup
```

The `TABLESPACE`, `WITH (...)`, and `ON filegroup` options are accepted for compatibility. The engine has no
tablespaces or filegroups.

```sql
CREATE TABLE orders (
	id INT PRIMARY KEY,
	customer_id INT NULL REFERENCES customers (id) ON DELETE CASCADE,
	total INT NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS audit_log (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	note NVARCHAR(200) NULL,
	CONSTRAINT audit_log_note_key UNIQUE (note)
);
```

### Identity columns

`IDENTITY` gives an integer column automatic values. `IDENTITY(seed, step)` sets the first value and the
increment; the default is `IDENTITY(1,1)`. After an insert, `SCOPE_IDENTITY()` returns the new value. See
[Functions and aggregates](10-functions-and-aggregates.md).

An identity column also accepts an explicit value in an `INSERT`.

### Default values

`DEFAULT` takes a literal. Functions are not allowed as defaults; `DEFAULT now()` is rejected.

```sql
CREATE TABLE tasks (
	id INT PRIMARY KEY,
	status VARCHAR(10) NOT NULL DEFAULT 'open',
	priority INT DEFAULT 3
);
INSERT INTO tasks (id) VALUES (1);
SELECT id, status, priority FROM tasks;   -- (1, 'open', 3)
```

A column that is not listed in an `INSERT` takes its default. A column with no default takes NULL.

### Column keys and nullability

A column that is not declared `NOT NULL` allows NULL. A primary key column never allows NULL.

Column-level and table-level keys can be mixed. The named form `CONSTRAINT n` sets the constraint's
name. Unnamed keys are given PostgreSQL-style names, described in [Indexes, keys, and comments](05-indexes-keys-and-comments.md).

### CHECK constraints

`CHECK (expression)` is read and then discarded. The engine does not enforce it.

```sql
CREATE TABLE readings (n INT CHECK (n > 0));
INSERT INTO readings (n) VALUES (-1);   -- accepted
```

Enforce the rule in application code until CHECK is supported.

## DROP TABLE

```sql
DROP TABLE [IF EXISTS] t [CASCADE]
```

Without `CASCADE`, dropping a table that another table refers to through a foreign key is an error.
`CASCADE` removes those foreign keys. It does not drop the tables that refer to the dropped table. Dropping a
table that does not exist is an error unless `IF EXISTS` is given.

```sql
DROP TABLE customers CASCADE;   -- invoices keeps its rows; its foreign key to customers is removed
```

## ALTER TABLE

```sql
ALTER TABLE t action [, action]...

action := ADD [COLUMN] column | ADD tableKey
		| DROP [COLUMN | CONSTRAINT] [IF EXISTS] name [RESTRICT]
		| ALTER [COLUMN] c { [SET DATA] TYPE type | SET NOT NULL | DROP NOT NULL
						   | SET DEFAULT literal | DROP DEFAULT | type [NULL | NOT NULL] }
		| MODIFY [COLUMN] column
		| RENAME TO t2 | RENAME [COLUMN] c TO c2
```

```sql
ALTER TABLE customers ADD COLUMN email VARCHAR(100) NULL;
ALTER TABLE customers RENAME COLUMN city TO town;
ALTER TABLE customers ALTER COLUMN name SET NOT NULL;
ALTER TABLE customers ALTER COLUMN email TYPE VARCHAR(200);
ALTER TABLE customers DROP COLUMN email;
ALTER TABLE customers RENAME TO clients;
```

Rules to know:

- `ADD a INT, b INT` and `DROP COLUMN a, b` repeat the previous action for each name. `DROP name` drops the
  column named `name` if there is one; otherwise it drops the constraint.
- `ALTER COLUMN c type` without `NOT NULL` makes the column nullable. `MODIFY` does the same, except for
  primary key columns.
- `ALTER COLUMN ... TYPE` changes the column's type. Retype a column to migrate values stored under an older
  type, as described in [Data types](03-data-types.md).
- `ALTER TABLE ... DROP ... CASCADE` is rejected with a `FormatException`. Drop the foreign keys that refer to
  the object first. See [Unsupported features](14-unsupported-and-compatibility.md).
