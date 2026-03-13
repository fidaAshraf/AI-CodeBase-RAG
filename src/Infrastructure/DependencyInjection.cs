using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RagSystem.Application.Services;
using RagSystem.Domain.Interfaces;
using RagSystem.Infrastructure.Options;
using RagSystem.Infrastructure.Repositories;
using RagSystem.Infrastructure.Services;

namespace RagSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── In-memory data store (no database required for demo) ──────────────
        services.AddSingleton<InMemoryDataStore>();
        services.AddSingleton<IRepositoryRepository, InMemoryRepositoryRepository>();
        services.AddSingleton<ICodeChunkRepository,  InMemoryCodeChunkRepository>();

        // ── OpenAI options ────────────────────────────────────────────────────
        services.Configure<OpenAIOptions>(
            configuration.GetSection(OpenAIOptions.SectionName));

        // ── HTTP Clients for OpenAI ───────────────────────────────────────────
        services.AddHttpClient<IEmbeddingService, OpenAIEmbeddingService>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<OpenAIOptions>>().Value;
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/'));
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", opts.ApiKey);
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        services.AddHttpClient<IChatService, OpenAIChatService>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<OpenAIOptions>>().Value;
            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/'));
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", opts.ApiKey);
            client.Timeout = TimeSpan.FromMinutes(10);
        });

        // ── Vector store (singleton — holds in-memory cache across requests) ──
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();

        // ── Git service ───────────────────────────────────────────────────────
        services.AddScoped<IGitService, GitService>();

        return services;
    }
}
