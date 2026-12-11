namespace NetDb.Management.Studio.Events
{
    /// <summary>
    /// Provides an event handler delegate for data table events for the UI.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
    public delegate void TableEventHandler(object? sender, TableEventArgs e);
}
