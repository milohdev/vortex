using Microsoft.EntityFrameworkCore;
using Vortex.Data.Configurations;
using Vortex.Models;

namespace Vortex.Data;

// Central database (bankos_central) — stores the Tenant registry and cross-tenant records.
public class VortexDbContext : DbContext
{
    public VortexDbContext(DbContextOptions<VortexDbContext> options) : base(options) { }

    public DbSet<Tenant>              Tenants              => Set<Tenant>();
    public DbSet<PlatformAdmin>       PlatformAdmins       => Set<PlatformAdmin>();
    public DbSet<CrossTenantTransfer> CrossTenantTransfers => Set<CrossTenantTransfer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformAdminConfiguration());
        modelBuilder.ApplyConfiguration(new CrossTenantTransferConfiguration());
    }
}
