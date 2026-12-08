using Microsoft.AspNetCore.Authentication.Cookies;
using Stocki.Core.Analysis;
using Stocki.Core.Auth;
using Stocki.Core.Interfaces;
using Stocki.Core.News;

namespace Stocki.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStockiCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<NewsFeedOptions>(configuration.GetSection(NewsFeedOptions.SectionName));
        services.Configure<AnalysisOptions>(configuration.GetSection(AnalysisOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<INewsAnalyzer, NewsAnalyzer>();
        services.AddScoped<NewsFeedService>();
        services.AddScoped<ArticleQueryService>();
        services.AddScoped<AuthService>();

        return services;
    }

    public static IServiceCollection AddCookieAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "Stocki.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;

                // API turi grąžinti 401/403, o ne nukreipti į prisijungimo puslapį
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        services.AddAuthorization();

        return services;
    }
}
