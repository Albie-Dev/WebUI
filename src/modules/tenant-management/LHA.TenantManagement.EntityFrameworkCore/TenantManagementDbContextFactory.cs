using LHA.EntityFrameworkCore.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LHA.TenantManagement.EntityFrameworkCore;

/// <summary>
/// Design-time factory used by <c>dotnet ef migrations</c>.
/// Loads the connection string from the Tenant Management migrator configuration.
/// </summary>
public sealed class TenantManagementDbContextFactory
    : IDesignTimeDbContextFactory<TenantManagementDbContext>
{
    public TenantManagementDbContext CreateDbContext(string[] args)
    {
        var configuration = MigratorConfiguration.Load("src/modules/tenant-management/LHA.TenantManagement.Migrator");
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Missing 'Default' connection string in the Tenant Management migrator configuration.");
        var optionsBuilder = new DbContextOptionsBuilder<TenantManagementDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new TenantManagementDbContext(optionsBuilder.Options);
    }
}
