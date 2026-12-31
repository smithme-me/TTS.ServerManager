namespace TTS.ServerManager.ViewModels;

/// <summary>The sort order of a table, by one column at a time. Rows that compare as equal keep the order of the list.</summary>
internal sealed class TableSort<T>
{
    private readonly Func<T, string>[] _keys;
    private readonly Action _changed;

    public TableSort(Action changed, params (string Label, Func<T, string> Key)[] columns)
    {
        _changed = changed;
        _keys = [.. columns.Select(c => c.Key)];
        Columns = [.. columns.Select(c => new SortColumnViewModel(c.Label, Sort))];
    }

    public IReadOnlyList<SortColumnViewModel> Columns { get; }

    public IEnumerable<T> Apply(IEnumerable<T> rows)
    {
        for (int i = 0; i < _keys.Length; i++)
        {
            if (Columns[i].IsAscending)
            {
                return rows.OrderBy(_keys[i], StringComparer.OrdinalIgnoreCase);
            }

            if (Columns[i].IsDescending)
            {
                return rows.OrderByDescending(_keys[i], StringComparer.OrdinalIgnoreCase);
            }
        }

        return rows;
    }

    private void Sort(SortColumnViewModel column)
    {
        (bool ascending, bool descending) = (column is { IsAscending: false, IsDescending: false }, column.IsAscending);
        foreach (SortColumnViewModel other in Columns)
        {
            other.IsAscending = false;
            other.IsDescending = false;
        }

        column.IsAscending = ascending;
        column.IsDescending = descending;
        _changed();
    }
}
