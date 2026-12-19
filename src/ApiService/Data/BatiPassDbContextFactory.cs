using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BatiPass.ApiService.Data;

public sealed class BatiPassDbContextFactory : IDesignTimeDbContextFactory<BatiPassDbContext>
{
    public BatiPassDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__batipass")
            ?? "Host=localhost;Database=batipass";
        var options = new DbContextOptionsBuilder<BatiPassDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new BatiPassDbContext(options);
    }
}
