using LHA.EntityFrameworkCore.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LHA.PermissionManagement.EntityFrameworkCore;

public sealed class PermissionManagementDbContextFactory
    : IDesignTimeDbContextFactory<PermissionManagementDbContext>
{
    public PermissionManagementDbContext CreateDbContext(string[] args)
    {
        var configuration = MigratorConfiguration.Load("src/modules/permission-management/LHA.PermissionManagement.Migrator");
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Missing 'Default' connection string in the Permission Management migrator configuration.");
        var optionsBuilder = new DbContextOptionsBuilder<PermissionManagementDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new PermissionManagementDbContext(optionsBuilder.Options);
    }
}
