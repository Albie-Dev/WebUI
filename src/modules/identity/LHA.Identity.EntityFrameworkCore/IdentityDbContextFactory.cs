using LHA.EntityFrameworkCore.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LHA.Identity.EntityFrameworkCore;

/// <summary>
/// Design-time factory used by <c>dotnet ef migrations</c>.
/// Loads the connection string from the Identity migrator configuration.
/// </summary>
public sealed class IdentityDbContextFactory
    : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var configuration = MigratorConfiguration.Load("src/modules/identity/LHA.Identity.Migrator");
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Missing 'Default' connection string in the Identity migrator configuration.");
        var optionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new IdentityDbContext(optionsBuilder.Options);
    }
}
