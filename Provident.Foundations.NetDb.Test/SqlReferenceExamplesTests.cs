using System.Data;
using Provident.Foundations.NetDb.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// Runs the examples printed in docs\sql so the reference cannot drift from the library.
/// </summary>
public class SqlReferenceExamplesTests
{
    /// <summary>
    /// Makes a database with customers (id, name, city) holding Ann in Leeds, Bob in Leeds, Cy in
    /// York and Dee with no city, and orders (id, customer_id, total) where order 4 has no customer.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Store()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE customers (
                       id INT IDENTITY(1,1) PRIMARY KEY,
                       name VARCHAR(50) NOT NULL,
                       city VARCHAR(40) NULL
                   );
                   INSERT INTO customers (name, city) VALUES ('Ann', 'Leeds'), ('Bob', 'Leeds'), ('Cy', 'York'), ('Dee', NULL);
                   CREATE TABLE orders (id INT PRIMARY KEY, customer_id INT NULL, total INT NOT NULL);
                   INSERT INTO orders (id, customer_id, total) VALUES (1, 1, 10), (2, 1, 20), (3, 3, 5), (4, NULL, 7);
                   """);
        return db;
    }

    /// <summary>
    /// Lists the first column of a table's rows, with DBNull as null.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>
    /// The values.
    /// </returns>
    private static object?[] Column(DataTable table) =>
        table.Rows.Cast<DataRow>().Select(r => r[0] is DBNull ? null : r[0]).ToArray();

    /// <summary>
    /// Lists every row's values, with DBNull as null.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>
    /// The rows.
    /// </returns>
    private static object?[][] Rows(DataTable table) =>
        table.Rows.Cast<DataRow>().Select(r => r.ItemArray.Select(v => v is DBNull ? null : v).ToArray()).ToArray();

    [Fact]
    public void GettingStarted_CreateInsertSelect()
    {
        using Database db = Store();
        object?[][] expected = [[1, "Ann"], [2, "Bob"], [3, "Cy"], [4, "Dee"]];
        Assert.Equal(expected, Rows(db.Query("SELECT id, name FROM customers ORDER BY id")));
    }

    [Fact]
    public void Parameters_AnonymousObjectAndScalar()
    {
        using Database db = Store();
        Assert.Equal(1, db.Execute("UPDATE customers SET city = @city WHERE id = @id", new
        {
            city = "Hull",
            id = 2
        }));
        Assert.Equal("Hull", db.Scalar("SELECT city FROM customers WHERE id = @id", new
        {
            id = 2
        }));
    }

    [Fact]
    public void Scalar_OfNoRowsIsNull()
    {
        using Database db = Store();
        Assert.Null(db.Scalar("SELECT id FROM customers WHERE id = 99"));
    }

    [Fact]
    public void Identity_ScopeIdentityAfterInsert()
    {
        using Database db = Store();
        Assert.Equal(5, Convert.ToInt32(db.Scalar("INSERT INTO customers (name) VALUES ('Eve'); SELECT SCOPE_IDENTITY()")));
    }

    [Fact]
    public void Defaults_LiteralAndUnspecifiedColumns()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE tasks (id INT PRIMARY KEY, status VARCHAR(10) NOT NULL DEFAULT 'open', priority INT DEFAULT 3); INSERT INTO tasks (id) VALUES (1)");
        Assert.Equal([[1, "open", 3]], Rows(db.Query("SELECT id, status, priority FROM tasks")));
    }

    [Fact]
    public void CheckConstraints_AreNotEnforced()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE readings (n INT CHECK (n > 0)); INSERT INTO readings (n) VALUES (-1)");
        Assert.Equal(-1, db.Scalar("SELECT n FROM readings"));
    }

    [Fact]
    public void ForeignKey_OnDeleteCascade()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE invoices (id INT PRIMARY KEY, customer_id INT REFERENCES customers (id) ON DELETE CASCADE); INSERT INTO invoices (id, customer_id) VALUES (1, 1), (2, 3)");
        db.Execute("DELETE FROM customers WHERE id = 1");
        Assert.Equal([3], Column(db.Query("SELECT customer_id FROM invoices")).Select(v => (int)v!).ToArray());
    }

    [Fact]
    public void UniqueIndex_RejectsDuplicates()
    {
        using Database db = Store();
        db.Execute("CREATE UNIQUE INDEX ix_customers_name ON customers (name)");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO customers (name) VALUES ('Ann')"));
    }

    [Fact]
    public void CommentOn_TableAndColumn()
    {
        using Database db = Store();
        db.Execute("COMMENT ON TABLE customers IS 'People who buy'; COMMENT ON COLUMN customers.city IS 'Home city'");
        Assert.Equal("People who buy", db.GetDescription("customers"));
        Assert.Equal("Home city", db.GetDescription("customers", "city"));
    }

    [Fact]
    public void AlterTable_AddColumn()
    {
        using Database db = Store();
        db.Execute("ALTER TABLE customers ADD COLUMN email VARCHAR(100) NULL");
        Assert.Null(db.Scalar("SELECT email FROM customers WHERE id = 1"));
    }

    [Fact]
    public void Truncate_EmptiesTable()
    {
        using Database db = Store();
        db.Execute("TRUNCATE TABLE customers");
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM customers"));
    }

    [Fact]
    public void Update_ReturnsRowCount()
    {
        using Database db = Store();
        Assert.Equal(1, db.Execute("UPDATE customers SET city = 'Leeds' WHERE city IS NULL"));
    }

    [Fact]
    public void Delete_ReturnsRowCount()
    {
        using Database db = Store();
        Assert.Equal(1, db.Execute("DELETE FROM customers WHERE id = 4"));
    }

    [Fact]
    public void Returning_OnInsert()
    {
        using Database db = Store();
        Assert.Equal([[5, "Eve"]], Rows(db.Query("INSERT INTO customers (name) VALUES ('Eve') RETURNING id, name")));
    }

    [Fact]
    public void Output_OnUpdateShowsOldAndNewValues()
    {
        using Database db = Store();
        Assert.Equal([["Leeds", "Bath"]], Rows(db.Query("UPDATE customers SET city = 'Bath' OUTPUT DELETED.city AS old_city, INSERTED.city AS new_city WHERE id = 1")));
    }

    [Fact]
    public void InsertSelect_CopiesRows()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE archive (id INT PRIMARY KEY, name VARCHAR(50) NOT NULL)");
        Assert.Equal(2, db.Execute("INSERT INTO archive (id, name) SELECT id, name FROM customers WHERE city = 'Leeds'"));
    }

    [Fact]
    public void Select_TopLimitOffsetAndFetch()
    {
        using Database db = Store();
        Assert.Equal(["Ann", "Bob"], Column(db.Query("SELECT TOP 2 name FROM customers ORDER BY name")));
        Assert.Equal(["Bob", "Cy"], Column(db.Query("SELECT name FROM customers ORDER BY name LIMIT 2 OFFSET 1")));
        Assert.Equal(["Cy"], Column(db.Query("SELECT name FROM customers ORDER BY id OFFSET 2 ROWS FETCH NEXT 1 ROWS ONLY")));
    }

    [Fact]
    public void Select_NullsSortFirstByDefaultAndLastForDescending()
    {
        using Database db = Store();
        Assert.Equal(["Dee", "Ann", "Bob", "Cy"], Column(db.Query("SELECT name FROM customers ORDER BY city, name")));
        Assert.Equal(["Cy", "Ann", "Bob", "Dee"], Column(db.Query("SELECT name FROM customers ORDER BY city DESC, name")));
    }

    [Fact]
    public void Select_OrderByPosition()
    {
        using Database db = Store();
        Assert.Equal(["Dee", "Ann", "Bob", "Cy"], Column(db.Query("SELECT name, city FROM customers ORDER BY 2, 1")));
    }

    [Fact]
    public void Select_DistinctAndCountDistinct()
    {
        using Database db = Store();
        Assert.Equal([null, "Leeds", "York"], Column(db.Query("SELECT DISTINCT city FROM customers ORDER BY city")));
        Assert.Equal(2, db.Scalar("SELECT COUNT(DISTINCT city) FROM customers"));
    }

    [Fact]
    public void Select_GroupByHaving()
    {
        using Database db = Store();
        Assert.Equal([["Leeds", 2]], Rows(db.Query("SELECT city, COUNT(*) AS n FROM customers GROUP BY city HAVING COUNT(*) > 1")));
    }

    [Fact]
    public void Aggregates_ResultTypes()
    {
        using Database db = Store();
        Assert.Equal([[4, 10L, 2.5m, "Ann", 4]], Rows(db.Query("SELECT COUNT(*), SUM(id), AVG(id), MIN(name), MAX(id) FROM customers")));
    }

    [Fact]
    public void Join_Inner()
    {
        using Database db = Store();
        Assert.Equal([["Ann", 10], ["Ann", 20], ["Cy", 5]], Rows(db.Query("SELECT c.name, o.total FROM customers c INNER JOIN orders o ON o.customer_id = c.id ORDER BY o.id")));
    }

    [Fact]
    public void Join_Left()
    {
        using Database db = Store();
        Assert.Equal([["Ann", 10], ["Ann", 20], ["Bob", null], ["Cy", 5], ["Dee", null]],
            Rows(db.Query("SELECT c.name, o.total FROM customers c LEFT JOIN orders o ON o.customer_id = c.id ORDER BY c.id, o.id")));
    }

    [Fact]
    public void Expressions_CaseWhen()
    {
        using Database db = Store();
        Assert.Equal(["south", "south", "north", "unknown"],
            Column(db.Query("SELECT CASE WHEN city IS NULL THEN 'unknown' WHEN city = 'York' THEN 'north' ELSE 'south' END AS area FROM customers ORDER BY id")));
    }

    [Fact]
    public void Expressions_NullComparisonMatchesNothing()
    {
        using Database db = Store();
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM customers WHERE city = NULL"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM customers WHERE city IS NULL"));
    }

    [Fact]
    public void Expressions_BetweenInAndLike()
    {
        using Database db = Store();
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM customers WHERE id BETWEEN 2 AND 3"));
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM customers WHERE name IN ('Ann', 'Dee')"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM customers WHERE name LIKE 'a%'"));
    }

    [Fact]
    public void Expressions_LikeWithEscape()
    {
        using Database db = new Database();
        Assert.True(Convert.ToBoolean(db.Scalar("SELECT 'discount 50%' LIKE '%50!%' ESCAPE '!'")));
    }

    [Fact]
    public void Expressions_CastAndDoubleColon()
    {
        using Database db = new Database();
        Assert.Equal(42, Convert.ToInt32(db.Scalar("SELECT CAST('42' AS INT)")));
        Assert.Equal(42, Convert.ToInt32(db.Scalar("SELECT '42'::INT")));
        Assert.Equal(7, Convert.ToInt32(db.Scalar("SELECT CONVERT(INT, '7')")));
    }

    [Fact]
    public void Dates_CastAndYear()
    {
        using Database db = new Database();
        Assert.Equal(2024, Convert.ToInt32(db.Scalar("SELECT YEAR(CAST('2024-03-15' AS DATE))")));
    }

    [Fact]
    public void Times_CompareEqual()
    {
        using Database db = new Database();
        Assert.True(Convert.ToBoolean(db.Scalar("SELECT CAST('13:45' AS TIME) = CAST('13:45:00' AS TIME)")));
    }

    [Fact]
    public void Functions_StringFunctions()
    {
        using Database db = new Database();
        Assert.Equal(["ABC", "data", "data", "a+b+c", 2, 3],
            db.Query("SELECT UPPER('abc'), SUBSTRING('database', 1, 4), LEFT('database', 4), REPLACE('a-b-c', '-', '+'), CHARINDEX('b', 'abc'), LEN('abc   ')").Rows[0].ItemArray);
    }

    [Fact]
    public void Functions_CoalesceConcatNullif()
    {
        using Database db = new Database();
        Assert.Equal(["x", "ab", null, "ab"],
            db.Query("SELECT COALESCE(NULL, 'x'), CONCAT('a', NULL, 'b'), NULLIF('a', 'a'), 'a' || 'b'").Rows[0].ItemArray.Select(v => v is DBNull ? null : v).ToArray());
    }

    [Fact]
    public void Execute_ScriptIsAllOrNothing()
    {
        using Database db = Store();
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO customers (name) VALUES ('Zed'); INSERT INTO customers (id, name) VALUES (1, 'Dup')"));
        Assert.Equal(4, db.Scalar("SELECT COUNT(*) FROM customers"));
    }

    [Fact]
    public void Script_SetIsIgnoredAndGoSeparates()
    {
        using Database db = new Database();
        Assert.Equal(1, db.Scalar("SET NOCOUNT ON; SELECT 1"));
        Assert.Equal(2, db.Scalar("SELECT 1 GO SELECT 2"));
    }

    [Fact]
    public void Unsupported_RightJoinIsRejected()
    {
        using Database db = Store();
        Assert.Throws<FormatException>(() => db.Query("SELECT c.name FROM customers c RIGHT JOIN orders o ON o.customer_id = c.id"));
    }

    [Fact]
    public void Unsupported_SubqueryIsRejected()
    {
        using Database db = Store();
        Assert.Throws<FormatException>(() => db.Query("SELECT name FROM customers WHERE id IN (SELECT customer_id FROM orders)"));
    }

    [Fact]
    public void Unsupported_UnionIsRejected()
    {
        using Database db = new Database();
        Assert.Throws<FormatException>(() => db.Query("SELECT 1 UNION SELECT 2"));
    }

    [Fact]
    public void ConnectionString_ModeAndDataSource()
    {
        NetDbConnectionStringBuilder shared = new NetDbConnectionStringBuilder("Data Source=scratch;Mode=Memory");
        Assert.Equal(NetDbOpenMode.Memory, shared.Mode);
        Assert.Equal("scratch", shared.DataSource);
        Assert.Equal(NetDbOpenMode.ReadWriteCreate, new NetDbConnectionStringBuilder("Filename=orders.netdb").Mode);
        Assert.Throws<ArgumentException>(() => new NetDbConnectionStringBuilder("Server=localhost"));
    }

    [Fact]
    public void Select_NullsFirstAndLastOptions()
    {
        using Database db = Store();
        Assert.Equal(["Ann", "Bob", "Cy", "Dee"], Column(db.Query("SELECT name FROM customers ORDER BY city ASC NULLS LAST, name")));
        Assert.Equal(["Dee", "Cy", "Ann", "Bob"], Column(db.Query("SELECT name FROM customers ORDER BY city DESC NULLS FIRST, name")));
    }

    [Fact]
    public void Unsupported_CommaCrossAndFullJoinsAreRejected()
    {
        using Database db = Store();
        Assert.Throws<FormatException>(() => db.Query("SELECT c.name FROM customers c, orders o"));
        Assert.Throws<FormatException>(() => db.Query("SELECT c.name FROM customers c CROSS JOIN orders o"));
        Assert.Throws<FormatException>(() => db.Query("SELECT c.name FROM customers c FULL JOIN orders o ON o.customer_id = c.id"));
    }

    [Fact]
    public void Unsupported_UpdateFromIsRejected()
    {
        using Database db = Store();
        Assert.Throws<FormatException>(() => db.Execute("UPDATE customers SET city = 'X' FROM orders o WHERE o.customer_id = customers.id"));
    }

    [Fact]
    public void Unsupported_PartialIndexIsRejected()
    {
        using Database db = Store();
        Assert.Throws<FormatException>(() => db.Execute("CREATE INDEX ix_city ON customers (city) WHERE city IS NOT NULL"));
    }

    [Fact]
    public void Unsupported_TimeZoneTypeAndFunctionDefaultAreRejected()
    {
        using Database db = new Database();
        Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE zones (at TIME WITH TIME ZONE)"));
        Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE stamps (at DATETIME DEFAULT now())"));
    }

    [Fact]
    public void Types_EachSqlNameMapsToItsDotNetType()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE kinds (a BIGINT, b INTEGER, c SMALLINT, d TINYINT, e BOOLEAN, f NUMERIC, g REAL, h DOUBLE PRECISION, i VARCHAR(10), j NVARCHAR(MAX), k TIMESTAMP, l DATE, m TIME, n UNIQUEIDENTIFIER)");
        Type[] expected =
        [
            typeof(long), typeof(int), typeof(short), typeof(byte), typeof(bool), typeof(decimal), typeof(float),
            typeof(double), typeof(string), typeof(string), typeof(DateTime), typeof(DateOnly),
            typeof(Provident.Foundations.Common.Time), typeof(Guid)
        ];
        Assert.Equal(expected, db.GetTableSnapshot("kinds").Columns.Cast<DataColumn>().Select(c => c.DataType).ToArray());
    }

    [Fact]
    public void Types_DateAndTimeConversions()
    {
        using Database db = new Database();
        Assert.Equal(new DateOnly(2024, 3, 15), db.Scalar("SELECT CAST(CAST('2024-03-15 13:45:00' AS DATETIME) AS DATE)"));
        Assert.Equal(new DateTime(2024, 3, 15), db.Scalar("SELECT CAST(CAST('2024-03-15' AS DATE) AS DATETIME)"));
        Assert.Equal(new DateOnly(2024, 3, 16), db.Scalar("SELECT CAST('2024-03-15' AS DATE) + 1"));
    }

    [Fact]
    public void Types_TimeRejectsFractionalSeconds()
    {
        using Database db = new Database();
        Assert.ThrowsAny<Exception>(() => db.Scalar("SELECT CAST('13:45:00.5' AS TIME)"));
    }

    [Fact]
    public void Types_DatePartsFromDate()
    {
        using Database db = new Database();
        Assert.Equal(3, Convert.ToInt32(db.Scalar("SELECT MONTH(CAST('2024-03-15' AS DATE))")));
        Assert.Equal(15, Convert.ToInt32(db.Scalar("SELECT DAY(CAST('2024-03-15' AS DATE))")));
    }

    [Fact]
    public void Conversions_BadValueRaisesError()
    {
        using Database db = new Database();
        Assert.ThrowsAny<Exception>(() => db.Scalar("SELECT CAST('abc' AS INT)"));
    }

    [Fact]
    public void Parameters_DictionaryAndColonAndDollarForms()
    {
        using Database db = Store();
        Assert.Equal("Bob", db.Scalar("SELECT name FROM customers WHERE id = @id", new Dictionary<string, object?> { ["id"] = 2 }));
        Assert.Equal("Bob", db.Scalar("SELECT name FROM customers WHERE id = :id", new
        {
            id = 2
        }));
        Assert.Equal("Bob", db.Scalar("SELECT name FROM customers WHERE id = $id", new
        {
            id = 2
        }));
    }

    [Fact]
    public void Identity_AcceptsExplicitValue()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE IF NOT EXISTS seq (id INT IDENTITY(10, 5) PRIMARY KEY, note VARCHAR(10) NULL); INSERT INTO seq (note) VALUES ('a'); INSERT INTO seq (id, note) VALUES (99, 'b')");
        Assert.Equal([[10, "a"], [99, "b"]], Rows(db.Query("SELECT id, note FROM seq ORDER BY id")));
    }

    [Fact]
    public void CreateTable_IfNotExistsIsQuietWhenPresent()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE IF NOT EXISTS customers (id INT PRIMARY KEY)");
        Assert.Equal(4, db.Scalar("SELECT COUNT(*) FROM customers"));
    }

    [Fact]
    public void PrimaryKey_RejectsNull()
    {
        using Database db = Store();
        Assert.ThrowsAny<Exception>(() => db.Execute("INSERT INTO orders (id, total) VALUES (NULL, 1)"));
    }

    [Fact]
    public void Insert_DefaultValuesAndDefaultKeyword()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE notes (id INT IDENTITY(1,1) PRIMARY KEY, note VARCHAR(10) DEFAULT 'x'); INSERT INTO notes DEFAULT VALUES; INSERT INTO notes (note) VALUES (DEFAULT)");
        Assert.Equal([["x"], ["x"]], Rows(db.Query("SELECT note FROM notes")));
    }

    [Fact]
    public void Update_SetToDefaultAndAlias()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE tasks (id INT PRIMARY KEY, status VARCHAR(10) NOT NULL DEFAULT 'open'); INSERT INTO tasks (id, status) VALUES (1, 'done'); UPDATE tasks AS t SET status = DEFAULT WHERE t.id = 1");
        Assert.Equal("open", db.Scalar("SELECT status FROM tasks WHERE id = 1"));
    }

    [Fact]
    public void Delete_WithAliasAndOutput()
    {
        using Database db = Store();
        Assert.Equal([["Dee"]], Rows(db.Query("DELETE FROM customers AS c OUTPUT DELETED.name WHERE c.city IS NULL")));
    }

    [Fact]
    public void CommentOn_IsNullRemovesDescription()
    {
        using Database db = Store();
        db.Execute("COMMENT ON TABLE customers IS 'People who buy'; COMMENT ON TABLE customers IS NULL");
        Assert.Null(db.GetDescription("customers"));
    }

    [Fact]
    public void Select_OrderByAliasAndQualifiedStar()
    {
        using Database db = Store();
        Assert.Equal(["Dee", "Cy", "Bob", "Ann"], Column(db.Query("SELECT name AS n FROM customers ORDER BY n DESC")));
        Assert.Equal(3, db.Query("SELECT c.* FROM customers c WHERE id = 1").Columns.Count);
    }

    [Fact]
    public void Select_TableHintIsSkipped()
    {
        using Database db = Store();
        Assert.Equal(4, db.Query("SELECT name FROM customers WITH (NOLOCK)").Rows.Count);
    }

    [Fact]
    public void Operators_NotEqualForms()
    {
        using Database db = Store();
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM customers WHERE city <> 'Leeds'"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM customers WHERE city != 'Leeds'"));
        Assert.Equal(3, db.Scalar("SELECT COUNT(*) FROM customers WHERE city IS NOT NULL"));
    }

    [Fact]
    public void Expressions_PrecedenceAndModulus()
    {
        using Database db = new Database();
        Assert.Equal(7, Convert.ToInt32(db.Scalar("SELECT 1 + 2 * 3")));
        Assert.Equal(1, Convert.ToInt32(db.Scalar("SELECT 7 % 3")));
        Assert.True(Convert.ToBoolean(db.Scalar("SELECT NOT 1 = 2")));
        Assert.True(Convert.ToBoolean(db.Scalar("SELECT 1 = 2 OR 1 = 1 AND 2 = 2")));
        Assert.True(Convert.ToBoolean(db.Scalar("SELECT 'ABC' ILIKE 'a%'")));
    }

    [Fact]
    public void Text_ComparisonIgnoresCase()
    {
        using Database db = Store();
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM customers WHERE name = 'ANN'"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM customers WHERE name LIKE 'ANN'"));
    }

    [Fact]
    public void UniqueKey_IgnoresCaseOfText()
    {
        using Database db = Store();
        db.Execute("CREATE UNIQUE INDEX ix_names ON customers (name)");
        Assert.ThrowsAny<Exception>(() => db.Execute("INSERT INTO customers (name) VALUES ('ANN')"));
    }

    [Fact]
    public void UniqueKey_AllowsOneNullButNotASecond()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE tags (code VARCHAR(10) NULL); CREATE UNIQUE INDEX ix_code ON tags (code)");
        db.Execute("INSERT INTO tags (code) VALUES (NULL), ('a')");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO tags (code) VALUES (NULL)"));
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM tags"));
    }

    [Fact]
    public void Functions_NumericFunctions()
    {
        using Database db = new Database();
        Assert.Equal(3, Convert.ToInt32(db.Scalar("SELECT ABS(-3)")));
        Assert.Equal(2.57m, Convert.ToDecimal(db.Scalar("SELECT ROUND(2.567, 2)")));
        Assert.Equal(2, Convert.ToInt32(db.Scalar("SELECT FLOOR(2.9)")));
        Assert.Equal(3, Convert.ToInt32(db.Scalar("SELECT CEILING(2.1)")));
    }

    [Fact]
    public void Functions_CaseTrimAndRight()
    {
        using Database db = new Database();
        Assert.Equal(["abc", "ab", "base", "xy"],
            db.Query("SELECT LOWER('ABC'), RTRIM('ab  '), RIGHT('database', 4), TRIM('  xy  ')").Rows[0].ItemArray);
    }

    [Fact]
    public void CreateIndex_AcceptsDirectionAndInclude()
    {
        using Database db = Store();
        db.Execute("CREATE NONCLUSTERED INDEX ix_orders_total ON orders (total DESC) INCLUDE (customer_id)");
        Assert.Contains(db.GetIndexes("orders"), i => i.Name == "ix_orders_total");
    }

    [Fact]
    public void Index_UnnamedGetsPostgreSqlStyleName()
    {
        using Database db = Store();
        db.Execute("CREATE INDEX ON customers (city)");
        Assert.Contains(db.GetIndexes("customers"), i => i.Name == "customers_city_idx");
    }

    [Fact]
    public void Key_UnnamedPrimaryKeyGetsPostgreSqlStyleName()
    {
        using Database db = Store();
        db.DropConstraint("customers", "customers_pkey");
        db.Execute("INSERT INTO customers (id, name) VALUES (1, 'Dup')");
        Assert.Equal(5, db.Scalar("SELECT COUNT(*) FROM customers"));
    }

    [Fact]
    public void DropIndex_RemovesUniqueness()
    {
        using Database db = Store();
        db.Execute("CREATE UNIQUE INDEX ix_customers_name ON customers (name); DROP INDEX ix_customers_name ON customers");
        db.Execute("INSERT INTO customers (name) VALUES ('Ann')");
        Assert.Equal(5, db.Scalar("SELECT COUNT(*) FROM customers"));
    }

    [Fact]
    public void AlterTable_RenameColumnSetNotNullAndRenameTable()
    {
        using Database db = Store();
        db.Execute("ALTER TABLE customers RENAME COLUMN city TO town");
        db.Execute("ALTER TABLE customers ALTER COLUMN name SET NOT NULL");
        db.Execute("ALTER TABLE customers ALTER COLUMN name TYPE VARCHAR(200)");
        db.Execute("ALTER TABLE customers DROP COLUMN town");
        db.Execute("ALTER TABLE customers RENAME TO clients");
        DataTable clients = db.GetTableSnapshot("clients");
        Assert.Equal(new[] { "id", "name" }, clients.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray());
        Assert.False(clients.Columns["name"]!.AllowDBNull);
        Assert.Equal(4, db.Scalar("SELECT COUNT(*) FROM clients"));
    }

    [Fact]
    public void AlterColumn_TypeWithoutNotNullMakesNullable()
    {
        using Database db = Store();
        db.Execute("ALTER TABLE customers ALTER COLUMN name SET NOT NULL");
        db.Execute("ALTER TABLE customers ALTER COLUMN name VARCHAR(50)");
        Assert.True(db.GetTableSnapshot("customers").Columns["name"]!.AllowDBNull);
    }

    [Fact]
    public void AlterTable_DropCascadeIsRejected()
    {
        using Database db = Store();
        Assert.Throws<FormatException>(() => db.Execute("ALTER TABLE customers DROP COLUMN city CASCADE"));
    }

    [Fact]
    public void DropTable_RestrictByDefaultAndCascadeDropsKeys()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE invoices (id INT PRIMARY KEY, customer_id INT REFERENCES customers (id))");
        Assert.Throws<InvalidOperationException>(() => db.Execute("DROP TABLE customers"));
        db.Execute("DROP TABLE customers CASCADE");
        Assert.DoesNotContain("customers", db.TableNames);
        db.Execute("INSERT INTO invoices (id, customer_id) VALUES (1, 99)");
        Assert.Equal(99, db.Scalar("SELECT customer_id FROM invoices"));
    }

    [Fact]
    public void DropTable_IfExistsIsQuietWhenMissing()
    {
        using Database db = Store();
        db.Execute("DROP TABLE IF EXISTS nothing_here; DROP TABLE orders");
        Assert.DoesNotContain("orders", db.TableNames);
    }

    [Fact]
    public void Query_ResultIsDetachedFromStoredRows()
    {
        using Database db = Store();
        DataTable rows = db.Query("SELECT name FROM customers WHERE id = 1");
        rows.Rows[0]["name"] = "Changed";
        Assert.Equal("Ann", db.Scalar("SELECT name FROM customers WHERE id = 1"));
    }

    [Fact]
    public void CreateTable_AuditLogAndMeasurementsExamples()
    {
        using Database db = Store();
        db.Execute("""
            CREATE TABLE IF NOT EXISTS audit_log (
                id BIGINT IDENTITY(1,1) PRIMARY KEY,
                note NVARCHAR(200) NULL,
                CONSTRAINT audit_log_note_key UNIQUE (note)
            );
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
            """);
        db.Execute("INSERT INTO audit_log (note) VALUES ('a')");
        Assert.ThrowsAny<Exception>(() => db.Execute("INSERT INTO audit_log (note) VALUES ('a')"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM audit_log"));
    }

    [Fact]
    public void Types_TimeZeroPrecisionIsAccepted()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE clock (at_time TIME(0) NULL)");
        db.Execute("INSERT INTO clock (at_time) VALUES ('09:05')");
        Assert.Equal(new Provident.Foundations.Common.Time(9, 5, 0), db.Scalar("SELECT at_time FROM clock"));
    }

    [Fact]
    public void Insert_ColumnWithoutDefaultIsNull()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE tasks (id INT PRIMARY KEY, status VARCHAR(10) NOT NULL DEFAULT 'open', priority INT DEFAULT 3); INSERT INTO tasks (id) VALUES (1)");
        Assert.Equal([[1, "open", 3]], Rows(db.Query("SELECT id, status, priority FROM tasks")));
        db.Execute("CREATE TABLE notes2 (id INT PRIMARY KEY, memo VARCHAR(20)); INSERT INTO notes2 (id) VALUES (1)");
        Assert.Null(db.Scalar("SELECT memo FROM notes2"));
    }

    [Fact]
    public void Backup_CopyOpensWithTheSameData()
    {
        string folder = Path.Combine(Path.GetTempPath(), "netdb-doc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string source = Path.Combine(folder, "source.netdb");
        string copy = Path.Combine(folder, "copy.netdb");
        try
        {
            using (Database db = new Database(source))
            {
                db.Execute("CREATE TABLE customers (id INT PRIMARY KEY, name VARCHAR(50)); INSERT INTO customers (id, name) VALUES (1, 'Ann')");
                db.Checkpoint();
                db.Backup(copy);
            }

            using Database reopened = new Database(copy);
            Assert.Equal("Ann", reopened.Scalar("SELECT name FROM customers WHERE id = 1"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SchemaMethods_DoWhatTheSqlStatementsDo()
    {
        using Database db = Store();
        db.AddColumn("customers", new DataColumn("email", typeof(string)) { MaxLength = 100, AllowDBNull = true });
        db.SetDescription("customers", "email", "Contact address");
        db.SetDescription("customers", null, "People who buy");
        Assert.Equal("Contact address", db.GetDescription("customers", "email"));
        Assert.Equal("People who buy", db.GetDescription("customers"));
        db.CreateIndex(null, "orders", false, "customer_id");
        Assert.Equal("orders_customer_id_idx", db.GetIndexes("orders")[0].Name);
    }

    [Fact]
    public void Write_RollsBackSchemaChangesWhenBodyFails()
    {
        using Database db = Store();
        Assert.ThrowsAny<Exception>(() => db.Write(() =>
        {
            db.AddColumn("orders", new DataColumn("note", typeof(string)) { AllowDBNull = true });
            throw new InvalidOperationException("stop");
        }));
        Assert.False(db.Read(() => db.Table("orders").Columns.Contains("note")));
    }

    [Fact]
    public void Identifiers_QuotedNamesMayUseKeywords()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE [order] ([select] INT PRIMARY KEY, \"from\" VARCHAR(10) NULL); INSERT INTO [order] ([select], \"from\") VALUES (1, 'x')");
        Assert.Equal([[1, "x"]], Rows(db.Query("SELECT [select], \"from\" FROM [order]")));
    }

    [Fact]
    public void Join_ChainOfJoins()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE regions (city VARCHAR(40) PRIMARY KEY, region VARCHAR(10) NOT NULL); INSERT INTO regions (city, region) VALUES ('Leeds', 'North'), ('York', 'North')");
        Assert.Equal([["Ann", 10, "North"], ["Ann", 20, "North"], ["Cy", 5, "North"]],
            Rows(db.Query("SELECT c.name, o.total, r.region FROM customers c INNER JOIN orders o ON o.customer_id = c.id LEFT JOIN regions r ON r.city = c.city ORDER BY o.id")));
    }

    [Fact]
    public void Key_DropConstraintInSql()
    {
        using Database db = Store();
        db.Execute("ALTER TABLE customers DROP CONSTRAINT customers_pkey");
        db.Execute("INSERT INTO customers (id, name) VALUES (1, 'Dup')");
        Assert.Equal(5, db.Scalar("SELECT COUNT(*) FROM customers"));
    }

    [Fact]
    public void Update_KeyIsCheckedRowByRow()
    {
        using Database db = Store();
        db.Execute("CREATE TABLE slots (n INT PRIMARY KEY); INSERT INTO slots (n) VALUES (1), (2)");
        Assert.ThrowsAny<Exception>(() => db.Execute("UPDATE slots SET n = n + 1"));
        Assert.Equal([[1], [2]], Rows(db.Query("SELECT n FROM slots ORDER BY n")));
    }

    [Fact]
    public void DropTable_SeveralTablesAtOnce()
    {
        using Database db = Store();
        db.Execute("DROP TABLE orders, customers");
        Assert.Empty(db.TableNames);
    }

    [Fact]
    public void DurableFile_CommittedRowsSurviveReopen()
    {
        string folder = Path.Combine(Path.GetTempPath(), "netdb-doc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "durable.netdb");
        try
        {
            using (Database db = new Database(file))
            {
                db.Execute("CREATE TABLE notes (id INT PRIMARY KEY, memo VARCHAR(20)); INSERT INTO notes (id, memo) VALUES (1, 'kept')");
            }

            using Database reopened = new Database(file);
            Assert.Equal("kept", reopened.Scalar("SELECT memo FROM notes WHERE id = 1"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SchemaMethods_RenameDefaultsAndUniqueKeys()
    {
        using Database db = Store();
        db.RenameTable("orders", "sales");
        db.RenameColumn("sales", "total", "amount");
        db.SetColumnDefault("customers", "city", "Leeds");
        db.AddUnique("customers", null, "name");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO customers (id, name) VALUES (5, 'Ann')"));
        db.DropConstraint("customers", "customers_name_key");
        db.Execute("INSERT INTO customers (id, name) VALUES (5, 'Ann')");
        Assert.Equal("Leeds", db.Scalar("SELECT city FROM customers WHERE id = 5"));
        Assert.Contains("amount", db.GetTableSnapshot("sales").Columns.Cast<DataColumn>().Select(c => c.ColumnName));
    }

    [Fact]
    public void SchemaMethods_ChangeTypeAndAddForeignKey()
    {
        using Database db = Store();
        db.ChangeColumnType("orders", "total", typeof(long));
        Assert.Equal(typeof(long), db.GetTableSnapshot("orders").Columns["total"]!.DataType);
        db.AddForeignKey(null, "orders", ["customer_id"], "customers", ["id"], Rule.Cascade);
        db.Execute("DELETE FROM customers WHERE id = 1");
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM orders"));
    }
}
