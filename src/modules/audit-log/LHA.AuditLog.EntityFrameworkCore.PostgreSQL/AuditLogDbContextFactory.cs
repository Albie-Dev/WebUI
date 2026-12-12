using LHA.EntityFrameworkCore.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LHA.AuditLog.EntityFrameworkCore.PostgreSQL;

/// <summary>
/// Design-time factory used by <c>dotnet ef migrations</c>.
/// Loads the connection string from the Audit Log migrator configuration.
/// </summary>
public sealed class AuditLogDbContextFactory
    : IDesignTimeDbContextFactory<AuditLogDbContext>
{
    public AuditLogDbContext CreateDbContext(string[] args)
    {
        AuditLogDbContext.DesignTimeModelConfigurator = mb => mb.ConfigureAuditLogPostgreSql();

        var configuration = MigratorConfiguration.Load("src/modules/audit-log/LHA.AuditLog.Migrator");
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Missing 'Default' connection string in the Audit Log migrator configuration.");
        var optionsBuilder = new DbContextOptionsBuilder<AuditLogDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AuditLogDbContext(optionsBuilder.Options);
    }
}
