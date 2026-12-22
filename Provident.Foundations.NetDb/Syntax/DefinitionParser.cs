using Provident.Foundations.NetDb.Syntax.Actions;
using Provident.Foundations.NetDb.Syntax.Definitions;
using Provident.Foundations.NetDb.Syntax.Statements;
using System.Data;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses the statements that define the schema: CREATE TABLE, DROP TABLE, ALTER TABLE, CREATE INDEX,
/// DROP INDEX and COMMENT ON, with the column and key definitions they hold.
/// </summary>
/// <remarks>
/// Called by the script parser after it recognizes a schema statement, this class consumes
/// tokens and constructs the corresponding statement, column, and key syntax nodes. For example,
/// it turns <c>CREATE TABLE t (id INT)</c> into a table definition without executing it.
/// Each statement method starts just after the statement's first words; the grammar of each is at its
/// node type. Storage options (TABLESPACE, ON, TEXTIMAGE_ON, WITH ( ... )), CLUSTERED and CHECK are
/// read and dropped.
/// </remarks>
internal static class DefinitionParser
{
    /// <summary>
    /// Parses a CREATE TABLE.
    /// </summary>
    /// <remarks>
    /// A comma that splits a column from its own rules (<c>SHORT, NOT NULL</c>) is tolerated.
    /// </remarks>
    /// <param name="sql">The script, positioned after CREATE TABLE.</param>
    /// <param name="line">The line on which CREATE is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed, or names an unsupported type.
    /// </exception>
    public static CreateTableStatement ParseCreateTable(SqlTokenReader sql, int line)
    {
        bool ifNotExists = sql.Accept(SyntaxConstants.Keywords.If, SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Exists);
        string name = sql.ReadName();
        List<ColumnDefinition> columns = new List<ColumnDefinition>();
        List<KeyDefinition> keys = new List<KeyDefinition>();
        sql.Expect(SyntaxConstants.Tokens.OpenParenthesis);
        do
        {
            if (sql.PeekIs(SyntaxConstants.Tokens.CloseParenthesis))
            {
                break;
            }

            if (IsTableKey(sql))
            {
                if (ParseTableKey(sql) is { } key)
                {
                    keys.Add(key);
                }
            }
            else if (columns.Count > 0 && StartsConstraint(sql.Peek()))
            {
                columns[^1] = ParseConstraints(sql, columns[^1], keys);
            }
            else
            {
                columns.Add(ParseColumn(sql, keys));
            }
        } while (sql.Accept(SyntaxConstants.Tokens.Comma));
        if (!sql.Accept(SyntaxConstants.Tokens.CloseParenthesis))
        {
            throw sql.Error(columns.Count == 0
                ? string.Format(SyntaxConstants.Diagnostics.ExpectedOrButFound0, sql.Peek())
                : string.Format(SyntaxConstants.Diagnostics.ExpectedOrAfterColumn0ButFound1, columns[^1].Name, sql.Peek()));
        }

        SkipOptions(sql);
        return new CreateTableStatement(line, name, ifNotExists, columns, keys);
    }

    /// <summary>
    /// Parses a DROP TABLE.
    /// </summary>
    /// <param name="sql">The script, positioned after DROP TABLE.</param>
    /// <param name="line">The line on which DROP is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// A name is missing.
    /// </exception>
    public static DropTableStatement ParseDropTable(SqlTokenReader sql, int line)
    {
        bool ifExists = sql.Accept(SyntaxConstants.Keywords.If, SyntaxConstants.Keywords.Exists);
        List<string> names = new List<string>();
        do
        {
            names.Add(sql.ReadName());
        }
        while (sql.Accept(SyntaxConstants.Tokens.Comma));
        bool cascade = sql.Accept(SyntaxConstants.Keywords.Cascade);
        if (!cascade)
        {
            sql.Accept(SyntaxConstants.Keywords.Restrict);
        }

        return new DropTableStatement(line, names, ifExists, cascade);
    }

    /// <summary>
    /// Parses an ALTER TABLE.
    /// </summary>
    /// <param name="sql">The script, positioned after ALTER TABLE.</param>
    /// <param name="line">The line on which ALTER is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed or unsupported.
    /// </exception>
    public static AlterTableStatement ParseAlterTable(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.Only);
        string table = sql.ReadName();
        List<AlterTableAction> actions = new List<AlterTableAction>();
        string? repeat = null;
        do
        {
            string verb = sql.Peek().ToUpperInvariant() is SyntaxConstants.Keywords.Add or SyntaxConstants.Keywords.Drop or SyntaxConstants.Keywords.Alter or SyntaxConstants.Keywords.Modify or SyntaxConstants.Keywords.Rename
                ? sql.Next().ToUpperInvariant()
                : repeat ?? throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedAddDropAlterModifyOrRenameButFound0, sql.Peek()));
            int at = sql.Line;
            AlterTableAction? action = verb switch
            {
                SyntaxConstants.Keywords.Add => ParseAdd(sql, at),
                SyntaxConstants.Keywords.Drop => ParseDrop(sql, at),
                SyntaxConstants.Keywords.Alter => ParseAlterColumn(sql, at),
                SyntaxConstants.Keywords.Modify => ParseModify(sql, at),
                _ => ParseRename(sql, at),
            };
            if (action is not null)
            {
                actions.Add(action);
            }

            repeat = verb is SyntaxConstants.Keywords.Add or SyntaxConstants.Keywords.Drop ? verb : null;
        } while (sql.Accept(SyntaxConstants.Tokens.Comma));
        return new AlterTableStatement(line, table, actions);
    }

    /// <summary>
    /// Parses a CREATE INDEX.
    /// </summary>
    /// <param name="sql">The script, positioned after CREATE.</param>
    /// <param name="line">The line on which CREATE is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed, creates something other than an index, or is a partial index.
    /// </exception>
    public static CreateIndexStatement ParseCreateIndex(SqlTokenReader sql, int line)
    {
        bool unique = sql.Accept(SyntaxConstants.Keywords.Unique);
        SkipClustered(sql);
        if (!sql.Accept(SyntaxConstants.Keywords.Index))
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.UnsupportedStatementCreate0, sql.Peek()));
        }

        sql.Accept(SyntaxConstants.Keywords.Concurrently);
        bool ifNotExists = sql.Accept(SyntaxConstants.Keywords.If, SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Exists);
        string? name = sql.PeekIs(SyntaxConstants.Keywords.On) ? null : sql.ReadName();
        sql.Expect(SyntaxConstants.Keywords.On);
        sql.Accept(SyntaxConstants.Keywords.Only);
        string table = sql.ReadName();
        if (sql.Accept(SyntaxConstants.Keywords.Using))
        {
            sql.ReadName();
        }

        string[] columns = sql.ReadNameList();
        if (sql.Accept(SyntaxConstants.Keywords.Include))
        {
            sql.ReadNameList();
        }

        if (sql.PeekIs(SyntaxConstants.Keywords.Where))
        {
            throw sql.Error(SyntaxConstants.Diagnostics.PartialIndexesWhereAreNotSupported);
        }

        SkipOptions(sql);
        return new CreateIndexStatement(line, name, table, unique, columns, ifNotExists);
    }

    /// <summary>
    /// Parses a DROP INDEX.
    /// </summary>
    /// <param name="sql">The script, positioned after DROP INDEX.</param>
    /// <param name="line">The line on which DROP is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// A name is missing.
    /// </exception>
    public static DropIndexStatement ParseDropIndex(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.Concurrently);
        bool ifExists = sql.Accept(SyntaxConstants.Keywords.If, SyntaxConstants.Keywords.Exists);
        string name = sql.ReadName();
        string? table = sql.Accept(SyntaxConstants.Keywords.On) ? sql.ReadName() : null;
        if (!sql.Accept(SyntaxConstants.Keywords.Cascade))
        {
            sql.Accept(SyntaxConstants.Keywords.Restrict);
        }

        return new DropIndexStatement(line, name, table, ifExists);
    }

    /// <summary>
    /// Parses a COMMENT ON.
    /// </summary>
    /// <param name="sql">The script, positioned after COMMENT ON.</param>
    /// <param name="line">The line on which COMMENT is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed, or comments on something other than a table or column.
    /// </exception>
    public static CommentStatement ParseComment(SqlTokenReader sql, int line)
    {
        string kind = sql.Next().ToUpperInvariant();
        List<string> target = sql.ReadNameParts();
        sql.Expect(SyntaxConstants.Keywords.Is);
        string text = sql.Next();
        if (text[0] != '\'' && !text.Equals(SyntaxConstants.Keywords.Null, StringComparison.OrdinalIgnoreCase))
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedAQuotedCommentOrNullButFound0, text));
        }

        string? description = text[0] == '\'' ? SqlTokenReader.Unquote(text) : null;
        return kind switch
        {
            SyntaxConstants.Keywords.Table => new CommentStatement(line, target[^1], null, description),
            SyntaxConstants.Keywords.Column when target.Count >= 2 => new CommentStatement(line, target[^2], target[^1], description),
            _ => throw sql.Error(kind == SyntaxConstants.Keywords.Column ? SyntaxConstants.Diagnostics.CommentOnColumnNeedsTableColumn : string.Format(SyntaxConstants.Diagnostics.CommentOn0IsNotSupported, kind)),
        };
    }

    /// <summary>
    /// Parses FETCH { FIRST | NEXT } n { ROW | ROWS } [ONLY].
    /// </summary>
    /// <param name="sql">The script, positioned after FETCH.</param>
    /// <param name="line">The line on which FETCH is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    public static FetchStatement ParseFetch(SqlTokenReader sql, int line)
    {
        bool first = sql.Accept(SyntaxConstants.Keywords.First);
        if (!first && !sql.Accept(SyntaxConstants.Keywords.Next))
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedFirstOrNextAfterFetchButFound0, sql.Peek()));
        }

        string count = sql.Next();
        if (!int.TryParse(count, out int rows) || rows < 0)
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedANumberOfRowsAfterFetchButFound0, count));
        }

        if (!sql.Accept(SyntaxConstants.Keywords.Rows) && !sql.Accept(SyntaxConstants.Keywords.Row))
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedRowOrRowsButFound0, sql.Peek()));
        }

        sql.Accept(SyntaxConstants.Keywords.Only);
        return new FetchStatement(line, first, rows);
    }

    /// <summary>
    /// Parses ALTER TABLE's ADD action.
    /// </summary>
    /// <param name="sql">The script, positioned after ADD.</param>
    /// <param name="line">The line on which the action starts.</param>
    /// <returns>
    /// The action, or null for ADD CHECK.
    /// </returns>
    private static AlterTableAction? ParseAdd(SqlTokenReader sql, int line)
    {
        if (!sql.Accept(SyntaxConstants.Keywords.Column) && IsTableKey(sql))
        {
            return ParseTableKey(sql) is { } key ? new AddKeyAction(line, key) : null;
        }

        List<KeyDefinition> keys = new List<KeyDefinition>();
        return new AddColumnAction(line, ParseColumn(sql, keys), keys);
    }

    /// <summary>
    /// Parses ALTER TABLE's DROP action.
    /// </summary>
    /// <param name="sql">The script, positioned after DROP.</param>
    /// <param name="line">The line on which the action starts.</param>
    /// <returns>
    /// The action.
    /// </returns>
    private static DropAction ParseDrop(SqlTokenReader sql, int line)
    {
        DropTarget target = sql.Accept(SyntaxConstants.Keywords.Constraint) ? DropTarget.Constraint : sql.Accept(SyntaxConstants.Keywords.Column) ? DropTarget.Column : DropTarget.Either;
        bool ifExists = sql.Accept(SyntaxConstants.Keywords.If, SyntaxConstants.Keywords.Exists);
        string name = sql.ReadName();
        if (sql.PeekIs(SyntaxConstants.Keywords.Cascade))
        {
            throw sql.Error(SyntaxConstants.Diagnostics.DropCascadeIsNotSupportedDropTheDependentKeysFirst);
        }

        sql.Accept(SyntaxConstants.Keywords.Restrict);
        return new DropAction(line, name, target, ifExists);
    }

    /// <summary>
    /// Parses ALTER TABLE's ALTER COLUMN action, in its PostgreSQL and SQL Server forms.
    /// </summary>
    /// <param name="sql">The script, positioned after ALTER.</param>
    /// <param name="line">The line on which the action starts.</param>
    /// <returns>
    /// The action.
    /// </returns>
    private static AlterTableAction ParseAlterColumn(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.Column);
        string column = sql.ReadName();
        if (sql.Accept(SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Data, SyntaxConstants.Keywords.Type) || sql.Accept(SyntaxConstants.Keywords.Type))
        {
            ColumnType type = TypeParser.Parse(sql);
            if (sql.PeekIs(SyntaxConstants.Keywords.Using))
            {
                throw sql.Error(SyntaxConstants.Diagnostics.AlterColumnUsingIsNotSupported);
            }

            return new ChangeColumnTypeAction(line, column, type, null);
        }
        if (sql.Accept(SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Null))
        {
            return new SetNullabilityAction(line, column, false);
        }

        if (sql.Accept(SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Null))
        {
            return new SetNullabilityAction(line, column, true);
        }

        if (sql.Accept(SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Default))
        {
            return new SetDefaultAction(line, column, ReadDefault(sql));
        }

        if (sql.Accept(SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Default))
        {
            return new SetDefaultAction(line, column, SyntaxConstants.Keywords.Null);
        }

        ColumnType sqlServerType = TypeParser.Parse(sql);
        bool allowNull = !sql.Accept(SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Null);
        if (allowNull)
        {
            sql.Accept(SyntaxConstants.Keywords.Null);
        }

        return new ChangeColumnTypeAction(line, column, sqlServerType, allowNull);
    }

    /// <summary>
    /// Parses ALTER TABLE's MODIFY action.
    /// </summary>
    /// <param name="sql">The script, positioned after MODIFY.</param>
    /// <param name="line">The line on which the action starts.</param>
    /// <returns>
    /// The action.
    /// </returns>
    private static ModifyColumnAction ParseModify(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.Column);
        List<KeyDefinition> keys = new List<KeyDefinition>();
        return new ModifyColumnAction(line, ParseColumn(sql, keys), keys);
    }

    /// <summary>
    /// Parses ALTER TABLE's RENAME action.
    /// </summary>
    /// <param name="sql">The script, positioned after RENAME.</param>
    /// <param name="line">The line on which the action starts.</param>
    /// <returns>
    /// The action.
    /// </returns>
    private static AlterTableAction ParseRename(SqlTokenReader sql, int line)
    {
        if (sql.Accept(SyntaxConstants.Keywords.To))
        {
            return new RenameTableAction(line, sql.ReadName());
        }

        sql.Accept(SyntaxConstants.Keywords.Column);
        string column = sql.ReadName();
        sql.Expect(SyntaxConstants.Keywords.To);
        return new RenameColumnAction(line, column, sql.ReadName());
    }

    /// <summary>
    /// Parses a column's definition.
    /// </summary>
    /// <param name="sql">The script, positioned at the column's name.</param>
    /// <param name="keys">Receives the keys the column declares.</param>
    /// <returns>
    /// The definition.
    /// </returns>
    private static ColumnDefinition ParseColumn(SqlTokenReader sql, List<KeyDefinition> keys)
    {
        int line = sql.Line;
        string name = sql.ReadName();
        return ParseConstraints(sql, new ColumnDefinition(line, name, TypeParser.Parse(sql)), keys);
    }

    /// <summary>
    /// Parses the rules and keys that follow a column's type, or that continue it after a stray comma.
    /// </summary>
    /// <param name="sql">The script, positioned at the first rule or key, if any.</param>
    /// <param name="column">The column so far.</param>
    /// <param name="keys">Receives the keys.</param>
    /// <returns>
    /// The column with the rules applied, in the order written.
    /// </returns>
    private static ColumnDefinition ParseConstraints(SqlTokenReader sql, ColumnDefinition column, List<KeyDefinition> keys)
    {
        string[] columns = [column.Name];
        for (string? name = null; ; name = null)
        {
            if (sql.Accept(SyntaxConstants.Keywords.Constraint))
            {
                name = sql.ReadName();
            }

            int line = sql.Line;
            if (sql.Accept(SyntaxConstants.Keywords.Null))
            {
                column = column with
                {
                    AllowNull = true
                };
            }
            else if (sql.Accept(SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Null))
            {
                column = column with
                {
                    AllowNull = false
                };
            }
            else if (sql.Accept(SyntaxConstants.Keywords.Identity))
            {
                List<string> seedStep = sql.ReadArgs();
                column = column with
                {
                    Identity = true,
                    AllowNull = false,
                    Increment = seedStep.Count == 2 ? (sql.ReadInteger(seedStep[0]), sql.ReadInteger(seedStep[1])) : column.Increment,
                };
            }
            else if (sql.Accept(SyntaxConstants.Keywords.Default))
            {
                column = column with
                {
                    Default = ReadDefault(sql)
                };
            }
            else if (sql.Accept(SyntaxConstants.Keywords.Primary, SyntaxConstants.Keywords.Key))
            {
                SkipClustered(sql);
                keys.Add(new PrimaryKeyDefinition(line, name, columns));
            }
            else if (sql.Accept(SyntaxConstants.Keywords.Unique))
            {
                SkipClustered(sql);
                keys.Add(new UniqueKeyDefinition(line, name, columns));
            }
            else if (sql.Accept(SyntaxConstants.Keywords.Check))
            {
                sql.SkipGroup();
            }
            else if (sql.Accept(SyntaxConstants.Keywords.References))
            {
                keys.Add(ParseReferences(sql, line, name, columns));
            }
            else if (name is not null)
            {
                throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedAConstraintAfterConstraint0ButFound1, name, sql.Peek()));
            }
            else
            {
                return column;
            }
        }
    }

    /// <summary>
    /// Tells whether a token starts one of a column's rules or keys rather than a new column.
    /// </summary>
    /// <param name="token">The token; quoted names never match.</param>
    /// <returns>
    /// True for NULL, NOT, IDENTITY, DEFAULT, PRIMARY, UNIQUE, CONSTRAINT, CHECK and REFERENCES.
    /// </returns>
    private static bool StartsConstraint(string token) =>
        token.ToUpperInvariant() is SyntaxConstants.Keywords.Null or SyntaxConstants.Keywords.Not or SyntaxConstants.Keywords.Identity or SyntaxConstants.Keywords.Default or SyntaxConstants.Keywords.Primary or SyntaxConstants.Keywords.Unique
            or SyntaxConstants.Keywords.Constraint or SyntaxConstants.Keywords.Check or SyntaxConstants.Keywords.References;

    /// <summary>
    /// Tells whether the script is at a table-level key, as opposed to a column or a key that
    /// continues the previous column.
    /// </summary>
    /// <param name="sql">The script, positioned at an element of a column list.</param>
    /// <returns>
    /// True for FOREIGN KEY, CHECK, and PRIMARY KEY or UNIQUE followed by a column list, each
    /// possibly after CONSTRAINT name.
    /// </returns>
    private static bool IsTableKey(SqlTokenReader sql)
    {
        int at = sql.PeekIs(SyntaxConstants.Keywords.Constraint) ? 2 : 0;
        int list = sql.PeekIs(SyntaxConstants.Keywords.Clustered, at + 2) || sql.PeekIs(SyntaxConstants.Keywords.Nonclustered, at + 2) ? at + 3 : at + 2;
        int uniqueList = sql.PeekIs(SyntaxConstants.Keywords.Clustered, at + 1) || sql.PeekIs(SyntaxConstants.Keywords.Nonclustered, at + 1) ? at + 2 : at + 1;
        return sql.PeekIs(SyntaxConstants.Keywords.Foreign, at) || sql.PeekIs(SyntaxConstants.Keywords.Check, at)
               || (sql.PeekIs(SyntaxConstants.Keywords.Primary, at) && sql.PeekIs(SyntaxConstants.Keywords.Key, at + 1) && sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, list))
               || (sql.PeekIs(SyntaxConstants.Keywords.Unique, at) && sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, uniqueList));
    }

    /// <summary>
    /// Parses a table-level key.
    /// </summary>
    /// <param name="sql">The script, positioned at the key (see <see cref="IsTableKey"/>).</param>
    /// <returns>
    /// The key, or null for CHECK.
    /// </returns>
    private static KeyDefinition? ParseTableKey(SqlTokenReader sql)
    {
        int line = sql.Line;
        string? name = sql.Accept(SyntaxConstants.Keywords.Constraint) ? sql.ReadName() : null;
        if (sql.Accept(SyntaxConstants.Keywords.Primary, SyntaxConstants.Keywords.Key))
        {
            SkipClustered(sql);
            return new PrimaryKeyDefinition(line, name, sql.ReadNameList());
        }
        if (sql.Accept(SyntaxConstants.Keywords.Unique))
        {
            SkipClustered(sql);
            return new UniqueKeyDefinition(line, name, sql.ReadNameList());
        }
        if (sql.Accept(SyntaxConstants.Keywords.Foreign, SyntaxConstants.Keywords.Key))
        {
            string[] columns = sql.ReadNameList();
            sql.Expect(SyntaxConstants.Keywords.References);
            return ParseReferences(sql, line, name, columns);
        }
        sql.Expect(SyntaxConstants.Keywords.Check);
        sql.SkipGroup();
        return null;
    }

    /// <summary>
    /// Parses what follows REFERENCES.
    /// </summary>
    /// <param name="sql">The script, positioned after REFERENCES.</param>
    /// <param name="line">The line on which the key is declared.</param>
    /// <param name="name">The key's name, or null.</param>
    /// <param name="columns">The child's columns.</param>
    /// <returns>
    /// The foreign key.
    /// </returns>
    private static ForeignKeyDefinition ParseReferences(SqlTokenReader sql, int line, string? name, IReadOnlyList<string> columns)
    {
        string parent = sql.ReadName();
        string[]? parentColumns = sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis) ? sql.ReadNameList() : null;
        Rule onDelete = Rule.None, onUpdate = Rule.None;
        while (sql.Accept(SyntaxConstants.Keywords.On))
        {
            bool delete = sql.Accept(SyntaxConstants.Keywords.Delete);
            if (!delete)
            {
                sql.Expect(SyntaxConstants.Keywords.Update);
            }

            Rule rule = sql.Accept(SyntaxConstants.Keywords.Cascade) ? Rule.Cascade
                : sql.Accept(SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Null) ? Rule.SetNull
                : sql.Accept(SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Default) ? Rule.SetDefault
                : sql.Accept(SyntaxConstants.Keywords.No, SyntaxConstants.Keywords.Action) || sql.Accept(SyntaxConstants.Keywords.Restrict) ? Rule.None
                : throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedCascadeSetNullSetDefaultNoActionOrRestrictButFound0, sql.Peek()));
            if (delete)
            {
                onDelete = rule;
            }
            else
            {
                onUpdate = rule;
            }
        }
        return new ForeignKeyDefinition(line, name, columns, parent, parentColumns, onDelete, onUpdate);
    }

    /// <summary>
    /// Reads a default: a literal, which may be signed, wrapped in any number of parentheses, and
    /// followed by PostgreSQL-style casts (<c>'days'::character varying</c>), which are dropped.
    /// </summary>
    /// <param name="sql">The script, positioned at the literal.</param>
    /// <returns>
    /// The literal as written, sign included: <c>'text'</c>, <c>-5</c>, <c>NULL</c>, ...
    /// </returns>
    /// <exception cref="FormatException">
    /// The default is not a literal.
    /// </exception>
    private static string ReadDefault(SqlTokenReader sql)
    {
        int depth = 0;
        while (sql.Accept(SyntaxConstants.Tokens.OpenParenthesis))
        {
            depth++;
        }

        string raw = sql.Next();
        if (raw is SyntaxConstants.Tokens.Minus or SyntaxConstants.Tokens.Plus)
        {
            raw = raw == SyntaxConstants.Tokens.Minus ? SyntaxConstants.Tokens.Minus + sql.Next() : sql.Next();
        }

        if (sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis))
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.FunctionDefaultsSuchAs0AreNotSupported, raw));
        }

        while (depth > 0 || sql.PeekIs(SyntaxConstants.Tokens.DoubleColon))
        {
            if (sql.Accept(SyntaxConstants.Tokens.DoubleColon))
            {
                TypeParser.Skip(sql);
            }
            else
            {
                sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
                depth--;
            }
        }
        if (raw is SyntaxConstants.Tokens.CloseParenthesis or SyntaxConstants.Tokens.Comma or SyntaxConstants.Tokens.Semicolon or SyntaxConstants.Tokens.DoubleColon || raw[0] is '[' or '"')
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedAValueButFound0, raw));
        }

        return raw;
    }

    /// <summary>
    /// Reads the storage options that may follow a table's or index's column list, and discards
    /// them: TABLESPACE, ON and TEXTIMAGE_ON with a name, and WITH ( ... ).
    /// </summary>
    /// <param name="sql">The script, positioned after the column list.</param>
    private static void SkipOptions(SqlTokenReader sql)
    {
        while (true)
        {
            if (sql.Accept(SyntaxConstants.Keywords.Tablespace) || sql.Accept(SyntaxConstants.Keywords.On) || sql.Accept(SyntaxConstants.Keywords.TextimageOn))
            {
                sql.ReadName();
            }
            else if (sql.PeekIs(SyntaxConstants.Keywords.With) && sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, 1))
            {
                sql.Next();
                sql.SkipGroup();
            }
            else
            {
                return;
            }
        }
    }

    /// <summary>
    /// Reads SQL Server's optional CLUSTERED or NONCLUSTERED, which changes nothing here.
    /// </summary>
    /// <param name="sql">The script.</param>
    private static void SkipClustered(SqlTokenReader sql)
    {
        if (!sql.Accept(SyntaxConstants.Keywords.Clustered))
        {
            sql.Accept(SyntaxConstants.Keywords.Nonclustered);
        }
    }
}
