using Microsoft.EntityFrameworkCore;
using Vortex.Data.Configurations;
using Vortex.Enums;
using Vortex.Models;

namespace Vortex.Data;

// Central database (bankos_central) — only stores the Tenant registry.
public class VortexDbContext : DbContext
{
    public VortexDbContext(DbContextOptions<VortexDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresEnum<Currency>("currency_type");
        modelBuilder.HasPostgresEnum<CommissionType>("commission_type");

        modelBuilder.ApplyConfiguration(new TenantConfiguration());
    }
}
