using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using peramoto.Server.BetterGov;
using peramoto.Server.Controllers;
using peramoto.Server.Data;
using peramoto.Server.Data.Repositories;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class BicamControllerTests
{
    [TestMethod]
    public void ControllerDependsOnDomainInterfacesNotPersistenceOrConcreteServices()
    {
        var dependencies = typeof(BicamController).GetConstructors().Single().GetParameters();
        Assert.IsTrue(dependencies.Length > 0);
        Assert.IsTrue(dependencies.All(p => p.ParameterType.IsInterface),
            "HTTP controllers must depend on domain service interfaces, not EF or concrete infrastructure.");
    }

    [TestMethod]
    public async Task RejectsInvalidRequestsBeforeAccessingPersistence()
    {
        using var db = new PeramotoDbContext(new DbContextOptionsBuilder<PeramotoDbContext>().Options);
        var controller = CreateController(db);
        Assert.IsInstanceOfType<BadRequestObjectResult>(await controller.GetProjects(1, null));
        Assert.IsInstanceOfType<BadRequestObjectResult>(await controller.GetProjects(null, null, 101));
        Assert.IsInstanceOfType<BadRequestObjectResult>(await controller.GetProjects(null, null, 25, new string('x', 201)));
        Assert.IsInstanceOfType<BadRequestResult>(await controller.GetProject(0, CancellationToken.None));
        Assert.IsInstanceOfType<BadRequestObjectResult>(await controller.GetMapProjects(new BicamMapQuery(), CancellationToken.None));
        Assert.IsInstanceOfType<BadRequestObjectResult>(await controller.GetMapCandidates(new BicamMapCandidateQuery(), CancellationToken.None));
    }

    internal static BicamController CreateController(PeramotoDbContext db, ILocalGazetteer? gazetteer = null)
    {
        var unitOfWork = new BicamUnitOfWork(db);
        var snapshots = new BicamSnapshotService(unitOfWork, new BicamSyncQueue());
        return new(snapshots, new BicamProjectService(unitOfWork, snapshots), new BicamMapService(unitOfWork, snapshots),
            new BicamGazetteerService(unitOfWork, snapshots, gazetteer ?? new LocalGazetteer(Array.Empty<GazetteerPlace>())));
    }
}
