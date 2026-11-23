using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Intercon.Infrastructure.Persistence;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<InterconDbContext>
{
    public InterconDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=commercial-review-dev;Username=commercial_review_dev";
        return new InterconDbContext(new DbContextOptionsBuilder<InterconDbContext>()
            .UseNpgsql(connection).Options);
    }
}
