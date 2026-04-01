using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Zomato.Infrastructure.Persistence
{
    // Design-time factory so that `dotnet ef` can create the DbContext for migrations
    public class ZomatoDbContextFactory : IDesignTimeDbContextFactory<ZomatoDbContext>
    {
        public ZomatoDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<ZomatoDbContext>();

            // Fallback connection string for migrations/design-time.
            // Runtime connection comes from appsettings via AddInfrastructure.
            var connectionString = "Server=(localdb)\\MSSQLLocalDB;Database=ZomatoDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

            optionsBuilder.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ZomatoDbContext).Assembly.FullName);
            });

            return new ZomatoDbContext(optionsBuilder.Options);
        }
    }
}
