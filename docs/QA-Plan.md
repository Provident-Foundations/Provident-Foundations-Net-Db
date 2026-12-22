# NetDb – Application Audit, QA Test Plan and Feature Suggestions

Scope: the `Provident.Foundations.NetDb` library, `NetDb.Management.Studio` (WinForms shell, query editor,
object explorer, Table Designer), their test projects and the repository/build setup. Target: .NET 11, Windows.

The SQL language reference is in [sql/README.md](sql/README.md). It is the source for the Markdown pages, and `sql/build.ps1` generates the HTML and DOCX versions.

## 1. How to read this document

Every finding carries a status:

| Status | Meaning |
|---|---|
| **Verified** | Reproduced with a probe program, or confirmed by reading the exact code. |
| **Needs verification** | Reported by an automated code review or inferred from reading. It may be wrong. Confirm it before fixing. |

Two claims from the automated reviews were checked and **rejected**, so they are not defects:

* "`Backup` omits unflushed log changes". `Backup` writes the full in-memory catalog, and the probe round-tripped all rows.
* "The Table Designer applier is not atomic". A multi-statement script that fails midway rolls back completely (probed for ALTER and INSERT).

Severity: **Critical** = data loss or process crash in normal use. **High** = crash or hang reachable with crafted input, or silent loss of
a user action. **Medium** = wrong result or a misleading UI. **Low** = polish, deviation, hygiene.

## 2. Findings

### 2.1 Engine (`Provident.Foundations.NetDb`)

| ID | Sev | Finding | Where | Status |
|---|---|---|---|---|
| E-01 | High | **Process crash (StackOverflow).** An expression nested about 2000 parentheses deep overflows the recursive-descent parser. This cannot be caught and the host dies. Depth 400 works. There is no depth limit. | `Syntax\ExpressionParser.cs` | Verified |
| E-02 | High | **CPU hang (ReDoS).** `LIKE '%a%a%a…(30×)c'` against a 5000-character value ran for more than 5 minutes. The pattern is converted to a .NET `Regex` with no timeout. | `Evaluation\LikePattern.cs` | Fixed: `RegexOptions.NonBacktracking`; test `Like_ManyWildcardsAgainstLongText_FinishesPromptly` |
| E-03 | High | **Database will not open after a zero-filled log tail.** A change-log tail of 8 zero bytes, or a tail whose length header is below 12, throws `InvalidDataException: Invalid change-log record length at offset 0`. Tails of 3 bytes or a huge declared length are discarded safely. Zero-filled tails are a realistic outcome of an NTFS crash. | `Storage\ChangeLog.cs` (~89-132) | Verified |
| E-04 | Medium | **Wrong result.** `SELECT Name, COUNT(*) FROM T GROUP BY B` returns rows instead of an error for the non-grouped column `Name`. | `Execution\SelectEvaluator.cs` | Verified |
| E-05 | Medium | A truncated or empty snapshot file throws a raw `EndOfStreamException` rather than a friendly `InvalidDataException`, unlike a garbage file ("Not a Provident Foundations NetDb file."). | `Storage\SnapshotFile.cs` | Fixed: mapped to `InvalidDataException`; test `Open_TruncatedFile_ThrowsInvalidData` |
| E-06 | Medium | A byte flipped in the middle of the log was not reported (`discarded=0`, rows loaded). Check whether records are checksummed and whether silent corruption is possible. | `Storage\ChangeLog.cs` | Needs verification (probe intent and result ambiguous) |
| E-07 | Low | `TRUNCATE TABLE` does not reset identity (the next id continued at 7). | Execution | Verified |
| E-08 | Low | String comparison is case-insensitive (`'A' = 'a'` is true). This is a valid design choice but is undocumented. | Evaluation | Verified |
| E-09 | Low | Failed inserts consume identity values (same as SQL Server). Document it. | Execution | Verified |
| E-10 | Low | `SnapshotFile` may write through a shared fixed `path + ".tmp"`. This would matter only if two writers target one path. | `Storage\SnapshotFile.cs` (~38-53) | Needs verification |
| E-11 | High | **Backup overwrites the live file on a case variant.** On Windows and macOS, `Backup` to the database's own path in a different case wrote over the live file, corrupting the next open. | `Database.cs` (`Backup`) | Fixed: case-insensitive guard; test `Backup_ToCaseVariantOfLiveFile_IsRefused` |
| E-12 | Medium | **Second `Dispose` throws.** The gate was already disposed, so the final checkpoint raised `ObjectDisposedException` after a failed close. | `Database.cs` (`Dispose`) | Fixed: idempotent `Dispose`; test `Dispose_AfterFailedFinalCheckpoint_IsNoOpWhenCalledAgain` |
| E-13 | Low | `ExecuteAsync` could run the blocking write on the caller's context when parsing completed synchronously. | `Database.cs` (`ExecuteAsync`) | Fixed: write runs on the thread pool |
| E-14 | Low | If opening failed after a successful load, the store was not disposed; only `Load` was covered. | `Database.cs` (constructor) | Fixed: all constructor work is covered |

**Verified working** (use as the regression baseline):
NULL semantics (`= NULL`, `<>`, `NOT IN` with NULL, aggregates over NULLs); ORDER BY by alias and ordinal; TOP/LIMIT/OFFSET-FETCH;
DISTINCT; CASE/COALESCE/ISNULL/CAST/CONVERT; string functions; GETDATE/NEWID; parameters (a missing parameter errors, and an injection string
passed as a parameter is treated as data); FK enforcement, ON DELETE CASCADE, DROP TABLE blocked while referenced; bracketed and reserved
names; Unicode; comments; multi-statement scripts (the last result is returned); atomic script rollback; ALTER ADD NOT NULL rejected on a
populated table; overflow and divide-by-zero errors; 20 000-item IN lists; 3 000-term OR/AND chains; opening the same file twice is refused
with a clear `IOException`; 100 concurrent inserts gave 0 errors; `Backup` round-trip.

**Unsupported SQL** (clear errors, no crashes): RIGHT, FULL and CROSS joins, comma joins, subqueries (IN/scalar; EXISTS is supported), UNION, CTE/WITH, views, window functions, MERGE,
triggers, CHECK enforcement (parsed, then dropped), and `BEGIN TRANSACTION` as SQL (transactions are API-only via `ITransactionalDatabase`).

### 2.2 Management Studio shell

| ID | Sev | Finding | Where | Status |
|---|---|---|---|---|
| S-01 | High | **Final save can fail silently.** `CloseDatabaseAsync` sets `Success = true` after the checkpoint and again after `Dispose`, overwriting a checkpoint failure. The user is never told the last save failed. | `MainUI\DatabaseInstanceManager.cs` (~114-143) | Verified |
| S-02 | High | **App can exit before the final checkpoint.** `OnFormClosing` fire-and-forgets `PerformCloseDatabaseAsync()` (CS4014 is disabled for the whole file). That method also calls `CloseAll` a second time and touches a disposed form. | `MainUI\MainDialog.cs` (~357-371, ~1337) | Verified |
| S-03 | High | **Dead UI (partly resolved).** The Select Rows, Select Top Rows and Edit Rows handlers were empty, and double-clicking a table did nothing. They now open the table data grid (see T-G1..T-G8). | `MainDialog.cs`, `ObjectExplorerControl.cs:182`, `TableData\` | Resolved; the other stubs remain |
| S-04 | Medium | **Dead menu items.** `View > Output` and `View > Error List` handlers are empty. The README says they open the Messages tab. | `MainDialog.cs` (~853, ~867) | Verified |
| S-05 | Medium | **Unsaved SQL can be lost.** `QueryDocumentDialog.OnPreFormClosing` ignores the bool result of `Save(false)` when the user picks Yes. A failed or cancelled save still closes the document. | `QueryDocumentDialog.cs` (~282-298) | Verified |
| S-06 | Medium | `PerformNewDbCreationAsync` ignores the `CloseAll()` result. Reload does not check the close result. The user can cancel a save prompt and the flow continues anyway. | `MainDialog.cs` (~1281, ~1410) | Verified |
| S-07 | Medium | `CloseDatabase()` disposes the database but does not null the field, so `IsOpen` stays true and later calls hit a disposed object. | `DatabaseInstanceManager.cs` (~94) | Verified |
| S-08 | Medium | `QueryRunner.Run` copies every result set into `DataTable`s with no row cap, so a big SELECT can exhaust memory. Queries run on `Task.Run` with no cancellation. | `QueryRunner.cs` (15-70), `QueryDialogManager.cs` | Verified (code); impact needs a large-data test |
| S-09 | Medium | A background query may race with a database close or reload. | `QueryDialogManager.cs` | Needs verification |
| S-10 | Low | Empty `catch (Exception ex)` (unused `ex`, CS0168) in the diagnostics timer. It hides errors. | `MainDialog.cs` (~1108) | Verified |
| S-11 | Low | About 30 build warnings: `TableMenuGen*` unused fields (CS0169), 14 nullable warnings in `AboutDialog.cs`. | Studio | Verified |
| S-12 | Low | README names `QueryWorkspace`, but the code has `QueryDialogManager`. | `README.md` | Verified |

### 2.3 Table Designer

| ID | Sev | Finding | Where | Status |
|---|---|---|---|---|
| D-01 | Low | `IsDirty` is `_undo.Count > 0`. Making a change and then reversing it by hand leaves the document marked dirty. This is harmless but can prompt for a save needlessly. | `TableDesignerDialog.cs:83` | Verified |
| D-02 | Medium | The validator has no check that a foreign key's child and parent column types are compatible. The only type rule found is "identity cannot change type". The engine may reject it at apply time. | `TableDesignValidator.cs` | Verified (no check found by search); engine behaviour needs a test |
| D-03 | Low | Temporary rename names `__rename_N` are not checked for collisions with real column names. | `TableDesignScriptBuilder.cs:129-134` | Verified |
| D-04 | Low | The `_images` list (generated toolbar bitmaps) is never disposed. `Dispose` only disposes `_components`. | `TableDesignerDialog.cs:67`, `.Layout.cs:9,202,209` | Verified (small leak per designer) |
| D-05 | Low | Retype analysis does not block conversions that will fail on existing data. The applier warns but the failure comes at apply time. | `TableDesign*` | Needs verification |
| D-06 | Low | Length rules by type and reserved-word validation are weak. | `TableDesignValidator.cs` | Needs verification |
| D-07 | Low | Fixed pixel widths may clip at 150-200% DPI. | Layout | Needs verification |

Known engine limits surfaced by the designer: saved columns cannot be reordered, identity cannot be altered on a saved column, CHECK is parsed
then dropped, and defaults must be literals.

### 2.4 Repository, build and docs

| ID | Sev | Finding | Status |
|---|---|---|---|
| R-01 | High | `NetDb.Management.Studio.csproj` references `..\..\..\Windows\ui\Provident.Foundations.WinForms.Controls\…`, which is outside the repo. A standalone clone cannot build the Studio. | Verified |
| R-02 | Medium | There is no CI workflow, no LICENSE and no root README. `.editorconfig` is 48 bytes. | Verified |
| R-03 | Medium | The Studio has no tests apart from the Table Designer. Nothing covers `QueryRunner`, the `MainDialog` flows, the object explorer or syntax highlighting. The library suite (267 tests) has nothing for deep nesting, LIKE backtracking or torn-log tails. | Verified |
| R-04 | Low | Zero-byte tracked files: `Controls\AdvancedLabel.cs`, `DriveItemControl.cs`, `ProvidentButton.cs`, `SimpleGaugeControl.cs`, `VerticalLabel.cs`; `NetDb.Management- Studio\AboutDialog.Designer.cs` (folder name has a stray space); `MainDialog.Commands.cs`; `MainDialog.cs`; `QueryDocument.cs`; `Provident.Foundations.NetDb\TestScriptSource.cs`; and everything under `session-state\files\`. | Verified |
| R-05 | Low | Tooling folders (`.agents\skills`) are tracked. | Verified |
| R-06 | Low | The library README claims the Studio offers "importing and exporting data" and "reports", which do not exist. It also has typos ("lighweight", "storasge", "single-used"). The library is 0.9.1.0 (alpha). | Verified |

### 2.5 Suggested fix order

1. E-01, E-02 and E-03 (crash, hang and recovery, all small): add a parser depth limit (for example 200), a `Regex` match timeout or a hand-written LIKE matcher, and tolerance for zero or short-header tails (discard like a torn tail).
2. S-01, S-02, S-07: await the close, report real checkpoint failures, and null the database field.
3. S-03, S-04: implement or hide the stubs.
4. S-05, S-06: honour save/close results.
5. E-04, then the R-01 build path (a `ProjectReference` inside the repo or a NuGet package) and a CI workflow.

## 3. QA test plan

### 3.1 Strategy

* **Levels:** unit (engine, designer core), integration (database files, Studio flows against a temp file), UI automation (STA-thread WinForms tests, as in `TableDesignerDialogTests`), manual exploratory (checklists below).
* **Environments:** Windows 10 and 11; .NET 11 SDK; DPI 100%, 150% and 200%; one and two monitors; light and high-contrast themes; local NTFS plus a network share and a removable drive for persistence tests.
* **Data sets:** empty; small (10 rows); medium (100 k rows); large (1 M rows, the largest the engine supports); wide (200 columns); Unicode and long-text content.
* **Running tests:** from the repository root, use `dotnet test --project NetDb.Management.Studio.Test` and `dotnet test --project Provident.Foundations.NetDb.Test`. The projects use Microsoft Testing Platform; filter with `-- --filter-class "*Name*"`. Tests can also be run in Visual Studio Test Explorer. Run CLI tests by project: the solution contains a Visual Studio installer project that `dotnet test --solution` cannot load. Studio tests run serially to avoid concurrent WinForms initialization.
* **Entry criteria:** clean-clone build with 0 errors; all existing automated tests pass.
* **Exit criteria:** no open Critical or High defects; all P1 cases pass; automated suites green; every Verified finding in section 2 fixed or accepted in writing.
* **Defects:** record ID, build, steps, expected, actual, severity (section 1), attachments (database file, log file, SQL).

### 3.2 Engine and SQL

| ID | Area | Case | Expected |
|---|---|---|---|
| T-E1 | Robustness | Parse an expression nested 100, 400, 1000, 5000 deep (run it in a child process). | A clear error beyond the limit. No process death. |
| T-E2 | Robustness | `LIKE '%a%a%a…c'` against a 5000-character value; patterns with `_`, `[ ]`, an escape and an empty string. | Completes within seconds, or a timeout error. |
| T-E3 | DDL | CREATE/ALTER/DROP: add, rename and drop columns; defaults; PK, UNIQUE, FK; ALTER ADD NOT NULL on populated and empty tables. | Rules enforced and errors clear. |
| T-E4 | DML | INSERT (multi-row, DEFAULT, identity), UPDATE and DELETE with and without WHERE, affected-row counts. | Counts correct. Constraint violations roll back the whole statement. |
| T-E5 | NULLs | `= NULL`, `IS NULL`, `NOT IN` with NULL, aggregates, ORDER BY with NULLs, UNIQUE with several NULLs. | Standard three-valued logic. |
| T-E6 | Types | Boundary values for every type, overflow, divide by zero, CAST/CONVERT round trips, date/time edge cases, decimals and rounding. | Errors, not wrap-around. |
| T-E7 | GROUP BY | Non-grouped column with and without an aggregate, HAVING, GROUP BY expression and alias, empty set. | Non-grouped columns are rejected (E-04). |
| T-E8 | Identity | Insert, delete, TRUNCATE, failed insert, restart and reopen. | Document the behaviour and keep it stable. |
| T-E9 | Constraints | FK insert/update/delete, CASCADE, self-reference, circular references, DROP of a referenced table. | Enforced. |
| T-E10 | Scripts | Multi-statement script fails at statement N. | The entire script rolls back. |
| T-E11 | Security | Names with quotes, brackets and keywords; defaults containing quotes; SQL injected through parameters. | Treated as data and identifiers. |
| T-E12 | Unsupported | RIGHT/FULL/CROSS JOIN, comma joins, subquery, UNION, WITH, CREATE VIEW. | Clear "not supported" error. |

### 3.3 Persistence and recovery

| ID | Case | Expected |
|---|---|---|
| T-P1 | Write, close and reopen; compare all tables. | Identical. |
| T-P2 | Kill the process after N commits (use `Environment.FailFast`), reopen. | All committed changes present. |
| T-P3 | Truncate the log tail by 1, 3, 8 and 12 bytes; append 8 zero bytes; append a length header below 12; append a huge declared length. | Opens, discards the tail and reports `DiscardedLogTailBytes` (**fails today for zero and short headers, E-03**). |
| T-P4 | Flip bytes in the middle of the log and the snapshot. | Detected, with a clear error, or documented. |
| T-P5 | Empty, truncated and garbage snapshot files. | A clear `InvalidDataException` for each (E-05). |
| T-P6 | Open the same file from two processes. | Second open refused with a clear message. |
| T-P7 | `Backup` while writers are active; restore and compare. | Consistent. |
| T-P8 | Full disk, read-only file, file on a removed drive, antivirus lock. | Error reported. The previous snapshot stays intact. |
| T-P9 | Checkpoint failure during close in the Studio. | The user is told the final save failed (S-01). |

### 3.4 Concurrency

| ID | Case | Expected |
|---|---|---|
| T-C1 | 200 parallel inserts, queries and updates on a few tables. | No errors, correct final counts. |
| T-C2 | Readers during a long write; writer during a long read. | No torn reads. |
| T-C3 | Transaction conflicts and rollback under load. | Consistent. |
| T-C4 | Dispose or close while queries run. | Orderly failure, no crash (S-09). |

### 3.5 Management Studio manual checklist

| ID | Area | Cases |
|---|---|---|
| T-S1 | Startup and shutdown | Start with no database; File > New/Open/Recent; close with unsaved queries (Yes, No, Cancel); close while a query runs; close while the checkpoint fails; verify data persisted after exit (S-01, S-02). |
| T-S2 | Query editor | Run all, run selection, empty text, syntax error, multi-statement result sets, Ctrl+S/Open/Save As, failed save and then close (S-05), highlighting for long lines, large scripts, tabs and Unicode. |
| T-S3 | Results | Grid with NULL, long text, binary, large values; copy cells and rows; many columns; a 1 M-row SELECT (S-08); resize. |
| T-S4 | Object explorer | Refresh after DDL; context menus per node type; double-click a table (S-03); rename or delete from the tree; filter; keyboard navigation. |
| T-S5 | View menu and messages | Output and Error List open the messages pane (S-04); message pane content, clear and copy. |
| T-S6 | Database menu | New/Reload/Backup/Check actions; cancel at each prompt (S-06). |
| T-S7 | Windows | MDI tile/cascade, many open documents, multi-monitor, restore from minimised, the "main shell" look at every DPI. |
| T-S8 | Accessibility | Keyboard-only use, tab order, screen-reader names, high contrast, 200% scaling, focus visibility. |

### 3.6 Table Designer

| ID | Cases |
|---|---|
| T-D1 | New table: add columns of every type, set PK, identity, nullability, defaults, descriptions and comments; Save; check the generated script and `COMMENT ON` text. |
| T-D2 | Existing table: rename, retype, add, drop and reorder columns (reorder is blocked for saved tables); populated tables; failing retype on existing data (D-05); apply failure leaves the table unchanged. |
| T-D3 | Keys: composite PK, unique, FK with CASCADE, FK with incompatible types (D-02), self-reference; rename and drop. |
| T-D4 | Undo and redo: typing, row insert/delete, drag, make-then-reverse a change (D-01), coalescing, Revert. |
| T-D5 | Type-name toggle: SQL and .NET names, switching with unsaved edits, reopening, typing a name of either kind, and persistence across sessions (currently resets to the default). |
| T-D6 | Close with unsaved changes (Save/Discard/Cancel); open the same table in two designers; DDL changed elsewhere while the designer is open. |
| T-D7 | Rename chains and swaps (A→B, B→A); column named `__rename_0` (D-03). |
| T-D8 | Open and close 50 designers and watch GDI object counts (D-04). |

### 3.6a Table Data Grid

| ID | Cases |
|---|---|
| T-G1 | Open from double-click, Select Rows, Select Top Rows (read only) and Edit Rows / Database > Edit Rows (editable); open the same table twice (one window, editing switched on). |
| T-G2 | Add a row in the placeholder row with every column type; identity and default hints; a required column left blank; duplicate key; a NOT NULL bit left alone (saved as false); text longer than the column. |
| T-G3 | Change cells (text, number, date, time, GUID, bool tri-state), invalid text (stays in the cell with an error, Esc restores), then move rows to save; Revert Row; Set NULL on nullable and NOT NULL columns. |
| T-G4 | Failed rows: they stay red with the reason, the info bar jumps to them, Save, Refresh, Edit off and close each ask before discarding. |
| T-G5 | Delete one, many, and unsaved rows; delete blocked by a foreign key (nothing is deleted); a table with no primary key and identical twin rows. |
| T-G6 | Another window changes or deletes a row, then save here ("no longer exists"); the row limit (200 to 50,000) and the "n of N rows shown" note; sort both ways with NULLs; a 100 k-row table scrolls smoothly. |
| T-G7 | Table redesigned or dropped while the grid is open (Refresh); close the database with a grid open. |
| T-G8 | Keyboard use: Ctrl+S, F5, Insert, Delete, Ctrl+0, F2, Tab through cells; screen-reader names; high DPI; copy cells to the clipboard. |

### 3.7 Performance, robustness and build

| ID | Case |
|---|---|
| T-X1 | Load, query and checkpoint times at 10 k, 100 k and 1 M rows; memory use; checkpoint duration while querying. |
| T-X2 | Worst-case queries: wide rows, large IN lists, long LIKE, large ORDER BY and DISTINCT. |
| T-X3 | Clean clone on a machine without the sibling `Windows\ui` repo: build must succeed (R-01). Build with `--no-incremental` and verify warnings do not grow. |
| T-X4 | Install and run on a clean Windows VM; confirm no stray files are written next to the exe. |

### 3.8 Regression and automation

* Add a test for every fixed finding (E-01 to E-05, S-01, S-05 to S-07, D-01 to D-03).
* Add property or fuzz tests for the SQL parser (random nesting and tokens), and for log recovery (random tail bytes).
* Add Studio tests for `QueryRunner`, `DatabaseInstanceManager` and the close flows with fake databases.
* Run all tests plus a `--no-incremental` build in CI on every push and pull request, and publish test results and code coverage.
* Treat new warnings as errors for the library (already so for CS1591). Add analyzers and a real `.editorconfig`.

## 4. Feature suggestions

Priority: P1 = high value, small to medium effort. P2 = valuable. P3 = nice to have.

### 4.1 SQL engine

| Pri | Feature | Notes |
|---|---|---|
| P1 | RIGHT/FULL/CROSS JOIN | INNER and LEFT joins are supported; the rest are not. |
| P1 | Subqueries (IN, EXISTS, scalar) | Needed for common queries. |
| P1 | SQL `BEGIN/COMMIT/ROLLBACK` | The API already supports transactions. |
| P1 | Standards-correct GROUP BY and TRUNCATE identity reset | E-04, E-07. |
| P2 | UNION/UNION ALL, CTEs | |
| P2 | Indexes and `EXPLAIN` | Performance at 100 k+ rows. |
| P2 | Views | Also appear in the explorer. |
| P2 | CHECK constraint enforcement; expression defaults (for example `GETDATE()`) | The designer already accepts CHECK input. |
| P3 | Window functions, MERGE, triggers | |

### 4.2 Management Studio

| Pri | Feature | Notes |
|---|---|---|
| P1 | **Select Rows / Top N / Edit Rows** grid | Done: the table data grid. Follow-ups: filter and search box, export, paste from Excel, binary and large-text editors. |
| P1 | Working Output/Error List panes, row limit and cancel for queries | S-04, S-08. |
| P1 | Data import and export (CSV, JSON, SQL INSERT scripts) | The library README already promises it. |
| P2 | Query history and saved snippets; multiple result tabs with paging | |
| P2 | Find/Replace, IntelliSense/autocomplete for tables, columns and keywords, SQL formatting | |
| P2 | Schema diagram (tables, PK and FK lines), "Generate scripts" wizard (schema and/or data) | |
| P2 | Persistent settings: recent files, window layout, type-name preference, editor font | |
| P3 | Dark theme, customizable shortcuts, Check-integrity and Compact commands, a status-bar row count and timing | |

### 4.3 Table Designer

| Pri | Feature |
|---|---|
| P1 | Foreign-key type compatibility check; warn before failing retypes (D-02, D-05) |
| P2 | Column reordering of saved tables via an automated rebuild (create new, copy, swap) |
| P2 | Index, constraint and FK designer tabs; rename support |
| P2 | Data preview and dry-run (show affected row counts before applying) |
| P3 | Copy/duplicate a table design; export design as script or Markdown; relationship diagram |

### 4.4 Quality and project

| Pri | Feature |
|---|---|
| P1 | Fix the Studio build dependency (R-01); add a CI workflow; add LICENSE and a root README |
| P1 | Remove the zero-byte and stray files (R-04, R-05); correct the README claims and typos (S-12, R-06) |
| P2 | `.editorconfig` and analyzers; code coverage; benchmark project (BenchmarkDotNet) for the parser, LIKE, scans and checkpoint |
| P2 | Structured logging for the Studio instead of swallowed exceptions (S-10) |
| P3 | Installer or `dotnet tool` packaging; NuGet package for the library; sample databases |
