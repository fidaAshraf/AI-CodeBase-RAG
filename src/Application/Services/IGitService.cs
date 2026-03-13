namespace RagSystem.Application.Services;

public interface IGitService
{
    /// <summary>Clone a GitHub repository to a temporary local path and return that path.</summary>
    Task<string> CloneRepositoryAsync(string repoUrl, string? branch, CancellationToken ct = default);

    /// <summary>Enumerate all repository files matching the provided extensions, skipping excluded directories.</summary>
    IEnumerable<string> GetRepositoryFiles(
        string localPath,
        IEnumerable<string> extensions,
        IEnumerable<string> excludedDirectories);

    /// <summary>Delete a cloned repository directory.</summary>
    void DeleteRepository(string localPath);
}
