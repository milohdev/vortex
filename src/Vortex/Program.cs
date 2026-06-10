var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://+:8080");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var redisConnection  = builder.Configuration.GetConnectionString("Redis");
var jwtSecret        = builder.Configuration["Jwt:Secret"];

builder.Services.AddControllers();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new() { Title = "Vortex API", Version = "v1" }));

// TODO: DbContext  — builder.Services.AddDbContext<VortexDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(
    _ => StackExchange.Redis.ConnectionMultiplexer.Connect(redisConnection!));
// TODO: JWT Auth   — builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)
// TODO: Services   — builder.Services.AddScoped<IAuthService, AuthService>(); etc.
// TODO: Validators — builder.Services.AddValidatorsFromAssemblyContaining<Program>();
// TODO: AutoMapper — builder.Services.AddAutoMapper(typeof(AutoMapperProfile));
// TODO: Middlewares — app.UseMiddleware<TenantResolutionMiddleware>(); etc.

var app = builder.Build();

app.UseMiddleware<Vortex.Middlewares.CorrelationIdMiddleware>();
app.UseMiddleware<Vortex.Middlewares.IdempotencyMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vortex API v1"));

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
