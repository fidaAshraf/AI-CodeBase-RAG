namespace RagSystem.Application.DTOs;

public record RepositoryDto(
    Guid Id,
    string Url,
    string Name,
    string Status,
    int ChunkCount,
    DateTime? IndexedAt,
    DateTime CreatedAt,
    string? ErrorMessage = null);
