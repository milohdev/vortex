using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Npgsql;
using StackExchange.Redis;
using System.Text;
using Vortex.Data;
using Vortex.Enums;
using Vortex.Interfaces;
using Vortex.Mappings;
using Vortex.Middlewares;
using Vortex.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://+:8080");

var centralConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var redisConnection          = builder.Configuration.GetConnectionString("Redis")!;
var jwtSecret                = builder.Configuration["Jwt:Secret"]!;

builder.Services.AddControllers();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Vortex API", Version = "v1" });

    var scheme = new OpenApiSecurityScheme
    {
        Name         = "Authorization de JWT",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Paste your JWT token here (without the 'Bearer ' prefix)."
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", null), new List<string>() }
    });
});

// ── Central DB (bankos_central) — fixed connection string ────────────────────
var centralDataSource = new NpgsqlDataSourceBuilder(centralConnectionString)
    .MapEnum<Currency>("currency_type")
    .MapEnum<CommissionType>("commission_type")
    .Build();

builder.Services.AddDbContext<VortexDbContext>(o => o.UseNpgsql(centralDataSource));

// ── Per-tenant DB — dynamic per request, resolved from ITenantContext ────────
builder.Services.AddSingleton<TenantDataSourceCache>();
builder.Services.AddScoped<TenantDbContext>(sp =>
{
    var tenantCtx = sp.GetRequiredService<ITenantContext>();
    var cache     = sp.GetRequiredService<TenantDataSourceCache>();
    return new TenantDbContext(cache.GetOrCreate(tenantCtx.ConnectionString));
});

// ── Redis ────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnection));

// ── JWT Authentication ────────────────────────────────────────────────────────
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer           = false,
            ValidateAudience         = false,
        };
    });

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddScoped<ITenantContext,     TenantContext>();
builder.Services.AddScoped<IAuthService,       AuthService>();
builder.Services.AddScoped<IAccountService,    AccountService>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<ITenantService,     TenantService>();
builder.Services.AddScoped<IAuditService,      AuditService>();
builder.Services.AddScoped<RedisIdempotencyService>();
builder.Services.AddHttpClient<WebhookService>();

// ── Validators & AutoMapper ───────────────────────────────────────────────────
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<AutoMapperProfile>());

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vortex API v1"));

// ── Middleware pipeline (order matters) ───────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>();

app.MapControllers();

app.Run();
