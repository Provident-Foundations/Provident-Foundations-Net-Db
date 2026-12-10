using System.Collections;
using System.Data.Common;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// The parameters of a <see cref="NetDbCommand"/>.
/// </summary>
/// <remarks>
/// Names are matched without regard to case or a leading @, : or $, as the SQL matches them.
/// </remarks>
public sealed class NetDbParameterCollection : DbParameterCollection
{
    private readonly List<NetDbParameter> items = [];

    /// <inheritdoc/>
    public override int Count => items.Count;

    /// <inheritdoc/>
    public override object SyncRoot => ((ICollection)items).SyncRoot;

    /// <summary>
    /// Gets or replaces the parameter at a position.
    /// </summary>
    /// <param name="index">The position, from 0.</param>
    /// <returns>
    /// The parameter.
    /// </returns>
    public new NetDbParameter this[int index]
    {
        get => items[index];
        set => items[index] = value;
    }

    /// <summary>
    /// Gets or replaces the parameter of a name.
    /// </summary>
    /// <param name="parameterName">The name.</param>
    /// <returns>
    /// The parameter.
    /// </returns>
    /// <exception cref="IndexOutOfRangeException">
    /// No parameter has that name.
    /// </exception>
    public new NetDbParameter this[string parameterName]
    {
        get => items[Find(parameterName)];
        set => items[Find(parameterName)] = value;
    }

    /// <summary>
    /// Adds a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>
    /// <paramref name="parameter"/>.
    /// </returns>
    public NetDbParameter Add(NetDbParameter parameter)
    {
        items.Add(parameter);
        return parameter;
    }

    /// <summary>
    /// Adds a parameter of a name and value.
    /// </summary>
    /// <param name="parameterName">The name, with or without its @.</param>
    /// <param name="value">The value; null or <see cref="DBNull"/> for NULL.</param>
    /// <returns>
    /// The new parameter.
    /// </returns>
    public NetDbParameter AddWithValue(string parameterName, object? value) => Add(new NetDbParameter(parameterName, value));

    /// <inheritdoc/>
    public override int Add(object value)
    {
        items.Add(Cast(value));
        return items.Count - 1;
    }

    /// <inheritdoc/>
    public override void AddRange(Array values)
    {
        foreach (object value in values)
        {
            Add(value);
        }
    }

    /// <inheritdoc/>
    public override void Clear() => items.Clear();

    /// <inheritdoc/>
    public override bool Contains(object value) => value is NetDbParameter p && items.Contains(p);

    /// <inheritdoc/>
    public override bool Contains(string value) => IndexOf(value) >= 0;

    /// <inheritdoc/>
    public override void CopyTo(Array array, int index) => ((ICollection)items).CopyTo(array, index);

    /// <inheritdoc/>
    public override IEnumerator GetEnumerator() => items.GetEnumerator();

    /// <inheritdoc/>
    public override int IndexOf(object value) => value is NetDbParameter p ? items.IndexOf(p) : -1;

    /// <inheritdoc/>
    public override int IndexOf(string parameterName) =>
        items.FindIndex(p => Bare(p.ParameterName).Equals(Bare(parameterName), StringComparison.OrdinalIgnoreCase));

    /// <inheritdoc/>
    public override void Insert(int index, object value) => items.Insert(index, Cast(value));

    /// <inheritdoc/>
    public override void Remove(object value) => items.Remove(Cast(value));

    /// <inheritdoc/>
    public override void RemoveAt(int index) => items.RemoveAt(index);

    /// <inheritdoc/>
    public override void RemoveAt(string parameterName) => items.RemoveAt(Find(parameterName));

    /// <inheritdoc/>
    protected override DbParameter GetParameter(int index) => items[index];

    /// <inheritdoc/>
    protected override DbParameter GetParameter(string parameterName) => items[Find(parameterName)];

    /// <inheritdoc/>
    protected override void SetParameter(int index, DbParameter value) => items[index] = Cast(value);

    /// <inheritdoc/>
    protected override void SetParameter(string parameterName, DbParameter value) => items[Find(parameterName)] = Cast(value);

    /// <summary>
    /// Finds the position of the parameter of a name.
    /// </summary>
    /// <param name="parameterName">The name.</param>
    /// <returns>
    /// The position.
    /// </returns>
    /// <exception cref="IndexOutOfRangeException">
    /// No parameter has that name.
    /// </exception>
    private int Find(string parameterName) => IndexOf(parameterName) is var index and >= 0
        ? index
        : throw new IndexOutOfRangeException($"The command has no parameter named {parameterName}.");

    /// <summary>
    /// Strips a name's leading @, : or $.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The bare name.
    /// </returns>
    private static string Bare(string name) => name.TrimStart('@', ':', '$');

    /// <summary>
    /// Checks that an object is a NetDb parameter.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>
    /// The parameter.
    /// </returns>
    /// <exception cref="InvalidCastException">
    /// It is not a <see cref="NetDbParameter"/>.
    /// </exception>
    private static NetDbParameter Cast(object? value) => value as NetDbParameter
        ?? throw new InvalidCastException($"Expected a NetDbParameter but found {value?.GetType().Name ?? "null"}.");
}
