using System.Data.Common;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Fills a <see cref="System.Data.DataSet"/> from NetDb commands, and sends its changes back
/// through the commands the caller sets.
/// </summary>
public sealed class NetDbDataAdapter : DbDataAdapter
{
    /// <summary>
    /// Makes an adapter with no commands.
    /// </summary>
    public NetDbDataAdapter()
    {
    }

    /// <summary>
    /// Makes an adapter that fills from a command.
    /// </summary>
    /// <param name="selectCommand">The command that reads the rows.</param>
    public NetDbDataAdapter(NetDbCommand selectCommand) => SelectCommand = selectCommand;

    /// <summary>
    /// Makes an adapter that fills from a query.
    /// </summary>
    /// <param name="selectCommandText">The query.</param>
    /// <param name="connection">The connection to run it on.</param>
    public NetDbDataAdapter(string selectCommandText, NetDbConnection connection) =>
        SelectCommand = new NetDbCommand(selectCommandText, connection);
}
