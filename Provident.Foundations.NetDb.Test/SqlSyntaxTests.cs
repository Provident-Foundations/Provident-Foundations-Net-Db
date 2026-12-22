using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Test;

public class SqlSyntaxTests
{
    [Fact]
    public void Tokenize_ClassifiesAndReconstructsSource()
    {
        const string sql = "select NOW(), @p, :v, $n, 1.2e-3, [a]]b], \"c\"\"d\", 'it''s -- text'\n/* x\ny */ FROM dbo.t -- end";
        IReadOnlyList<SqlSyntaxToken> tokens = SqlSyntax.Tokenize(sql);
        Assert.Equal(sql, string.Concat(tokens.Select(t => sql.Substring(t.Start, t.Length))));
        Assert.Equal(0, tokens[0].Start);
        Assert.All(tokens, token => Assert.True(token.Length > 0));
        Assert.Equal(Enumerable.Range(1, tokens.Count - 1), Enumerable.Range(1, tokens.Count - 1)
            .Where(i => tokens[i].Start == tokens[i - 1].Start + tokens[i - 1].Length));
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.Keyword && sql.Substring(t.Start, t.Length) == "select");
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.Function && sql.Substring(t.Start, t.Length) == "NOW");
        Assert.Equal(["@p", ":v", "$n"], tokens.Where(t => t.Kind == SqlSyntaxKind.Parameter).Select(t => sql.Substring(t.Start, t.Length)));
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.Number && sql.Substring(t.Start, t.Length) == "1.2e-3");
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.Identifier && sql.Substring(t.Start, t.Length) == "[a]]b]");
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.Identifier && sql.Substring(t.Start, t.Length) == "\"c\"\"d\"");
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.String && sql.Substring(t.Start, t.Length) == "'it''s -- text'");
        Assert.Equal(2, tokens.Count(t => t.Kind == SqlSyntaxKind.Comment));
        Assert.Contains(tokens, t => t.Kind == SqlSyntaxKind.Keyword && t.Line == 3 && sql.Substring(t.Start, t.Length) == "FROM");
    }

    [Theory]
    [InlineData("'unfinished", SqlSyntaxKind.String)]
    [InlineData("[unfinished", SqlSyntaxKind.Identifier)]
    [InlineData("\"unfinished", SqlSyntaxKind.Identifier)]
    [InlineData("/* unfinished", SqlSyntaxKind.Comment)]
    public void Tokenize_AcceptsIncompleteInputWhileValidateReportsIt(string sql, SqlSyntaxKind expected)
    {
        SqlSyntaxToken token = Assert.Single(SqlSyntax.Tokenize(sql));
        Assert.Equal(expected, token.Kind);
        Assert.Equal(sql.Length, token.Length);
        Assert.StartsWith("Line 1: Unterminated", Assert.Throws<FormatException>(() => SqlSyntax.Validate(sql)).Message);
    }

    [Fact]
    public void Validate_ChecksWholeScriptWithoutSchemaOrExecution()
    {
        SqlSyntax.Validate("DROP TABLE missing; UPDATE missing SET x = NOW() WHERE id = @id");
        FormatException error = Assert.Throws<FormatException>(() => SqlSyntax.Validate("DROP TABLE missing;\nSELECT 1 +"));
        Assert.Equal("Line 2: Expected a value but the statement ended.", error.Message);
    }

    [Theory]
    [InlineData("SELECT 1 + )", "Line 1: Expected a name but found ')'.")]
    [InlineData("CREATE TABLE t (x INT y)", "Line 1: Expected ',' or ')' after column 'x' but found 'y'.")]
    [InlineData("CREATE TABLE t (x UNKNOWN)", "Line 1: Unsupported column type 'UNKNOWN'.")]
    [InlineData("SELECT 'unfinished", "Line 1: Unterminated ''.")]
    [InlineData("SELECT 1;\n/* unfinished", "Line 2: Unterminated /* comment.")]
    public void Validate_PreservesFormattedDiagnostics(string sql, string expectedMessage)
    {
        Assert.Equal(expectedMessage, Assert.Throws<FormatException>(() => SqlSyntax.Validate(sql)).Message);
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => SqlSyntax.Tokenize(null!));
        Assert.Throws<ArgumentNullException>(() => SqlSyntax.Validate(null!));
    }
}
