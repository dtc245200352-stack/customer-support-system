using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Support.Infrastructure;

namespace Support.Api.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SupportDbContext>
{
    public SupportDbContext CreateDbContext(string[] args)
    {
        // Scaffolding migrations does not open a connection. Applying them requires the environment variable.
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Support")
            ?? "Host=localhost;Database=support_design_only;Username=design_only";
        return new(new DbContextOptionsBuilder<SupportDbContext>()
            .UseNpgsql(connection).Options);
    }
}
