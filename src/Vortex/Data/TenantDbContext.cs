using Microsoft.EntityFrameworkCore;
using Vortex.Data.Configurations;
using Vortex.Models;

namespace Vortex.Data;

public class TenantDbContext : DbContext
{
    public TenantDbContext(DbContextOptions<TenantDbContext> options) : base(options) { }

    public DbSet<User>              Users             => Set<User>();
    public DbSet<Account>           Accounts          => Set<Account>();
    public DbSet<Transaction>       Transactions      => Set<Transaction>();
    public DbSet<CorrespondentCode> CorrespondentCodes => Set<CorrespondentCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());
        modelBuilder.ApplyConfiguration(new CorrespondentCodeConfiguration());
    }
}
