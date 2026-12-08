using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Stocki.Core.Interfaces;
using Stocki.Services.Auth;
using Stocki.Services.Data;
using Stocki.Services.Data.Repositories;
using Stocki.Services.Gemini;
using Stocki.Services.NewsApi;
using Stocki.Services.SampleData;

namespace Stocki.Services;

public static class DependencyInjection
{
    private const string ConnectionStringName = "Stocki";
    private const string UserAgent = "Stocki/1.0";

    public static IServiceCollection AddStockiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString(ConnectionStringName)));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();

        services.AddNewsApi(configuration);
        services.AddGemini(configuration);

        return services;
    }

    private static void AddNewsApi(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(NewsApiOptions.SectionName);

        services.AddOptions<NewsApiOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        if (section.GetValue<bool>(nameof(NewsApiOptions.UseSampleData)))
        {
            services.AddSingleton<INewsSource, SampleNewsSource>();
            return;
        }

        services.AddHttpClient<INewsSource, NewsApiClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<NewsApiOptions>>().Value;

            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = options.Timeout;
            client.DefaultRequestHeaders.Add("X-Api-Key", options.ApiKey);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent); // NewsAPI atmeta užklausas be User-Agent
        });
    }

    /// <summary>
    /// Registruoja tik Gemini klientą (ILanguageModelClient). Naudojama ir Stocki.Evaluation programoje.
    /// </summary>
    public static IServiceCollection AddGemini(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GeminiOptions>()
            .Bind(configuration.GetSection(GeminiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<ILanguageModelClient, GeminiClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<GeminiOptions>>().Value;

            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = options.Timeout;
            client.DefaultRequestHeaders.Add("x-goog-api-key", options.ApiKey);
        });

        return services;
    }
}
