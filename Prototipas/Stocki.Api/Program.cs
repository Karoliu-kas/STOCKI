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
builder.Services.AddStockiDataProtection(builder.Configuration);
builder.Services.AddCookieAuthentication();

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

app.ApplyDatabaseMigrations();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Configuration.GetValue("UseHttpsRedirection", defaultValue: true))
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

public partial class Program;

