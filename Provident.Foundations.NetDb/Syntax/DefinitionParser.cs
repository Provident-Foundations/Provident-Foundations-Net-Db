using System.Data;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses the statements that define the schema: CREATE TABLE, DROP TABLE, ALTER TABLE, CREATE INDEX,
/// DROP INDEX and COMMENT ON, with the column and key definitions they hold.
/// </summary>
/// <remarks>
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
        bool ifNotExists = sql.Accept("IF", "NOT", "EXISTS");
        string name = sql.ReadName();
        List<ColumnDefinition> columns = new List<ColumnDefinition>();
        List<KeyDefinition> keys = new List<KeyDefinition>();
        sql.Expect("(");
        do
        {
            if (sql.PeekIs(")"))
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
        } while (sql.Accept(","));
        if (!sql.Accept(")"))
        {
            throw sql.Error(columns.Count == 0
                ? $"Expected ',' or ')' but found '{sql.Peek()}'."
                : $"Expected ',' or ')' after column '{columns[^1].Name}' but found '{sql.Peek()}'.");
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
        bool ifExists = sql.Accept("IF", "EXISTS");
        List<string> names = new List<string>();
        do
        {
            names.Add(sql.ReadName());
        }
        while (sql.Accept(","));
        bool cascade = sql.Accept("CASCADE");
        if (!cascade)
        {
            sql.Accept("RESTRICT");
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
        sql.Accept("ONLY");
        string table = sql.ReadName();
        List<AlterTableAction> actions = new List<AlterTableAction>();
        string? repeat = null;
        do
        {
            string verb = sql.Peek().ToUpperInvariant() is "ADD" or "DROP" or "ALTER" or "MODIFY" or "RENAME"
                ? sql.Next().ToUpperInvariant()
                : repeat ?? throw sql.Error($"Expected ADD, DROP, ALTER, MODIFY or RENAME but found '{sql.Peek()}'.");
            int at = sql.Line;
            AlterTableAction? action = verb switch
            {
                "ADD" => ParseAdd(sql, at),
                "DROP" => ParseDrop(sql, at),
                "ALTER" => ParseAlterColumn(sql, at),
                "MODIFY" => ParseModify(sql, at),
                _ => ParseRename(sql, at),
            };
            if (action is not null)
            {
                actions.Add(action);
            }

            repeat = verb is "ADD" or "DROP" ? verb : null;
        } while (sql.Accept(","));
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
        bool unique = sql.Accept("UNIQUE");
        SkipClustered(sql);
        if (!sql.Accept("INDEX"))
        {
            throw sql.Error($"Unsupported statement CREATE {sql.Peek()}.");
        }

        sql.Accept("CONCURRENTLY");
        bool ifNotExists = sql.Accept("IF", "NOT", "EXISTS");
        string? name = sql.PeekIs("ON") ? null : sql.ReadName();
        sql.Expect("ON");
        sql.Accept("ONLY");
        string table = sql.ReadName();
        if (sql.Accept("USING"))
        {
            sql.ReadName();
        }

        string[] columns = sql.ReadNameList();
        if (sql.Accept("INCLUDE"))
        {
            sql.ReadNameList();
        }

        if (sql.PeekIs("WHERE"))
        {
            throw sql.Error("Partial indexes (WHERE) are not supported.");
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
        sql.Accept("CONCURRENTLY");
        bool ifExists = sql.Accept("IF", "EXISTS");
        string name = sql.ReadName();
        string? table = sql.Accept("ON") ? sql.ReadName() : null;
        if (!sql.Accept("CASCADE"))
        {
            sql.Accept("RESTRICT");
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
        sql.Expect("IS");
        string text = sql.Next();
        if (text[0] != '\'' && !text.Equals("NULL", StringComparison.OrdinalIgnoreCase))
        {
            throw sql.Error($"Expected a 'quoted' comment or NULL but found '{text}'.");
        }

        string? description = text[0] == '\'' ? SqlTokenReader.Unquote(text) : null;
        return kind switch
        {
            "TABLE" => new CommentStatement(line, target[^1], null, description),
            "COLUMN" when target.Count >= 2 => new CommentStatement(line, target[^2], target[^1], description),
            _ => throw sql.Error(kind == "COLUMN" ? "COMMENT ON COLUMN needs table.column." : $"COMMENT ON {kind} is not supported."),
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
        bool first = sql.Accept("FIRST");
        if (!first && !sql.Accept("NEXT"))
        {
            throw sql.Error($"Expected FIRST or NEXT after FETCH but found '{sql.Peek()}'.");
        }

        string count = sql.Next();
        if (!int.TryParse(count, out int rows) || rows < 0)
        {
            throw sql.Error($"Expected a number of rows after FETCH but found '{count}'.");
        }

        if (!sql.Accept("ROWS") && !sql.Accept("ROW"))
        {
            throw sql.Error($"Expected ROW or ROWS but found '{sql.Peek()}'.");
        }

        sql.Accept("ONLY");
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
        if (!sql.Accept("COLUMN") && IsTableKey(sql))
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
        DropTarget target = sql.Accept("CONSTRAINT") ? DropTarget.Constraint : sql.Accept("COLUMN") ? DropTarget.Column : DropTarget.Either;
        bool ifExists = sql.Accept("IF", "EXISTS");
        string name = sql.ReadName();
        if (sql.PeekIs("CASCADE"))
        {
            throw sql.Error("DROP ... CASCADE is not supported; drop the dependent keys first.");
        }

        sql.Accept("RESTRICT");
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
        sql.Accept("COLUMN");
        string column = sql.ReadName();
        if (sql.Accept("SET", "DATA", "TYPE") || sql.Accept("TYPE"))
        {
            ColumnType type = TypeParser.Parse(sql);
            if (sql.PeekIs("USING"))
            {
                throw sql.Error("ALTER COLUMN ... USING is not supported.");
            }

            return new ChangeColumnTypeAction(line, column, type, null);
        }
        if (sql.Accept("SET", "NOT", "NULL"))
        {
            return new SetNullabilityAction(line, column, false);
        }

        if (sql.Accept("DROP", "NOT", "NULL"))
        {
            return new SetNullabilityAction(line, column, true);
        }

        if (sql.Accept("SET", "DEFAULT"))
        {
            return new SetDefaultAction(line, column, ReadDefault(sql));
        }

        if (sql.Accept("DROP", "DEFAULT"))
        {
            return new SetDefaultAction(line, column, "NULL");
        }

        ColumnType sqlServerType = TypeParser.Parse(sql);
        bool allowNull = !sql.Accept("NOT", "NULL");
        if (allowNull)
        {
            sql.Accept("NULL");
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
        sql.Accept("COLUMN");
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
        if (sql.Accept("TO"))
        {
            return new RenameTableAction(line, sql.ReadName());
        }

        sql.Accept("COLUMN");
        string column = sql.ReadName();
        sql.Expect("TO");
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
            if (sql.Accept("CONSTRAINT"))
            {
                name = sql.ReadName();
            }

            int line = sql.Line;
            if (sql.Accept("NULL"))
            {
                column = column with
                {
                    AllowNull = true
                };
            }
            else if (sql.Accept("NOT", "NULL"))
            {
                column = column with
                {
                    AllowNull = false
                };
            }
            else if (sql.Accept("IDENTITY"))
            {
                List<string> seedStep = sql.ReadArgs();
                column = column with
                {
                    Identity = true,
                    AllowNull = false,
                    Increment = seedStep.Count == 2 ? (sql.ReadInteger(seedStep[0]), sql.ReadInteger(seedStep[1])) : column.Increment,
                };
            }
            else if (sql.Accept("DEFAULT"))
            {
                column = column with
                {
                    Default = ReadDefault(sql)
                };
            }
            else if (sql.Accept("PRIMARY", "KEY"))
            {
                SkipClustered(sql);
                keys.Add(new PrimaryKeyDefinition(line, name, columns));
            }
            else if (sql.Accept("UNIQUE"))
            {
                SkipClustered(sql);
                keys.Add(new UniqueKeyDefinition(line, name, columns));
            }
            else if (sql.Accept("CHECK"))
            {
                sql.SkipGroup();
            }
            else if (sql.Accept("REFERENCES"))
            {
                keys.Add(ParseReferences(sql, line, name, columns));
            }
            else if (name is not null)
            {
                throw sql.Error($"Expected a constraint after CONSTRAINT {name} but found '{sql.Peek()}'.");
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
        token.ToUpperInvariant() is "NULL" or "NOT" or "IDENTITY" or "DEFAULT" or "PRIMARY" or "UNIQUE"
            or "CONSTRAINT" or "CHECK" or "REFERENCES";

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
        int at = sql.PeekIs("CONSTRAINT") ? 2 : 0;
        int list = sql.PeekIs("CLUSTERED", at + 2) || sql.PeekIs("NONCLUSTERED", at + 2) ? at + 3 : at + 2;
        int uniqueList = sql.PeekIs("CLUSTERED", at + 1) || sql.PeekIs("NONCLUSTERED", at + 1) ? at + 2 : at + 1;
        return sql.PeekIs("FOREIGN", at) || sql.PeekIs("CHECK", at)
               || (sql.PeekIs("PRIMARY", at) && sql.PeekIs("KEY", at + 1) && sql.PeekIs("(", list))
               || (sql.PeekIs("UNIQUE", at) && sql.PeekIs("(", uniqueList));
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
        string? name = sql.Accept("CONSTRAINT") ? sql.ReadName() : null;
        if (sql.Accept("PRIMARY", "KEY"))
        {
            SkipClustered(sql);
            return new PrimaryKeyDefinition(line, name, sql.ReadNameList());
        }
        if (sql.Accept("UNIQUE"))
        {
            SkipClustered(sql);
            return new UniqueKeyDefinition(line, name, sql.ReadNameList());
        }
        if (sql.Accept("FOREIGN", "KEY"))
        {
            string[] columns = sql.ReadNameList();
            sql.Expect("REFERENCES");
            return ParseReferences(sql, line, name, columns);
        }
        sql.Expect("CHECK");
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
        string[]? parentColumns = sql.PeekIs("(") ? sql.ReadNameList() : null;
        Rule onDelete = Rule.None, onUpdate = Rule.None;
        while (sql.Accept("ON"))
        {
            bool delete = sql.Accept("DELETE");
            if (!delete)
            {
                sql.Expect("UPDATE");
            }

            Rule rule = sql.Accept("CASCADE") ? Rule.Cascade
                : sql.Accept("SET", "NULL") ? Rule.SetNull
                : sql.Accept("SET", "DEFAULT") ? Rule.SetDefault
                : sql.Accept("NO", "ACTION") || sql.Accept("RESTRICT") ? Rule.None
                : throw sql.Error($"Expected CASCADE, SET NULL, SET DEFAULT, NO ACTION or RESTRICT but found '{sql.Peek()}'.");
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
        while (sql.Accept("("))
        {
            depth++;
        }

        string raw = sql.Next();
        if (raw is "-" or "+")
        {
            raw = raw == "-" ? "-" + sql.Next() : sql.Next();
        }

        if (sql.PeekIs("("))
        {
            throw sql.Error($"Function defaults such as {raw}() are not supported.");
        }

        while (depth > 0 || sql.PeekIs("::"))
        {
            if (sql.Accept("::"))
            {
                TypeParser.Skip(sql);
            }
            else
            {
                sql.Expect(")");
                depth--;
            }
        }
        if (raw is ")" or "," or ";" or "::" || raw[0] is '[' or '"')
        {
            throw sql.Error($"Expected a value but found '{raw}'.");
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
            if (sql.Accept("TABLESPACE") || sql.Accept("ON") || sql.Accept("TEXTIMAGE_ON"))
            {
                sql.ReadName();
            }
            else if (sql.PeekIs("WITH") && sql.PeekIs("(", 1))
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
        if (!sql.Accept("CLUSTERED"))
        {
            sql.Accept("NONCLUSTERED");
        }
    }
}
