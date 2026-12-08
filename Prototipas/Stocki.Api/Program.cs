using System.Text.Json.Serialization;
using Stocki.Api.Extensions;
using Stocki.Services;
using Stocki.Services.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddStockiCore(builder.Configuration);
builder.Services.AddStockiInfrastructure(builder.Configuration);
builder.Services.AddCookieAuthentication();

// /health tikrina, ar programa veikia ir pasiekia duomenų bazę (naudoja Docker healthcheck ir pasiekiamumo bandymas)
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

app.ApplyDatabaseMigrations();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

// Leidžia integraciniams testams paleisti programą per WebApplicationFactory<Program>
public partial class Program;

