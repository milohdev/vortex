using Microsoft.EntityFrameworkCore;
using Npgsql;
using Vortex.Enums;
using Vortex.Models;

namespace Vortex.Data.Seed;

public class DataSeeder
{
    private readonly VortexDbContext       _centralDb;
    private readonly TenantDataSourceCache _dataSourceCache;
    private readonly IConfiguration        _configuration;
    private readonly ILogger<DataSeeder>   _logger;

    public DataSeeder(
        VortexDbContext        centralDb,
        TenantDataSourceCache  dataSourceCache,
        IConfiguration         configuration,
        ILogger<DataSeeder>    logger)
    {
        _centralDb        = centralDb;
        _dataSourceCache  = dataSourceCache;
        _configuration    = configuration;
        _logger           = logger;
    }

    
    
    public async Task SeedAsync()
    {
        
        // Platform admin seed runs independently of tenant seed
        if (!await _centralDb.PlatformAdmins.AnyAsync())
        {


            _centralDb.PlatformAdmins.Add(new PlatformAdmin
            {
                Id           = Guid.NewGuid(),
                Email        = "superadmin@vortex.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("SuperAdmin1234!"),
                FirstName    = "Super",
                LastName     = "Admin",
                IsActive     = true,
                CreatedAt    = DateTime.UtcNow
            });
            await _centralDb.SaveChangesAsync();
            _logger.LogInformation("Seed: platform admin created."); 
            
        }
      

        if (await _centralDb.Tenants.AnyAsync())
        {
            _logger.LogInformation("Seed: tenants already exist, skipping.");
            return;
        }

        var centralConnStr = _configuration.GetConnectionString("DefaultConnection")!;

        var alfaConnStr = BuildTenantConnectionString(centralConnStr, "bankos_tenant_cooperativa_alfa");
        var betaConnStr = BuildTenantConnectionString(centralConnStr, "bankos_tenant_fintech_beta");

        // ── Tenants in central DB ─────────────────────────────────────────────
        var alfa = new Tenant
        {
            Id                  = Guid.NewGuid(),
            Name                = "Cooperativa Alfa",
            Slug                = "cooperativa-alfa",
            MainCurrency        = Currency.COP,
            CommissionType      = CommissionType.Fixed,
            CommissionValue     = 2.50m,
            MaxTransactionLimit = 5_000_000m,
            ConnectionString    = alfaConnStr,
            ExchangeRates       =
            [
                new() { From = "USD", To = "COP", Rate = 4200m     },
                new() { From = "COP", To = "USD", Rate = 0.000238m },
                new() { From = "EUR", To = "COP", Rate = 4500m     },
                new() { From = "COP", To = "EUR", Rate = 0.000222m },
                new() { From = "USD", To = "EUR", Rate = 0.93m     },
                new() { From = "EUR", To = "USD", Rate = 1.08m     },
            ],
        };

        var beta = new Tenant
        {
            Id                  = Guid.NewGuid(),
            Name                = "FinTech Beta",
            Slug                = "fintech-beta",
            MainCurrency        = Currency.USD,
            CommissionType      = CommissionType.Percentage,
            CommissionValue     = 1.5m,
            MaxTransactionLimit = 10_000m,
            ConnectionString    = betaConnStr,
            ExchangeRates       =
            [
                new() { From = "USD", To = "COP", Rate = 4200m     },
                new() { From = "COP", To = "USD", Rate = 0.000238m },
                new() { From = "EUR", To = "COP", Rate = 4500m     },
                new() { From = "COP", To = "EUR", Rate = 0.000222m },
                new() { From = "USD", To = "EUR", Rate = 0.93m     },
                new() { From = "EUR", To = "USD", Rate = 1.08m     },
            ],
        };

        _centralDb.Tenants.AddRange(alfa, beta);
        await _centralDb.SaveChangesAsync();

        // ── Cooperativa Alfa tenant DB ────────────────────────────────────────
        await SeedTenantAsync(alfaConnStr,
        [
            new(
                Email:          "admin@cooperativa-alfa.com",
                Password:       "Admin1234!",
                FirstName:      "Admin",
                LastName:       "Alfa",
                Role:           UserRole.Administrador,
                DocumentNumber: "ADMIN001",
                Accounts:       []
            ),
            new(
                Email:          "cliente1@cooperativa-alfa.com",
                Password:       "Cliente1234!",
                FirstName:      "Cliente1",
                LastName:       "Alfa",
                Role:           UserRole.Cliente,
                DocumentNumber: "CLI001",
                Accounts:
                [
                    new("10001", Currency.COP, 1_000_000m),
                    new("10002", Currency.USD, 500m),
                ]
            ),
            new(
                Email:          "cliente2@cooperativa-alfa.com",
                Password:       "Cliente1234!",
                FirstName:      "Cliente2",
                LastName:       "Alfa",
                Role:           UserRole.Cliente,
                DocumentNumber: "CLI002",
                Accounts:
                [
                    new("10003", Currency.COP, 2_500_000m),
                ]
            ),
            new(
                Email:          "cajero@cooperativa-alfa.com",
                Password:       "Cajero1234!",
                FirstName:      "Cajero",
                LastName:       "Alfa",
                Role:           UserRole.Cajero,
                DocumentNumber: "CAJ001",
                Accounts:       []
            ),
        ]);

        // ── FinTech Beta tenant DB ────────────────────────────────────────────
        await SeedTenantAsync(betaConnStr,
        [
            new(
                Email:          "admin@fintech-beta.com",
                Password:       "Admin1234!",
                FirstName:      "Admin",
                LastName:       "Beta",
                Role:           UserRole.Administrador,
                DocumentNumber: "ADMIN002",
                Accounts:       []
            ),
            new(
                Email:          "cliente1@fintech-beta.com",
                Password:       "Cliente1234!",
                FirstName:      "Cliente1",
                LastName:       "Beta",
                Role:           UserRole.Cliente,
                DocumentNumber: "CLI003",
                Accounts:
                [
                    new("20001", Currency.USD, 1000m),
                    new("20002", Currency.COP, 4_200_000m),
                ]
            ),
            new(
                Email:          "cliente2@fintech-beta.com",
                Password:       "Cliente1234!",
                FirstName:      "Cliente2",
                LastName:       "Beta",
                Role:           UserRole.Cliente,
                DocumentNumber: "CLI004",
                Accounts:
                [
                    new("20003", Currency.USD, 250m),
                ]
            ),
            new(
                Email:          "cajero@fintech-beta.com",
                Password:       "Cajero1234!",
                FirstName:      "Cajero",
                LastName:       "Beta",
                Role:           UserRole.Cajero,
                DocumentNumber: "CAJ002",
                Accounts:       []
            ),
        ]);

        _logger.LogInformation("Seed: completed. Two tenants created with users and accounts.");
    } 
    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task SeedTenantAsync(string connectionString, SeedUser[] users)
    {
        var dataSource = _dataSourceCache.GetOrCreate(connectionString);
        var options    = new DbContextOptionsBuilder<TenantDbContext>()
                             .UseNpgsql(dataSource)
                             .Options;
        using var db   = new TenantDbContext(options);

        foreach (var seedUser in users)
        {
            var userId = Guid.NewGuid();

            var user = new User
            {
                Id             = userId,
                Email          = seedUser.Email,
                PasswordHash   = BCrypt.Net.BCrypt.HashPassword(seedUser.Password),
                FirstName      = seedUser.FirstName,
                LastName       = seedUser.LastName,
                Role           = seedUser.Role,
                DocumentNumber = seedUser.DocumentNumber,
            };

            db.Users.Add(user);

            foreach (var (number, currency, balance) in seedUser.Accounts)
            {
                db.Accounts.Add(new Account
                {
                    Id            = Guid.NewGuid(),
                    UserId        = userId,
                    AccountNumber = number,
                    Currency      = currency,
                    Balance       = balance,
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static string BuildTenantConnectionString(string baseConnStr, string databaseName)
    {
        var csb = new NpgsqlConnectionStringBuilder(baseConnStr) { Database = databaseName };
        return csb.ToString();
    }

    // ── Private seed data types ───────────────────────────────────────────────

    private sealed record SeedUser(
        string        Email,
        string        Password,
        string        FirstName,
        string        LastName,
        UserRole      Role,
        string        DocumentNumber,
        SeedAccount[] Accounts);

    private sealed record SeedAccount(
        string   Number,
        Currency Currency,
        decimal  Balance);
}