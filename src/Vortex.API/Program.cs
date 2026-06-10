var builder = WebApplication.CreateBuilder(args);

// Connection strings — injected via env vars in Docker / set in appsettings locally
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
var redisConnection = builder.Configuration.GetConnectionString("Redis");
var jwtSecret = builder.Configuration["Jwt:Secret"];

builder.Services.AddControllers();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new() { Title = "Vortex API", Version = "v1" }));

// TODO: B1 DbContext — register AppDbContext using defaultConnection
// TODO: B3 Redis — register IConnectionMultiplexer using redisConnection
// TODO: auth — register JWT bearer using jwtSecret

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vortex API v1"));

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
