using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RagSystem.Application.Options;
using RagSystem.Application.Services;

namespace RagSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<IngestionOptions>(
            configuration.GetSection(IngestionOptions.SectionName));

        services.AddScoped<ICodeChunkingService,       CodeChunkingService>();
        services.AddScoped<IRepositoryIngestionService, RepositoryIngestionService>();
        services.AddScoped<IRagQueryService,            RagQueryService>();
        services.AddScoped<IDocumentationService,       DocumentationService>();

        return services;
    }
}
