using System.Data;

namespace NetDb.Management.Studio.Events
{
    /// <summary>
    /// Defines the arguments for events that use <see cref="DataTable"/> instances as event data.
    /// </summary>
    /// <seealso cref="System.EventArgs" />
    public sealed class TableEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TableEventArgs"/> class.
        /// </summary>
        public TableEventArgs()
        {
        }
        /// <summary>
        /// Initializes a new instance of the <see cref="TableEventArgs"/> class.
        /// </summary>
        /// <param name="table">
        /// The <see cref="DataTable"/> instance being referenced in the event.
        /// </param>
        public TableEventArgs(DataTable? table)
        {
            Table = table;
        }
        /// <summary>
        /// Finalizes an instance of the <see cref="TableEventArgs"/> class.
        /// </summary>
        ~TableEventArgs()
        {
            Table = null;
        }

        /// <summary>
        /// Gets or sets the reference to the <see cref="DataTable"/> instance being referenced in the event.
        /// </summary>
        /// <value>
        /// The <see cref="DataTable"/> instance being referenced in the event, or <b>null</b>.
        /// </value>
        public DataTable? Table
        {
            get; set;
        }
    }
}
