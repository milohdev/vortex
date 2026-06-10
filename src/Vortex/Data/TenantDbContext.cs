using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vortex.Data.Configurations;
using Vortex.Models;

namespace Vortex.Data;

// Per-tenant database — one instance per request, connection string resolved from ITenantContext.
public class TenantDbContext : DbContext
{
    public TenantDbContext(NpgsqlDataSource dataSource)
        : base(new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(dataSource)
            .Options) { }

    public DbSet<User>        Users        => Set<User>();
    public DbSet<Account>     Accounts     => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());
        DbNamingConvention.Apply(modelBuilder);
    }
}
