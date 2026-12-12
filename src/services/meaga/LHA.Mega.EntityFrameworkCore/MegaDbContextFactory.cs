using LHA.EntityFrameworkCore.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LHA.Mega.EntityFrameworkCore;

/// <summary>
/// Design-time factory used by <c>dotnet ef migrations</c>.
/// Loads the connection string from the Mega migrator configuration.
/// </summary>
public sealed class MegaDbContextFactory
    : IDesignTimeDbContextFactory<MegaDbContext>
{
    public MegaDbContext CreateDbContext(string[] args)
    {
        var configuration = MigratorConfiguration.Load("src/services/meaga/LHA.Mega.Migrator");
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Missing 'Default' connection string in the Mega migrator configuration.");
        var optionsBuilder = new DbContextOptionsBuilder<MegaDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new MegaDbContext(optionsBuilder.Options);
    }
}
