using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Vortex.Data;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Exceptions;
using Vortex.Interfaces;
using Vortex.Models;

namespace Vortex.Services;

// Auth requires both DBs: central to look up the tenant, then tenant DB to verify credentials.
public class AuthService : IAuthService
{
    private readonly VortexDbContext       _centralDb;
    private readonly TenantDataSourceCache _dataSourceCache;
    private readonly ITenantContext        _tenantContext;
    private readonly IConfiguration        _config;
    private readonly IEmailService         _email;
    private readonly IDiscordNotificationService _discord;

    public AuthService(
        VortexDbContext centralDb,
        TenantDataSourceCache dataSourceCache,
        ITenantContext tenantContext,
        IConfiguration config,
        IEmailService email,
        IDiscordNotificationService discord)
    {
        _centralDb       = centralDb;
        _dataSourceCache = dataSourceCache;
        _tenantContext   = tenantContext;
        _config          = config;
        _email           = email;
        _discord         = discord;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var tenant = await _centralDb.Tenants
            .FirstOrDefaultAsync(t => t.Slug.ToLower() == request.Slug.ToLower() && t.IsActive);

        if (tenant is null)
            throw new DomainException("Tenant not found or inactive.");

        var dataSource = _dataSourceCache.GetOrCreate(tenant.ConnectionString);
        var opts = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(dataSource).Options;
        await using var tenantDb = new TenantDbContext(opts);

        var user = await tenantDb.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower() && u.IsActive);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new DomainException("Invalid credentials.");

        var (token, expiresAt) = GenerateToken(tenant.Id, tenant.Slug, user);

        return new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = new LoginUserInfo
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role.ToString()
            },
            Tenant = new LoginTenantInfo
            {
                Name = tenant.Name,
                Slug = tenant.Slug
            }
        };
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request)
    {
        string connectionString;
        string tenantName;

        if (!string.IsNullOrWhiteSpace(request.Slug))
        {
            // Registro público: buscar tenant por slug en la base central
            var tenant = await _centralDb.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Slug.ToLower() == request.Slug.ToLower() && t.IsActive)
                ?? throw new DomainException("Banco no encontrado o inactivo.");

            connectionString = tenant.ConnectionString;
            tenantName       = tenant.Name;
        }
        else
        {
            // Registro admin: tenant resuelto desde el JWT via TenantContext
            var tenant = await _centralDb.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId);

            connectionString = _tenantContext.ConnectionString;
            tenantName       = tenant?.Name ?? _tenantContext.TenantSlug;
        }

        var dataSource = _dataSourceCache.GetOrCreate(connectionString);
        var opts = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(dataSource).Options;
        await using var tenantDb = new TenantDbContext(opts);

        var exists = await tenantDb.Users
            .AnyAsync(u => u.Email.ToLower() == request.Email.ToLower());

        if (exists)
            throw new DomainException("Ya existe un usuario con este correo en este banco.");

        var user = new User
        {
            Id             = Guid.NewGuid(),
            Email          = request.Email,
            PasswordHash   = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName      = request.FirstName,
            LastName       = request.LastName,
            Role           = request.Role,
            DocumentNumber = request.DocumentNumber,
            IsActive       = true,
            CreatedAt      = DateTime.UtcNow
        };

        tenantDb.Users.Add(user);
        await tenantDb.SaveChangesAsync();

        _ = _email.SendAsync(
            user.Email,
            $"¡Bienvenido a {tenantName}!",
            EmailTemplates.Welcome(user.FirstName, tenantName, user.Email, request.Password, user.Role.ToString()));

        _ = _discord.SendAsync(
            "👤 Nuevo Usuario Registrado",
            $"{user.FirstName} {user.LastName} se registró.",
            0x8B5CF6,
            new Dictionary<string, string>
            {
                { "Email",  user.Email },
                { "Rol",    user.Role.ToString() },
                { "Tenant", tenantName }
            });

        return new RegisterResponse
        {
            Id             = user.Id,
            Email          = user.Email,
            FirstName      = user.FirstName,
            LastName       = user.LastName,
            Role           = user.Role.ToString(),
            DocumentNumber = user.DocumentNumber,
            IsActive       = user.IsActive,
            CreatedAt      = user.CreatedAt
        };
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var dataSource = _dataSourceCache.GetOrCreate(_tenantContext.ConnectionString);
        var opts = new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(dataSource).Options;
        await using var tenantDb = new TenantDbContext(opts);

        var user = await tenantDb.Users.FindAsync(userId)
            ?? throw new DomainException("Usuario no encontrado.");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new DomainException("La contraseña actual es incorrecta.");

        if (request.NewPassword.Length < 6)
            throw new DomainException("La nueva contraseña debe tener al menos 6 caracteres.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt    = DateTime.UtcNow;
        await tenantDb.SaveChangesAsync();
    }

    private (string token, DateTime expiresAt) GenerateToken(Guid tenantId, string tenantSlug, User user)
    {
        var secret = _config["Jwt:Secret"]!;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddHours(24);

        var claims = new[]
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("user_id", user.Id.ToString()),
            new Claim("email", user.Email),
            new Claim("tenant_slug", tenantSlug),
            new Claim("role", user.Role.ToString())
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
