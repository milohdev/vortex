using System.Text;
using System.Text.Json.Serialization;
using FluentValidation;
using Vortex.DTOs.Response;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using Npgsql;
using StackExchange.Redis;
using Scalar.AspNetCore;
using Vortex.Data;
using Vortex.Data.Seed;
using Vortex.Interfaces;
using Vortex.Mappings;
using Microsoft.OpenApi;
using Vortex.Filters;
using Vortex.Middlewares;
using Vortex.Analytics;
using Vortex.Services;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://+:8080");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var redisConnection  = builder.Configuration.GetConnectionString("Redis")!;
var jwtSecret        = builder.Configuration["Jwt:Secret"]!;

builder.Services.AddControllers()
    .AddJsonOptions(opts => opts.JsonSerializerOptions.Converters
        .Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Name         = "Authorization",
            Type         = SecuritySchemeType.Http,
            Scheme       = "bearer",
            BearerFormat = "JWT",
            In           = ParameterLocation.Header,
            Description  = "Ingresa tu token JWT"
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer<AuthorizeOperationFilter>();
});

// ── Central DB ───────────────────────────────────────────────────────────────
var centralDataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
builder.Services.AddSingleton(centralDataSource);
builder.Services.AddDbContext<VortexDbContext>(o => o.UseNpgsql(centralDataSource));


// ── MongoDB ──────────────────────────────────────────────────────────────────
BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

var mongoClient = new MongoClient(
    builder.Configuration.GetConnectionString("Mongo")!);
builder.Services.AddSingleton<IMongoDatabase>(
    mongoClient.GetDatabase(builder.Configuration["Mongo:Database"]!));

// ── Redis ────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnection));

// ── JWT Auth ─────────────────────────────────────────────────────────────────
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Events = new JwtBearerEvents
        {
            OnForbidden = async ctx =>
            {
                ctx.Response.StatusCode  = StatusCodes.Status403Forbidden;
                ctx.Response.ContentType = "application/json";
                await ctx.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("FORBIDDEN",
                        "You do not have permission to access this resource."));
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer           = false,
            ValidateAudience         = false,
            ClockSkew                = TimeSpan.Zero,
            RoleClaimType            = "role"
        };
    });

builder.Services.AddAuthorization();

// ── Tenant DB ────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<TenantDataSourceCache>();
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<TenantDbContext>(sp =>
{
    var tenantCtx  = sp.GetRequiredService<ITenantContext>();
    var cache      = sp.GetRequiredService<TenantDataSourceCache>();
    var dataSource = cache.GetOrCreate(tenantCtx.ConnectionString);
    var options    = new DbContextOptionsBuilder<TenantDbContext>()
                         .UseNpgsql(dataSource)
                         .Options;
    return new TenantDbContext(options);
});

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddScoped<DataSeeder>();
builder.Services.AddScoped<IPlatformService,    PlatformService>();
builder.Services.AddScoped<IAuthService,        AuthService>();
builder.Services.AddScoped<IAccountService,     AccountService>();
builder.Services.AddScoped<IAuditService,       AuditService>();
builder.Services.AddScoped<ITenantService,      TenantService>();
builder.Services.AddScoped<ITransactionService,    TransactionService>();
builder.Services.AddScoped<IAuditLogQueryService,  AuditLogQueryService>();
builder.Services.AddScoped<ICorrespondentService,  CorrespondentService>();
builder.Services.AddScoped<RedisIdempotencyService>();
builder.Services.AddHttpClient<WebhookService>();
builder.Services.AddHttpClient<IEmailService, EmailService>();
builder.Services.AddHttpClient<IDiscordNotificationService, DiscordNotificationService>();

// ── Sentinel AI ───────────────────────────────────────────────────────────────
builder.Services.AddSingleton<RiskAnalyzer>();
builder.Services.AddHostedService<SentinelBackgroundService>();
builder.Services.AddScoped<IAssistantService, AssistantService>();

// ── Validators & AutoMapper ───────────────────────────────────────────────────
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<AutoMapperProfile>());

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("Vortex API");
    options.WithTheme(ScalarTheme.DeepSpace);
    options.WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

// ── Middleware pipeline ───────────────────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>();

app.MapControllers();


using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
    await seeder.SeedAsync();
}

app.Run();