using System.Data;
using System.Diagnostics;
using Provident.Foundations.NetDb.Execution;

namespace Provident.Foundations.NetDb.Transactions;

/// <summary>
/// Records what the current write changes, so that it can be accepted or undone as a whole, and
/// guards rows against changes made outside a write or that could not be undone.
/// </summary>
/// <remarks>
/// Schema changes are made through <see cref="Do"/>, which records how to undo each. Row changes
/// are left pending and recorded by the row events of every watched table. Used only by the thread
/// that holds the write lock, except the guards, which every thread trips.
/// </remarks>
/// <param name="gate">The database's lock, which tells the guards whether a write is under way.</param>
internal sealed class ChangeTracker(DatabaseLock gate)
{
    /// <summary>
    /// The current write's undo actions, in the order their changes were made.
    /// </summary>
    private readonly List<Action> _undo = [];

    /// <summary>
    /// Actions to run once the current write has been accepted.
    /// </summary>
    private readonly List<Action> _afterCommit = [];

    /// <summary>
    /// The rows the current write has added, changed or deleted.
    /// </summary>
    private readonly HashSet<DataRow> _changedRows = [];

    /// <summary>
    /// True while the tracker itself accepts, rejects or restores rows, which the guards let through.
    /// </summary>
    private bool _settling;

    /// <summary>
    /// True when the current write has changed the schema.
    /// </summary>
    public bool HasSchemaChanges => _undo.Count > 0;

    /// <summary>
    /// The rows the current write has added, changed or deleted, in no particular order.
    /// </summary>
    public IReadOnlyCollection<DataRow> ChangedRows => _changedRows;

    /// <summary>
    /// Makes a schema change and records how to undo it.
    /// </summary>
    /// <param name="apply">The change; when it throws, nothing is recorded.</param>
    /// <param name="revert">Undoes the change, given the schema as <paramref name="apply"/> left it.</param>
    public void Do(Action apply, Action revert)
    {
        Debug.Assert(gate.HoldsWrite, "Schema changes happen only inside a write.");
        apply();
        _undo.Add(revert);
    }

    /// <summary>
    /// Schedules an action for when the current write has been accepted.
    /// </summary>
    /// <param name="action">The action.</param>
    public void AfterCommit(Action action) => _afterCommit.Add(action);

    /// <summary>
    /// Accepts the current write: its rows become unchanged, then its after-commit actions run.
    /// </summary>
    public void Commit()
    {
        _settling = true;
        try
        {
            foreach (DataRow row in _changedRows)
            {
                if (row.RowState is not (DataRowState.Detached or DataRowState.Unchanged))
                {
                    row.AcceptChanges();
                }
            }

            foreach (Action action in _afterCommit)
            {
                action();
            }
        }
        finally
        {
            _settling = false;
        }
    }

    /// <summary>
    /// Undoes the current write: its row changes are rejected, then its schema changes are undone
    /// newest first.
    /// </summary>
    /// <remarks>
    /// Rejecting rows first returns every row to its value when the write began, the value each
    /// schema undo expects. Constraints are not enforced meanwhile, since the rows may briefly break
    /// keys the write added; enforcing them again at the end checks the restored database.
    /// </remarks>
    /// <param name="set">The set that holds the tables.</param>
    public void Rollback(DataSet set)
    {
        _settling = true;
        try
        {
            set.EnforceConstraints = false;
            foreach (DataRow row in _changedRows)
            {
                if (row.RowState is not (DataRowState.Detached or DataRowState.Unchanged))
                {
                    row.RejectChanges();
                }
            }

            for (int k = _undo.Count - 1; k >= 0; k--)
            {
                _undo[k]();
            }
        }
        finally
        {
            _settling = false;
            set.EnforceConstraints = true;
        }
    }

    /// <summary>
    /// Forgets the write just accepted or undone, ready for the next.
    /// </summary>
    public void Reset()
    {
        _undo.Clear();
        _afterCommit.Clear();
        _changedRows.Clear();
    }

    /// <summary>
    /// Starts guarding and tracking a table's rows.
    /// </summary>
    /// <param name="table">The table.</param>
    public void Watch(DataTable table)
    {
        Unwatch(table);
        table.RowChanging += OnRowChanging;
        table.RowDeleting += OnRowChanging;
        table.RowChanged += OnRowChanged;
        table.RowDeleted += OnRowChanged;
        table.TableClearing += OnTableClearing;
    }

    /// <summary>
    /// Stops guarding and tracking a table's rows, as when it leaves the database.
    /// </summary>
    /// <param name="table">The table.</param>
    public void Unwatch(DataTable table)
    {
        table.RowChanging -= OnRowChanging;
        table.RowDeleting -= OnRowChanging;
        table.RowChanged -= OnRowChanged;
        table.RowDeleted -= OnRowChanged;
        table.TableClearing -= OnTableClearing;
    }

    /// <summary>
    /// Refuses a row change made outside a write, or one that a write could not undo.
    /// </summary>
    /// <param name="sender">The table.</param>
    /// <param name="e">The change about to happen.</param>
    /// <exception cref="InvalidOperationException">
    /// The change is refused; the row is left as it was.
    /// </exception>
    private void OnRowChanging(object sender, DataRowChangeEventArgs e)
    {
        if (_settling)
        {
            return;
        }

        if (!gate.HoldsWrite)
        {
            throw new InvalidOperationException("Rows can be changed only inside Database.Write or Database.Execute.");
        }

        if (e.Action is not (DataRowAction.Add or DataRowAction.Change or DataRowAction.Delete or DataRowAction.Nothing))
        {
            throw new InvalidOperationException(
                $"Inside Database.Write, {e.Action} cannot be undone. Changes are accepted when Write returns; delete rows with DataRow.Delete.");
        }
    }

    /// <summary>
    /// Records a row that the current write added, changed or deleted.
    /// </summary>
    /// <param name="sender">The table.</param>
    /// <param name="e">The change that happened.</param>
    private void OnRowChanged(object sender, DataRowChangeEventArgs e)
    {
        if (sender is DataTable table)
        {
            SqlIndexCatalog.Invalidate(table);
        }

        if (!_settling && e.Action is DataRowAction.Add or DataRowAction.Change or DataRowAction.Delete)
        {
            _changedRows.Add(e.Row);
        }
    }

    /// <summary>
    /// Refuses <see cref="DataTable.Clear"/>, whose removed rows could not be restored.
    /// </summary>
    /// <param name="sender">The table.</param>
    /// <param name="e">The clear about to happen.</param>
    /// <exception cref="InvalidOperationException">
    /// Always, unless the tracker itself is clearing.
    /// </exception>
    private void OnTableClearing(object sender, DataTableClearEventArgs e)
    {
        if (!_settling)
        {
            throw new InvalidOperationException($"Table '{e.TableName}' cannot be cleared; delete its rows with DataRow.Delete inside Database.Write.");
        }
    }
}
