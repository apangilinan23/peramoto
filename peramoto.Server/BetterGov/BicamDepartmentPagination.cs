namespace peramoto.Server.BetterGov;

public sealed class BicamDepartmentPagination(string departmentId)
{
    private readonly HashSet<string> cursors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> parents = new(StringComparer.Ordinal);
    private int? expectedTotal;
    private int received;
    private bool finished;

    public void Add(BicamDepartmentPage page, string? nextCursor)
    {
        if (finished || page.Id != departmentId || page.Items.Offset != received || page.Items.Returned != page.Rows.Count ||
            page.Items.Total < 0 || (expectedTotal is not null && expectedTotal != page.Items.Total))
            throw new InvalidDataException($"Inconsistent pagination for department {departmentId}.");
        expectedTotal = page.Items.Total;
        if (page.Rows.Count == 0 && nextCursor is not null) throw new InvalidDataException("A nonterminal department page is empty.");
        foreach (var row in page.Rows)
        {
            if (row is null || string.IsNullOrWhiteSpace(row.Id) || row.Kind is not ("line" or "project") || !parents.TryAdd(row.Id, row.ParentId))
                throw new InvalidDataException($"Invalid or duplicate row in department {departmentId}.");
        }
        received += page.Rows.Count;
        if (received > expectedTotal) throw new InvalidDataException("Department pages exceed the declared total.");
        if (nextCursor is not null && !cursors.Add(nextCursor)) throw new InvalidDataException("BetterGov repeated a pagination cursor.");
        if (nextCursor is null)
        {
            if (received != expectedTotal) throw new InvalidDataException($"Incomplete department {departmentId}: received {received} of {expectedTotal} rows.");
            ValidateHierarchy();
            finished = true;
        }
    }

    private void ValidateHierarchy()
    {
        var complete = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in parents.Keys)
        {
            var path = new HashSet<string>(StringComparer.Ordinal);
            string? current = id;
            while (current is not null && parents.TryGetValue(current, out var parent) && !complete.Contains(current))
            {
                if (!path.Add(current)) throw new InvalidDataException($"Cyclic parent relationships in department {departmentId}.");
                current = parent;
            }
            complete.UnionWith(path);
        }
    }
}
