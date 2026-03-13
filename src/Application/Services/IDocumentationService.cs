namespace RagSystem.Application.Services;

public interface IDocumentationService
{
    /// <summary>Generate a Markdown documentation summary for a specific file in the repository.</summary>
    Task<string> GenerateFileDocumentationAsync(
        Guid repositoryId,
        string filePath,
        CancellationToken ct = default);
}
