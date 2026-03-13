namespace RagSystem.Application.DTOs;

public record IndexRepositoryRequest(string RepoUrl, string? Branch = null);

public record IndexRepositoryResult(
    Guid RepositoryId,
    bool Success,
    string? ErrorMessage = null,
    int ChunksIndexed = 0);
