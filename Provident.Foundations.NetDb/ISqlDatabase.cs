using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace Provident.Foundations.NetDb;

/// <summary>
/// Runs SQL scripts against a database.
/// </summary>
public interface ISqlDatabase
{
    /// <summary>
    /// Runs a script of SQL statements, all or nothing.
    /// </summary>
    /// <remarks>
    /// Statements (keywords are case-insensitive; <c>;</c> and <c>GO</c> between statements are optional):
    /// <code>
    /// CREATE TABLE [IF NOT EXISTS] t ( element [, element]... [,] ) [option]...
    ///   element  := column | tableKey
    ///   column   := name type columnKey...
    ///   type     := word [ VARYING | PRECISION ] [ ( n [, m] ) ] [ WITH | WITHOUT TIME ZONE ]
    ///   columnKey:= NULL | NOT NULL | IDENTITY [ ( seed, step ) ] | DEFAULT literal [ :: type ]...
    ///             | [CONSTRAINT n] PRIMARY KEY | [CONSTRAINT n] UNIQUE | [CONSTRAINT n] REFERENCES p [ ( c ) ] rule...
    ///             | [CONSTRAINT n] CHECK ( expression )
    ///   tableKey := [CONSTRAINT n] { PRIMARY KEY ( c, ... ) | UNIQUE ( c, ... ) | CHECK ( expression )
    ///             | FOREIGN KEY ( c, ... ) REFERENCES p [ ( c, ... ) ] rule... }
    ///   rule     := ON { DELETE | UPDATE } { CASCADE | SET NULL | SET DEFAULT | NO ACTION | RESTRICT }
    ///   option   := TABLESPACE n | WITH ( ... ) | ON filegroup | TEXTIMAGE_ON filegroup
    /// DROP TABLE [IF EXISTS] t [, t]... [CASCADE | RESTRICT]
    /// ALTER TABLE [ONLY] t action [, action]...
    ///   action   := ADD [COLUMN] column | ADD tableKey
    ///             | DROP [COLUMN | CONSTRAINT] [IF EXISTS] name [RESTRICT]
    ///             | ALTER [COLUMN] c { [SET DATA] TYPE type | SET NOT NULL | DROP NOT NULL
    ///                                | SET DEFAULT literal | DROP DEFAULT | type [NULL | NOT NULL] }
    ///             | MODIFY [COLUMN] column
    ///             | RENAME TO t2 | RENAME [COLUMN] c TO c2
    /// CREATE [UNIQUE] [CLUSTERED | NONCLUSTERED] INDEX [IF NOT EXISTS] [name] ON t [USING method]
    ///        ( c [ASC | DESC], ... ) [INCLUDE ( c, ... )] [option]...
    /// DROP INDEX [IF EXISTS] name [ON t] [CASCADE | RESTRICT]
    /// COMMENT ON { TABLE t | COLUMN t.c } IS 'text' | NULL
    /// INSERT [INTO] t [ ( c, ... ) ] [OUTPUT list]
    ///        { VALUES ( expr | DEFAULT, ... ) [, ( ... )]... | DEFAULT VALUES | SELECT ... } [RETURNING list]
    /// UPDATE t [[AS] alias] SET c = expr | DEFAULT [, ...]... [OUTPUT list] [WHERE condition] [RETURNING list]
    /// DELETE [FROM] t [[AS] alias] [OUTPUT list] [WHERE condition] [RETURNING list]
    /// TRUNCATE [TABLE] t
    /// SELECT ...  (see <see cref="Query"/>)
    /// SET ...  (read and ignored: SET NOCOUNT ON, SET IDENTITY_INSERT t ON, SET search_path = x, ...)
    /// </code>
    /// The whole script is parsed before any of it runs. The <c>CHECK</c> expressions and <c>::</c>
    /// casts are read and discarded. <c>COMMENT ON</c> saves a table's or column's description (see
    /// <see cref="IDatabaseSchema.GetDescription"/>). Unnamed keys and indexes get PostgreSQL-style
    /// names: <c>t_pkey</c>, <c>t_c_key</c>, <c>t_c_fkey</c>, <c>t_c_idx</c>. A comma that splits a
    /// column from its own keys (<c>SHORT, NOT NULL</c>) is tolerated.
    /// <c>ALTER TABLE ... ADD a INT, b INT</c> and <c>DROP COLUMN a, b</c> repeat the previous action;
    /// a bare <c>DROP name</c> drops the column of that name if there is one, otherwise the constraint.
    /// The SQL Server form <c>ALTER COLUMN c type</c> without <c>NOT NULL</c> makes the column nullable,
    /// as SQL Server does; so does <c>MODIFY</c>, except for primary key columns.
    /// The script is one write. Failures before persistence are rolled back when possible; see
    /// <see cref="ITransactionalDatabase.Write{T}"/> for committed or uncertain failure outcomes.
    /// Without a column list, INSERT fills every column, or every column but the identity when it
    /// gives one value fewer. An identity column also accepts a value given for it. Each row is
    /// checked against the keys as it changes, as PostgreSQL does, so <c>UPDATE t SET id = id + 1</c>
    /// fails if it passes through a duplicate on the way. OUTPUT lists may qualify columns with
    /// INSERTED and DELETED, as in SQL Server; RETURNING lists see the new values, except in DELETE.
    /// Expressions are described at <see cref="Query"/>.
    /// </remarks>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">
    /// The values of the script's <c>@name</c> (or <c>:name</c>, <c>$name</c>) parameters: a dictionary
    /// keyed by name, or an object whose properties are named for them, such as <c>new { id = 5 }</c>.
    /// Names ignore case and may include the @. A null value, or <see cref="DBNull"/>, is NULL.
    /// </param>
    /// <returns>
    /// The number of rows the script inserted, updated and deleted.
    /// </returns>
    /// <exception cref="FormatException">
    /// The script is malformed or uses something unsupported; the message starts with the line.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A statement cannot be carried out, such as dropping a table that does not exist or inserting
    /// a duplicate key; the message starts with the statement's line and
    /// <see cref="Exception.InnerException"/> holds the original error, if any.
    /// </exception>
    int Execute(string sql, object? parameters = null);

    /// <summary>
    /// Runs a script asynchronously, with cancellation observed before persistence begins.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameter values, as for <see cref="Execute"/>.</param>
    /// <param name="cancellationToken">Cancels parsing, lock waits, and execution before persistence.</param>
    /// <returns>The number of rows the script inserted, updated and deleted.</returns>
    Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a script, usually a single SELECT, and returns the rows it selects.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The script may hold any statements <see cref="Execute"/> runs. One made only of SELECTs runs
    /// under the read lock, alongside other readers; any other is one write, all or nothing.
    /// </para>
    /// <code>
    /// SELECT [DISTINCT] [TOP n | TOP ( expr )] item [, item]...
    ///   [FROM t [[AS] alias] [WITH ( hints )]]
    ///   [WHERE condition] [GROUP BY expr [, expr]...] [HAVING condition]
    ///   [ORDER BY { expr | alias | position } [ASC | DESC] [NULLS FIRST | NULLS LAST] [, ...]...]
    ///   [LIMIT n [OFFSET m] | [OFFSET m { ROW | ROWS }] [FETCH { FIRST | NEXT } [n] { ROW | ROWS } ONLY]]
    ///   item := * | t.* | expr [[AS] alias]
    /// </code>
    /// <para>
    /// Expressions have the usual operators (<c>OR AND NOT = &lt;&gt; != &lt; &lt;= &gt; &gt;= + - * / % ||</c>),
    /// IS [NOT] NULL, [NOT] BETWEEN, [NOT] IN ( list ), [NOT] LIKE, CASE, CAST, CONVERT and <c>::</c>,
    /// the aggregates COUNT, SUM, AVG, MIN and MAX, and common functions such as COALESCE, ISNULL,
    /// NULLIF, CONCAT, UPPER, LOWER, LEN, LENGTH, TRIM, SUBSTRING, LEFT, RIGHT, REPLACE, CHARINDEX, ABS,
    /// ROUND, FLOOR, CEILING, YEAR, MONTH, DAY, GETDATE, NOW, NEWID and SCOPE_IDENTITY. <c>NOW()</c>
    /// returns the current UTC time, like <c>SYSUTCDATETIME()</c>; <c>GETDATE()</c> returns local time.
    /// <c>DATE</c> columns and <c>CURRENT_DATE</c> use <see cref="DateOnly"/>; date strings are
    /// parsed with the invariant culture. Converting from a timestamp discards its time, converting
    /// to a timestamp uses midnight, and comparisons with a timestamp use midnight. Whole days may be
    /// added to or subtracted from a date. Previously stored DATE columns remain DateTime because their
    /// original SQL type was not retained; retype them explicitly to migrate them. Older readers cannot
    /// read the new DATE storage encoding.
    /// Time function calls are fixed when compiled for a statement. SQL <c>TIME</c> values are
    /// <see cref="Provident.Foundations.Common.Time"/> values with whole-second precision and no time zone;
    /// string values use invariant <c>HH:mm</c> or <c>HH:mm:ss</c> notation. <c>TIME(0)</c> is
    /// also accepted; fractional seconds, other precisions, time zones and out-of-range times are rejected.
    /// Comparisons with NULL are unknown,
    /// so <c>WHERE c = NULL</c> matches nothing. Text compares without regard to case,
    /// as the unique keys do, and LIKE ignores case too. NULLs sort first, as in SQL Server.
    /// INNER and LEFT joins are supported; RIGHT, FULL and CROSS joins, comma joins, IN and scalar subqueries and UNION are not supported yet.
    /// </para>
    /// </remarks>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameters' values, as for <see cref="Execute"/>.</param>
    /// <returns>
    /// A new table holding the rows of the last SELECT, or of the last OUTPUT or RETURNING clause;
    /// an empty table when there were none. It is not part of the database and belongs to the caller.
    /// Reference-type values may still be shared with database rows and must not be mutated in place.
    /// A plain column keeps its type; a computed one has the type of its values, or <see cref="object"/>.
    /// </returns>
    /// <exception cref="FormatException">
    /// The script is malformed or uses something unsupported; the message starts with the line.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A statement cannot be carried out; the message starts with its line.
    /// </exception>
    DataTable Query(string sql, object? parameters = null);

    /// <summary>
    /// Runs a script asynchronously, with cancellation observed while parsing, waiting for locks,
    /// and processing rows. Cancellation before persistence rolls back changes.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameter values, as for <see cref="Execute"/>.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The selected rows, or an empty table when there were none.</returns>
    Task<DataTable> QueryAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a script, as <see cref="Query"/> does, and returns the first value it selects.
    /// </summary>
    /// <param name="sql">The script, such as <c>SELECT COUNT(*) FROM t</c>.</param>
    /// <param name="parameters">The parameters' values, as for <see cref="Execute"/>.</param>
    /// <returns>
    /// The first column of the first row, or null when that is NULL or there are no rows.
    /// </returns>
    /// <exception cref="FormatException">
    /// The script is malformed or uses something unsupported; the message starts with the line.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A statement cannot be carried out; the message starts with its line.
    /// </exception>
    object? Scalar(string sql, object? parameters = null);

    /// <summary>
    /// Runs a script asynchronously and returns the first value it selects.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameter values, as for <see cref="Execute"/>.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The first column of the first row, or null when that is NULL or there are no rows.</returns>
    Task<object?> ScalarAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default);
}
