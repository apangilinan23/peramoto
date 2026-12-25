using peramoto.Server.BetterGov;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class BicamDepartmentPaginationTests
{
    [TestMethod]
    public void CompletePagesAllowParentOnLaterPage()
    {
        var validation = new BicamDepartmentPagination("health");
        validation.Add(Page(0, 2, Row("child", "parent")), "next");
        validation.Add(Page(1, 2, Row("parent")), null);
    }

    [TestMethod]
    public void RejectsRepeatedCursorAndDuplicateRows()
    {
        var cursor = new BicamDepartmentPagination("health");
        cursor.Add(Page(0, 3, Row("one")), "same");
        Assert.ThrowsExactly<InvalidDataException>(() => cursor.Add(Page(1, 3, Row("two")), "same"));

        var rows = new BicamDepartmentPagination("health");
        rows.Add(Page(0, 2, Row("one")), "next");
        Assert.ThrowsExactly<InvalidDataException>(() => rows.Add(Page(1, 2, Row("one")), null));
    }

    [TestMethod]
    public void RejectsIncompleteOrInconsistentPagination()
    {
        var incomplete = new BicamDepartmentPagination("health");
        Assert.ThrowsExactly<InvalidDataException>(() => incomplete.Add(Page(0, 2, Row("one")), null));
        var incorrectOffset = new BicamDepartmentPagination("health");
        Assert.ThrowsExactly<InvalidDataException>(() => incorrectOffset.Add(Page(1, 1, Row("one")), null));
        var empty = new BicamDepartmentPagination("health");
        Assert.ThrowsExactly<InvalidDataException>(() => empty.Add(Page(0, 1), "next"));
    }

    [TestMethod]
    public void RejectsCyclesButAllowsParentMissingFromSource()
    {
        var cyclic = new BicamDepartmentPagination("health");
        Assert.ThrowsExactly<InvalidDataException>(() => cyclic.Add(Page(0, 2, Row("one", "two"), Row("two", "one")), null));
        var missing = new BicamDepartmentPagination("health");
        missing.Add(Page(0, 1, Row("one", "not-published")), null);
    }

    private static BicamDepartmentPage Page(int offset, int total, params BicamRow[] rows) => new()
    {
        Id = "health",
        Name = "Health",
        Items = new BicamPageCounts { Offset = offset, Total = total, Returned = rows.Length },
        Rows = [.. rows]
    };

    private static BicamRow Row(string id, string? parentId = null) => new()
    {
        Id = id,
        Kind = "project",
        ParentId = parentId
    };
}
