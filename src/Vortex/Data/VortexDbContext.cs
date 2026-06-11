using Microsoft.EntityFrameworkCore;
using Vortex.Data.Configurations;
using Vortex.Models;

namespace Vortex.Data;

// Central database (bankos_central) — only stores the Tenant registry.
public class VortexDbContext : DbContext
{
    public VortexDbContext(DbContextOptions<VortexDbContext> options) : base(options) { }

    public DbSet<Tenant>        Tenants        => Set<Tenant>();
    public DbSet<PlatformAdmin> PlatformAdmins => Set<PlatformAdmin>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformAdminConfiguration());
    }
}
