using LHA.EntityFrameworkCore.DesignTime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LHA.Account.EntityFrameworkCore;

/// <summary>
/// Design-time factory used by <c>dotnet ef migrations</c>.
/// Loads the connection string from the Account migrator configuration.
/// </summary>
public sealed class AccountDbContextFactory
    : IDesignTimeDbContextFactory<AccountDbContext>
{
    public AccountDbContext CreateDbContext(string[] args)
    {
        var configuration = MigratorConfiguration.Load("src/services/account/LHA.Account.Migrator");
        var connectionString = configuration["ConnectionStrings:Default"]
            ?? throw new InvalidOperationException("Missing 'Default' connection string in the Account migrator configuration.");
        var optionsBuilder = new DbContextOptionsBuilder<AccountDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AccountDbContext(optionsBuilder.Options);
    }
}
