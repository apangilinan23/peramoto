using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using peramoto.Server.BetterGov;
using peramoto.Server.Controllers;
using peramoto.Server.Data;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class LocalGazetteerTests
{
    private static readonly LocalGazetteer Gazetteer = new(new[]
    {
        new GazetteerPlace("1", "City of Baguio", "city", null, "CAR", 16.4m, 120.6m),
        new GazetteerPlace("2", "Benguet", "province", null, "CAR", null, null),
        new GazetteerPlace("3", "San Jose", "municipality", "Province A", "Region A", 1, 2),
        new GazetteerPlace("4", "San Jose", "municipality", "Province B", "Region B", 3, 4),
        new GazetteerPlace("5", "City of Parañaque", "city", null, "NCR", 5, 6)
    });

    [TestMethod]
    public void FindsCityAliasesAndProvinceWithoutInventingProvinceCoordinates()
    {
        var matches = Gazetteer.Find("Road in Baguio City, Benguet");
        CollectionAssert.AreEquivalent(new[] { "1", "2" }, matches.Select(x => x.Code).ToArray());
        var province = matches.Single(x => x.Code == "2");
        Assert.IsNull(province.Latitude);
        Assert.IsNull(province.Longitude);
    }

    [TestMethod]
    public void KeepsAmbiguousNamesAndRequiresWholeTokens()
    {
        var matches = Gazetteer.Find("San Jose bridge; not Baguioan");
        CollectionAssert.AreEquivalent(new[] { "3", "4" }, matches.Select(x => x.Code).ToArray());
    }

    [TestMethod]
    public void MatchesNamesWithoutDiacriticsAndDoesNotDuplicateAliases()
    {
        var matches = Gazetteer.Find("City of Paranaque, Paranaque City");
        Assert.AreEqual(1, matches.Count);
        Assert.AreEqual("5", matches[0].Code);
    }

    [TestMethod]
    public void SuggestsDistinctPlaceNamesForPrefixesAndCityAliases()
    {
        CollectionAssert.AreEqual(new[] { "Baguio" }, Gazetteer.SuggestNames("ba", 10).ToArray());
        CollectionAssert.AreEqual(new[] { "Baguio" }, Gazetteer.SuggestNames("city of ba", 10).ToArray());
        CollectionAssert.AreEqual(new[] { "Parañaque" }, Gazetteer.SuggestNames("paran", 10).ToArray());
        CollectionAssert.AreEqual(new[] { "San Jose" }, Gazetteer.SuggestNames("san", 10).ToArray());
        Assert.AreEqual(0, Gazetteer.SuggestNames("---", 10).Count);
        Assert.AreEqual(1, Gazetteer.SuggestNames("b", 1).Count);
    }

    [TestMethod]
    public void PlaceNamesEndpointValidatesParametersWithoutRequiringASnapshot()
    {
        using var db = new PeramotoDbContext(new DbContextOptionsBuilder<PeramotoDbContext>().Options);
        var controller = new BicamController(db, new BicamSyncQueue());
        var result = (OkObjectResult)controller.GetPlaceNames(Gazetteer, " ba ", 10);
        var response = (BicamPlaceNamesDto)result.Value!;
        CollectionAssert.AreEqual(new[] { "Baguio" }, response.Items.ToArray());
        Assert.IsInstanceOfType<BadRequestObjectResult>(controller.GetPlaceNames(Gazetteer, null));
        Assert.IsInstanceOfType<BadRequestObjectResult>(controller.GetPlaceNames(Gazetteer, "a"));
        Assert.IsInstanceOfType<BadRequestObjectResult>(controller.GetPlaceNames(Gazetteer, new string('a', 101)));
        Assert.IsInstanceOfType<BadRequestObjectResult>(controller.GetPlaceNames(Gazetteer, "ba", 0));
        Assert.IsInstanceOfType<BadRequestObjectResult>(controller.GetPlaceNames(Gazetteer, "ba", 21));
    }

    [TestMethod]
    public void BundledDatasetIncludesBaguioAndAReferencePoint()
    {
        var gazetteer = new LocalGazetteer(new TestEnvironment());
        var city = gazetteer.Find("Road in Baguio City").Single(x => x.Code == "1430300000");
        Assert.AreEqual("City of Baguio", city.Name);
        Assert.IsNotNull(city.Latitude);
        Assert.IsNotNull(city.Longitude);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "peramoto.Server.Tests";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
