using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FinancialChatRoom.Infrastructure.Persistence;

/// <summary>
/// Used by EF Core tooling (dotnet ef migrations) to create the DbContext at design time.
/// Always targets PostgreSQL so migrations reflect the production schema.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=financialchatroom;Username=postgres;Password=postgres")
            .Options;

        return new ApplicationDbContext(options);
    }
}
