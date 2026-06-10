using Microsoft.EntityFrameworkCore;
using Vortex.Enums;
using Vortex.Models;

namespace Vortex.Data.Seed;

public class DataSeeder
{
    private readonly VortexDbContext _centralDb;
    private readonly TenantDataSourceCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<DataSeeder> _logger;

    public DataSeeder(
        VortexDbContext centralDb,
        TenantDataSourceCache cache,
        IConfiguration config,
        ILogger<DataSeeder> logger)
    {
        _centralDb = centralDb;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        await _centralDb.Database.MigrateAsync();

        if (await _centralDb.Tenants.AnyAsync())
        {
            _logger.LogInformation("Seed: tenants already exist, skipping.");
            return;
        }

        var tenantConnStr = _config.GetConnectionString("TenantAlfaConnection")
            ?? _config.GetConnectionString("DefaultConnection")!;

        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = "Cooperativa Alfa",
            Slug = "alfa",
            ConnectionString = tenantConnStr,
            MainCurrency = CurrencyType.COP,
            MaxTransactionLimit = 10_000_000,
            CommissionType = CommissionType.Percentage,
            CommissionValue = 1.5m,
            ExchangeRates = new List<ExchangeRate>
            {
                new() { From = "USD", To = "COP", Rate = 4200m },
                new() { From = "EUR", To = "COP", Rate = 4600m },
                new() { From = "COP", To = "USD", Rate = 0.000238m },
            },
            WebhookUrl = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _centralDb.Tenants.Add(tenant);
        await _centralDb.SaveChangesAsync();
        _logger.LogInformation("Seed: tenant '{Slug}' created.", tenant.Slug);

        var ds = _cache.GetOrCreate(tenantConnStr);
        var opts = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(ds).Options;
        await using var tenantDb = new TenantDbContext(opts);
        await tenantDb.Database.MigrateAsync();

        var admin = new User
        {
            Id = Guid.NewGuid(),
            Email = "admin@alfa.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            FirstName = "Admin",
            LastName = "Alfa",
            Role = UserRole.Administrador,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        tenantDb.Users.Add(admin);
        await tenantDb.SaveChangesAsync();
        _logger.LogInformation("Seed: admin user '{Email}' created.", admin.Email);
    }
}
