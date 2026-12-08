using System.Text.Json.Serialization;
using Stocki.Api.Extensions;
using Stocki.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddStockiCore(builder.Configuration);
builder.Services.AddStockiInfrastructure(builder.Configuration);
builder.Services.AddCookieAuthentication();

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

app.Run();
public partial class Program;
