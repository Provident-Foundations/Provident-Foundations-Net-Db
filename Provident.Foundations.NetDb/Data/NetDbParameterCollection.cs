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
    private readonly List<NetDbParameter> _items = [];

    /// <inheritdoc/>
    public override int Count => _items.Count;

    /// <inheritdoc/>
    public override object SyncRoot => ((ICollection)_items).SyncRoot;

    /// <summary>
    /// Gets or replaces the parameter at a position.
    /// </summary>
    /// <param name="index">The position, from 0.</param>
    /// <returns>
    /// The parameter.
    /// </returns>
    public new NetDbParameter this[int index]
    {
        get => _items[index];
        set => _items[index] = value;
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
        get => _items[Find(parameterName)];
        set => _items[Find(parameterName)] = value;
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
        _items.Add(parameter);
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
        _items.Add(Cast(value));
        return _items.Count - 1;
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
    public override void Clear() => _items.Clear();

    /// <inheritdoc/>
    public override bool Contains(object value) => value is NetDbParameter p && _items.Contains(p);

    /// <inheritdoc/>
    public override bool Contains(string value) => IndexOf(value) >= 0;

    /// <inheritdoc/>
    public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

    /// <inheritdoc/>
    public override IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public override int IndexOf(object value) => value is NetDbParameter p ? _items.IndexOf(p) : -1;

    /// <inheritdoc/>
    public override int IndexOf(string parameterName) =>
        _items.FindIndex(p => Bare(p.ParameterName).Equals(Bare(parameterName), StringComparison.OrdinalIgnoreCase));

    /// <inheritdoc/>
    public override void Insert(int index, object value) => _items.Insert(index, Cast(value));

    /// <inheritdoc/>
    public override void Remove(object value) => _items.Remove(Cast(value));

    /// <inheritdoc/>
    public override void RemoveAt(int index) => _items.RemoveAt(index);

    /// <inheritdoc/>
    public override void RemoveAt(string parameterName) => _items.RemoveAt(Find(parameterName));

    /// <inheritdoc/>
    protected override DbParameter GetParameter(int index) => _items[index];

    /// <inheritdoc/>
    protected override DbParameter GetParameter(string parameterName) => _items[Find(parameterName)];

    /// <inheritdoc/>
    protected override void SetParameter(int index, DbParameter value) => _items[index] = Cast(value);

    /// <inheritdoc/>
    protected override void SetParameter(string parameterName, DbParameter value) => _items[Find(parameterName)] = Cast(value);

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
