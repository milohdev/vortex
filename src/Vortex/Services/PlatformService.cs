using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Vortex.Data;
using Vortex.DTOs.Request.Platform;
using Vortex.DTOs.Response.Platform;
using Vortex.Enums;
using Vortex.Exceptions;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

public class PlatformService : IPlatformService
{
    private readonly VortexDbContext       _centralDb;
    private readonly IConfiguration        _config;
    private readonly TenantDataSourceCache _dataSourceCache;
    private readonly IEmailService         _emailService;
    private readonly IDiscordNotificationService _discord;

    public PlatformService(
        VortexDbContext       centralDb,
        IConfiguration        config,
        TenantDataSourceCache dataSourceCache,
        IEmailService         emailService,
        IDiscordNotificationService discord)
    {
        _centralDb       = centralDb;
        _config          = config;
        _dataSourceCache = dataSourceCache;
        _emailService    = emailService;
        _discord         = discord;
    }

    public async Task<PlatformLoginResponse> LoginAsync(PlatformLoginRequest request)
    {
        var admin = await _centralDb.PlatformAdmins
            .FirstOrDefaultAsync(a => a.Email.ToLower() == request.Email.ToLower() && a.IsActive);

        if (admin is null || !BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash))
            throw new DomainException("Invalid credentials.");

        var (token, expiresAt) = GenerateToken(admin);

        return new PlatformLoginResponse
        {
            Token     = token,
            ExpiresAt = expiresAt,
            Admin     = new PlatformAdminInfo
            {
                Id        = admin.Id,
                Email     = admin.Email,
                FirstName = admin.FirstName,
                LastName  = admin.LastName
            }
        };
    }

    public async Task<List<TenantListResponse>> GetTenantsAsync()
    {
        var tenants = await _centralDb.Tenants
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync();

        return tenants.Select(t => new TenantListResponse
        {
            Id           = t.Id,
            Name         = t.Name,
            Slug         = t.Slug,
            MainCurrency = t.MainCurrency.ToString(),
            IsActive     = t.IsActive,
            CreatedAt    = t.CreatedAt
        }).ToList();
    }

    public async Task<CreateTenantResponse> CreateTenantAsync(CreateTenantRequest request)
    {
        if (await _centralDb.Tenants.AnyAsync(t => t.Slug == request.Slug))
            throw new DomainException($"A tenant with slug '{request.Slug}' already exists.");

        var centralConnStr = _config.GetConnectionString("DefaultConnection")!;
        var dbName         = $"bankos_tenant_{request.Slug.Replace("-", "_")}";

        var dbBuilder     = new NpgsqlConnectionStringBuilder(centralConnStr) { Database = dbName };
        var tenantConnStr = dbBuilder.ConnectionString;

        // CREATE DATABASE cannot run inside a transaction
        var serverBuilder = new NpgsqlConnectionStringBuilder(centralConnStr) { Database = "postgres" };
        await using var serverConn   = new NpgsqlConnection(serverBuilder.ConnectionString);
        await serverConn.OpenAsync();
        await using var createDbCmd  = serverConn.CreateCommand();
        createDbCmd.CommandText      = $"CREATE DATABASE \"{dbName}\"";
        await createDbCmd.ExecuteNonQueryAsync();

        // Create tables in the new tenant DB
        await using var tenantConn         = new NpgsqlConnection(tenantConnStr);
        await tenantConn.OpenAsync();
        await using var createTablesCmd    = tenantConn.CreateCommand();
        createTablesCmd.CommandText        = TenantDdl;
        await createTablesCmd.ExecuteNonQueryAsync();

        // Register tenant in central DB
        var tenant = new Tenant
        {
            Id                  = Guid.NewGuid(),
            Name                = request.Name,
            Slug                = request.Slug,
            MainCurrency        = Enum.Parse<Currency>(request.MainCurrency, ignoreCase: true),
            MaxTransactionLimit = request.MaxTransactionLimit,
            CommissionType      = Enum.Parse<CommissionType>(request.CommissionType, ignoreCase: true),
            CommissionValue     = request.CommissionValue,
            ExchangeRates       = request.ExchangeRates?.Select(r => new ExchangeRate
            {
                From = r.From,
                To   = r.To,
                Rate = r.Rate
            }).ToList() ?? new(),
            ConnectionString    = tenantConnStr,
            IsActive            = true,
            CreatedAt           = DateTime.UtcNow
        };
        _centralDb.Tenants.Add(tenant);
        await _centralDb.SaveChangesAsync();

        // Create admin user in the new tenant DB via TenantDbContext
        var dataSource = _dataSourceCache.GetOrCreate(tenantConnStr);
        var opts       = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(dataSource).Options;
        await using var tenantDb = new TenantDbContext(opts);

        var adminUser = new User
        {
            Id             = Guid.NewGuid(),
            Email          = request.AdminEmail,
            PasswordHash   = BCrypt.Net.BCrypt.HashPassword(request.AdminPassword),
            FirstName      = request.AdminFirstName,
            LastName       = request.AdminLastName,
            DocumentNumber = request.AdminDocumentNumber,
            Role           = UserRole.Administrador,
            IsActive       = true,
            CreatedAt      = DateTime.UtcNow
        };
        tenantDb.Users.Add(adminUser);
        await tenantDb.SaveChangesAsync();

        _ = _emailService.SendAsync(
            request.AdminEmail,
            $"¡Bienvenido a {request.Name}!",
            EmailTemplates.Welcome(
                request.AdminFirstName,
                request.Name,
                request.AdminEmail,
                request.AdminPassword,
                "Administrador"));

        // Cajero por defecto del tenant
        var cajero = new User
        {
            Id             = Guid.NewGuid(),
            Email          = $"cajero@{request.Slug}.com",
            PasswordHash   = BCrypt.Net.BCrypt.HashPassword("Cajero1234!"),
            FirstName      = "Cajero",
            LastName       = request.Name,
            Role           = UserRole.Cajero,
            DocumentNumber = "CAJ001",
            IsActive       = true,
            CreatedAt      = DateTime.UtcNow
        };
        tenantDb.Users.Add(cajero);
        await tenantDb.SaveChangesAsync();

        _ = _emailService.SendAsync(
            cajero.Email,
            $"Bienvenido a {request.Name}",
            EmailTemplates.Welcome(
                cajero.FirstName,
                request.Name,
                cajero.Email,
                "Cajero1234!",
                "Cajero"));

        _ = _discord.SendAsync(
            "🏦 Nuevo Tenant Creado",
            $"Se creó el tenant '{request.Name}' con su base de datos dedicada.",
            0xF59E0B, // amarillo
            new Dictionary<string, string>
            {
                { "Nombre", request.Name },
                { "Slug",   request.Slug },
                { "Moneda", request.MainCurrency },
                { "Admin",  request.AdminEmail }
            });

        return new CreateTenantResponse
        {
            Tenant = new TenantInfo
            {
                Id           = tenant.Id,
                Name         = tenant.Name,
                Slug         = tenant.Slug,
                MainCurrency = tenant.MainCurrency.ToString(),
                IsActive     = tenant.IsActive
            },
            Admin = new AdminInfo
            {
                Id             = adminUser.Id,
                Email          = adminUser.Email,
                FirstName      = adminUser.FirstName,
                LastName       = adminUser.LastName,
                DocumentNumber = adminUser.DocumentNumber
            },
            Message = "Tenant created successfully with dedicated database."
        };
    }

    public async Task<TenantListResponse> ToggleTenantAsync(Guid tenantId, bool isActive)
    {
        var tenant = await _centralDb.Tenants.FindAsync(tenantId)
            ?? throw new NotFoundException("Tenant", tenantId);

        tenant.IsActive  = isActive;
        tenant.UpdatedAt = DateTime.UtcNow;
        await _centralDb.SaveChangesAsync();

        return new TenantListResponse
        {
            Id           = tenant.Id,
            Name         = tenant.Name,
            Slug         = tenant.Slug,
            MainCurrency = tenant.MainCurrency.ToString(),
            IsActive     = tenant.IsActive,
            CreatedAt    = tenant.CreatedAt
        };
    }

    private (string token, DateTime expiresAt) GenerateToken(PlatformAdmin admin)
    {
        var secret    = _config["Jwt:Secret"]!;
        var key       = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds     = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddHours(24);

        var claims = new[]
        {
            new Claim("user_id", admin.Id.ToString()),
            new Claim("email",   admin.Email),
            new Claim("role",    "SuperAdmin")
        };

        var token = new JwtSecurityToken(
            claims:             claims,
            expires:            expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    private const string TenantDdl = @"
        CREATE TABLE users (
            id              UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
            email           VARCHAR(150) NOT NULL,
            password_hash   VARCHAR(255) NOT NULL,
            first_name      VARCHAR(100) NOT NULL,
            last_name       VARCHAR(100) NOT NULL,
            document_number VARCHAR(50)  NOT NULL DEFAULT '',
            role            VARCHAR(50)  NOT NULL DEFAULT 'client',
            is_active       BOOLEAN      NOT NULL DEFAULT true,
            created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
            updated_at      TIMESTAMPTZ  NULL,
            CONSTRAINT uq_users_email UNIQUE (email)
        );

        CREATE TABLE accounts (
            id              UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
            user_id         UUID          NOT NULL,
            account_number  VARCHAR(20)   NOT NULL,
            currency        VARCHAR(50)   NOT NULL DEFAULT 'COP',
            balance         DECIMAL(18,2) NOT NULL DEFAULT 0,
            status          VARCHAR(50)   NOT NULL DEFAULT 'active',
            created_at      TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
            updated_at      TIMESTAMPTZ   NULL,
            CONSTRAINT fk_accounts_user   FOREIGN KEY (user_id) REFERENCES users (id),
            CONSTRAINT uq_accounts_number UNIQUE (account_number),
            CONSTRAINT chk_accounts_balance CHECK (balance >= 0)
        );

        CREATE TABLE transactions (
            id                UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
            type              VARCHAR(50)   NOT NULL,
            source_account_id UUID          NULL,
            dest_account_id   UUID          NULL,
            original_amount   DECIMAL(18,2) NOT NULL,
            original_currency VARCHAR(50)   NOT NULL,
            exchange_rate     DECIMAL(18,6) NULL,
            converted_amount  DECIMAL(18,2) NULL,
            dest_currency     VARCHAR(50)   NULL,
            commission        DECIMAL(18,2) NOT NULL DEFAULT 0,
            status            VARCHAR(50)   NOT NULL DEFAULT 'success',
            idempotency_key   VARCHAR(256)  NOT NULL,
            correlation_id    VARCHAR(256)  NOT NULL,
            description       VARCHAR(255)  NULL,
            created_at        TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
            CONSTRAINT fk_transactions_source     FOREIGN KEY (source_account_id) REFERENCES accounts (id),
            CONSTRAINT fk_transactions_dest       FOREIGN KEY (dest_account_id)   REFERENCES accounts (id),
            CONSTRAINT uq_transactions_idempotency UNIQUE (idempotency_key),
            CONSTRAINT chk_transactions_amount    CHECK (original_amount > 0)
        );

        CREATE INDEX ix_accounts_user_id     ON accounts     (user_id);
        CREATE INDEX ix_accounts_status      ON accounts     (status);
        CREATE INDEX ix_transactions_source  ON transactions (source_account_id);
        CREATE INDEX ix_transactions_dest    ON transactions (dest_account_id);
        CREATE INDEX ix_transactions_created ON transactions (created_at DESC);
        CREATE INDEX ix_transactions_type    ON transactions (type);
    ";
}
