namespace NetDb.Management.Studio.Controls;

/// <summary>
/// A grid that starts editing a cell as soon as the user enters it, and moves on to the next cell that can be edited
/// when the user finishes a cell with the Enter key.
/// </summary>
public class EditGridView : DataGridView
{
    #region Private Fields
    private bool _headerClicked;
    #endregion

    #region Private Types
    private enum AdvanceResult
    {
        NoCandidate,
        Moved,
        Stayed,
    }
    #endregion

    #region Protected Methods / Functions
    /// <inheritdoc />
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        QueueEdit(CurrentCellAddress);
    }

    /// <inheritdoc />
    protected override void OnCellEnter(DataGridViewCellEventArgs e)
    {
        base.OnCellEnter(e);
        QueueEdit(new Point(e.ColumnIndex, e.RowIndex));
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Clicking a header selects a row or column; it must not start editing a cell.
        _headerClicked = HitTest(e.X, e.Y).Type is DataGridViewHitTestType.RowHeader or DataGridViewHitTestType.ColumnHeader
            or DataGridViewHitTestType.TopLeftHeader;
        base.OnMouseDown(e);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _headerClicked = false;
    }

    /// <inheritdoc />
    protected override bool ProcessDataGridViewKey(KeyEventArgs e)
    {
        _headerClicked = false;
        return base.ProcessDataGridViewKey(e);
    }

    /// <inheritdoc />
    protected override bool ProcessDialogKey(Keys keyData)
    {
        _headerClicked = false;
        bool plainEnter = (keyData & Keys.KeyCode) == Keys.Enter && (keyData & (Keys.Control | Keys.Alt)) == 0;
        if (!plainEnter || ReadOnly || EditMode == DataGridViewEditMode.EditProgrammatically || CurrentCellAddress.X < 0 || CurrentCellAddress.Y < 0)
        {
            return base.ProcessDialogKey(keyData);
        }

        Point origin = CurrentCellAddress;
        AdvanceResult result = MoveToNextEditableCell(origin);
        if (result != AdvanceResult.NoCandidate)
        {
            return true;
        }

        // Nothing follows the cell yet. Finishing it may add a row (the empty row at the end of a data grid), so look again afterwards.
        bool handled = base.ProcessDialogKey(keyData);
        if (IsHandleCreated)
        {
            BeginInvoke(() =>
            {
                if (!IsDisposed && !IsCurrentCellInEditMode && CurrentCellAddress == origin)
                {
                    MoveToNextEditableCell(origin);
                }
            });
        }

        return handled;
    }
    #endregion

    #region Private Methods / Functions
    private void QueueEdit(Point cell)
    {
        if (!IsHandleCreated || IsDisposed || cell.X < 0 || cell.Y < 0 || _headerClicked)
        {
            return;
        }

        // Editing starts after the grid has finished changing cells, because a cell cannot be edited from inside the event.
        BeginInvoke(() =>
        {
            if (!IsDisposed && Focused && !ReadOnly && EditMode != DataGridViewEditMode.EditProgrammatically
                && !IsCurrentCellInEditMode && CurrentCellAddress == cell)
            {
                TryBeginEdit();
            }
        });
    }

    private bool TryBeginEdit()
    {
        try
        {
            return CurrentCell is not null && BeginEdit(true);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private AdvanceResult MoveToNextEditableCell(Point origin)
    {
        bool tried = false;
        foreach (Point next in NextCandidates(origin))
        {
            if (next.Y >= RowCount)
            {
                break;
            }

            tried = true;
            try
            {
                CurrentCell = this[next.X, next.Y];
            }
            catch (InvalidOperationException)
            {
                // The cell being left holds a value that cannot be accepted, so the user stays on it.
                return AdvanceResult.Stayed;
            }

            if (TryBeginEdit())
            {
                return AdvanceResult.Moved;
            }
        }

        if (!tried)
        {
            return AdvanceResult.NoCandidate;
        }

        try
        {
            CurrentCell = this[origin.X, origin.Y];
        }
        catch (InvalidOperationException)
        {
            // The grid stays where it is.
        }

        return AdvanceResult.Stayed;
    }

    private IEnumerable<Point> NextCandidates(Point origin)
    {
        int originOrder = Columns[origin.X].DisplayIndex;
        List<DataGridViewColumn> columns = Columns.Cast<DataGridViewColumn>().Where(c => c.Visible && !c.ReadOnly).OrderBy(c => c.DisplayIndex).ToList();
        for (int row = origin.Y; row < RowCount; row++)
        {
            DataGridViewElementStates state = Rows.GetRowState(row);
            if (!state.HasFlag(DataGridViewElementStates.Visible) || state.HasFlag(DataGridViewElementStates.ReadOnly))
            {
                continue;
            }

            foreach (DataGridViewColumn column in columns)
            {
                if (row == origin.Y && column.DisplayIndex <= originOrder)
                {
                    continue;
                }

                yield return new Point(column.Index, row);
            }
        }
    }
    #endregion
}
