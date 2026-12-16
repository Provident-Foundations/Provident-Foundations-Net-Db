# Examples matrix

Every example in this reference is run by a test in
[`SqlReferenceExamplesTests.cs`](../../Provident.Foundations.NetDb.Test/SqlReferenceExamplesTests.cs). When an
example changes, its test changes with it. The tests are listed below under the page they document. A test
that covers behavior from more than one page is listed once, under the page that describes it most fully.

## 01. Getting started

| Test | Covers |
|------|--------|
| `GettingStarted_CreateInsertSelect` | Create, insert, and select |
| `Scalar_OfNoRowsIsNull` | `Scalar` returns `null` when there are no rows |
| `Parameters_AnonymousObjectAndScalar` | Parameters passed as an anonymous object |

## 02. Connections and modes

| Test | Covers |
|------|--------|
| `ConnectionString_ModeAndDataSource` | `Data Source` and `Mode` keywords |

## 03. Data types

| Test | Covers |
|------|--------|
| `Types_EachSqlNameMapsToItsDotNetType` | Each SQL type name and its .NET type |
| `Types_DateAndTimeConversions` | `DATE`, `DATETIME`, and conversions between them |
| `Types_DatePartsFromDate` | Date parts read from a `DATE` |
| `Types_TimeZeroPrecisionIsAccepted` | `TIME(0)` |
| `Types_TimeRejectsFractionalSeconds` | `TIME` literal with fractional seconds is rejected |
| `Conversions_BadValueRaisesError` | A value that cannot be converted raises an error |

## 04. Tables

| Test | Covers |
|------|--------|
| `CreateTable_IfNotExistsIsQuietWhenPresent` | `CREATE TABLE IF NOT EXISTS` |
| `CreateTable_AuditLogAndMeasurementsExamples` | The table examples on page 4 |
| `Defaults_LiteralAndUnspecifiedColumns` | Literal `DEFAULT` values |
| `AlterTable_AddColumn` | `ALTER TABLE ... ADD COLUMN` |
| `AlterTable_RenameColumnSetNotNullAndRenameTable` | Rename, `SET NOT NULL`, and table rename |
| `AlterColumn_TypeWithoutNotNullMakesNullable` | `ALTER COLUMN ... TYPE` and nullability |
| `DropTable_RestrictByDefaultAndCascadeDropsKeys` | `DROP TABLE` with `RESTRICT` and `CASCADE` |
| `DropTable_IfExistsIsQuietWhenMissing` | `DROP TABLE IF EXISTS` |
| `DropTable_SeveralTablesAtOnce` | `DROP TABLE a, b, c` |
| `Identifiers_QuotedNamesMayUseKeywords` | `[name]` and `"name"` quoting |

## 05. Indexes, keys, and comments

| Test | Covers |
|------|--------|
| `UniqueIndex_RejectsDuplicates` | `CREATE UNIQUE INDEX` |
| `CreateIndex_AcceptsDirectionAndInclude` | `ASC`/`DESC` and `INCLUDE` on an index |
| `Index_UnnamedGetsPostgreSqlStyleName` | Default names for unnamed indexes |
| `Key_UnnamedPrimaryKeyGetsPostgreSqlStyleName` | Default name for an unnamed primary key |
| `DropIndex_RemovesUniqueness` | `DROP INDEX` removes the unique rule |
| `Key_DropConstraintInSql` | `DROP CONSTRAINT` |
| `PrimaryKey_RejectsNull` | Primary key columns cannot be `NULL` |
| `UniqueKey_IgnoresCaseOfText` | Unique text keys ignore case |
| `UniqueKey_AllowsOneNullButNotASecond` | One `NULL` is allowed in a unique key, a second is a duplicate |
| `ForeignKey_OnDeleteCascade` | Foreign key `ON DELETE CASCADE` |
| `Update_KeyIsCheckedRowByRow` | Key checks during an `UPDATE` |
| `CommentOn_TableAndColumn` | `COMMENT ON TABLE` and `COMMENT ON COLUMN` |
| `CommentOn_IsNullRemovesDescription` | `COMMENT ON ... IS NULL` |

## 06. Changing data

| Test | Covers |
|------|--------|
| `Insert_DefaultValuesAndDefaultKeyword` | `INSERT ... DEFAULT VALUES` and the `DEFAULT` keyword |
| `Insert_ColumnWithoutDefaultIsNull` | A column with no default receives `NULL` |
| `InsertSelect_CopiesRows` | `INSERT ... SELECT` |
| `Identity_ScopeIdentityAfterInsert` | The identity value after an insert |
| `Identity_AcceptsExplicitValue` | Explicit values in an `IDENTITY` column |
| `Update_ReturnsRowCount` | `Execute` returns the rows updated |
| `Update_SetToDefaultAndAlias` | `SET c = DEFAULT` and a table alias in `UPDATE` |
| `Delete_ReturnsRowCount` | `Execute` returns the rows deleted |
| `Delete_WithAliasAndOutput` | `DELETE` with an alias and `OUTPUT` |
| `Truncate_EmptiesTable` | `TRUNCATE` |
| `Returning_OnInsert` | `RETURNING` on an insert |
| `Output_OnUpdateShowsOldAndNewValues` | `OUTPUT` on an update |

## 07. SELECT

| Test | Covers |
|------|--------|
| `Select_TopLimitOffsetAndFetch` | `TOP`, `LIMIT`, `OFFSET`, and `FETCH` |
| `Select_NullsSortFirstByDefaultAndLastForDescending` | Default `NULL` order in `ORDER BY` |
| `Select_NullsFirstAndLastOptions` | `NULLS FIRST` and `NULLS LAST` |
| `Select_OrderByPosition` | `ORDER BY` a column position |
| `Select_OrderByAliasAndQualifiedStar` | `ORDER BY` an alias, and `t.*` |
| `Select_DistinctAndCountDistinct` | `DISTINCT` and `COUNT(DISTINCT ...)` |
| `Select_GroupByHaving` | `GROUP BY` and `HAVING` |
| `Select_TableHintIsSkipped` | A table hint is read and ignored |
| `Aggregates_ResultTypes` | Result type of each aggregate |
| `Query_ResultIsDetachedFromStoredRows` | A query result does not change stored rows |

## 08. Joins

| Test | Covers |
|------|--------|
| `Join_Inner` | `INNER JOIN` |
| `Join_Left` | `LEFT JOIN` |
| `Join_ChainOfJoins` | Several joins in one `FROM` |

## 09. Expressions and operators

| Test | Covers |
|------|--------|
| `Operators_NotEqualForms` | `<>` and `!=` |
| `Expressions_PrecedenceAndModulus` | Precedence and `%` |
| `Expressions_NullComparisonMatchesNothing` | Comparing with `NULL` |
| `Expressions_BetweenInAndLike` | `BETWEEN`, `IN`, and `LIKE` |
| `Expressions_LikeWithEscape` | `LIKE ... ESCAPE` |
| `Expressions_CaseWhen` | `CASE WHEN` |
| `Expressions_CastAndDoubleColon` | `CAST` and `::` |
| `Text_ComparisonIgnoresCase` | Text comparison ignores case |
| `Dates_CastAndYear` | Casting to `DATE` and `YEAR` |
| `Times_CompareEqual` | Comparing `TIME` values |

## 10. Functions and aggregates

| Test | Covers |
|------|--------|
| `Functions_StringFunctions` | String functions |
| `Functions_CoalesceConcatNullif` | `COALESCE`, `CONCAT`, and `NULLIF` |
| `Functions_NumericFunctions` | `ROUND`, `FLOOR`, `CEILING`, `ABS` |
| `Functions_CaseTrimAndRight` | `LOWER`, `RTRIM`, `TRIM`, and `RIGHT` |

## 11. Parameters and scripts

| Test | Covers |
|------|--------|
| `Parameters_DictionaryAndColonAndDollarForms` | `@`, `:`, and `$` parameter forms, and dictionaries |
| `Execute_ScriptIsAllOrNothing` | A failing script changes nothing |
| `Script_SetIsIgnoredAndGoSeparates` | `SET` is ignored and `GO` separates statements |

## 12. Transactions and durability

| Test | Covers |
|------|--------|
| `Write_RollsBackSchemaChangesWhenBodyFails` | `Write` rolls back schema changes on failure |
| `DurableFile_CommittedRowsSurviveReopen` | Committed rows survive a reopen |
| `Backup_CopyOpensWithTheSameData` | `Backup` opens with the same data |

## 13. Schema API

| Test | Covers |
|------|--------|
| `SchemaMethods_DoWhatTheSqlStatementsDo` | Schema methods match their SQL statements |
| `SchemaMethods_RenameDefaultsAndUniqueKeys` | Renames of defaults and unique keys |
| `SchemaMethods_ChangeTypeAndAddForeignKey` | Type change and foreign key from the API |

## 14. Unsupported features and compatibility

| Test | Covers |
|------|--------|
| `CheckConstraints_AreNotEnforced` | `CHECK` is read and not enforced |
| `Unsupported_RightJoinIsRejected` | `RIGHT JOIN` is rejected |
| `Unsupported_CommaCrossAndFullJoinsAreRejected` | Comma, `CROSS`, and `FULL` joins are rejected |
| `Unsupported_SubqueryIsRejected` | Subqueries are rejected |
| `Unsupported_UnionIsRejected` | `UNION` is rejected |
| `Unsupported_UpdateFromIsRejected` | `UPDATE ... FROM` is rejected |
| `Unsupported_PartialIndexIsRejected` | Partial indexes are rejected |
| `Unsupported_TimeZoneTypeAndFunctionDefaultAreRejected` | `TIME WITH TIME ZONE` and function defaults are rejected |
| `AlterTable_DropCascadeIsRejected` | `DROP COLUMN ... CASCADE` is rejected |
