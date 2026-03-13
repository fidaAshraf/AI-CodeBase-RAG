namespace RagSystem.Application.DTOs;

public record QueryRequest(
    Guid RepositoryId,
    string Question,
    int TopK = 5);

public record QueryResponse(
    string Answer,
    IReadOnlyList<SourceReference> Sources,
    Guid RepositoryId);

public record SourceReference(
    string FilePath,
    string ContentSnippet,
    string Language,
    int StartLine,
    int EndLine,
    float RelevanceScore);
