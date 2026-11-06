using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UTech.Infrastructure.Persistence;

public sealed class UTechDbContextFactory : IDesignTimeDbContextFactory<UTechDbContext>
{
    public UTechDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<UTechDbContext>()
            .UseSqlite("Data Source=utech-design.db")
            .AddInterceptors(new SqliteConnectionInterceptor())
            .Options;

        return new UTechDbContext(options);
    }
}
