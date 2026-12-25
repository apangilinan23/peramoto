using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace peramoto.Server.Data;

public sealed class PeramotoDbContextFactory : IDesignTimeDbContextFactory<PeramotoDbContext>
{
    public PeramotoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Peramoto");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Set the ConnectionStrings__Peramoto environment variable for EF Core tooling.");
        }

        var options = new DbContextOptionsBuilder<PeramotoDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new PeramotoDbContext(options);
    }
}
