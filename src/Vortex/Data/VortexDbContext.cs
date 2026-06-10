using Microsoft.EntityFrameworkCore;
using Vortex.Data.Configurations;
using Vortex.Models;

namespace Vortex.Data;

// Central database (bankos_central) — only stores the Tenant registry.
public class VortexDbContext : DbContext
{
    public VortexDbContext(DbContextOptions<VortexDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        DbNamingConvention.Apply(modelBuilder);
    }
}
