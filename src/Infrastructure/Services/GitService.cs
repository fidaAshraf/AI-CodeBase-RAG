using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RagSystem.Application.Options;
using RagSystem.Application.Services;

namespace RagSystem.Infrastructure.Services;

public class GitService : IGitService
{
    private readonly IngestionOptions _options;
    private readonly ILogger<GitService> _logger;

    public GitService(IOptions<IngestionOptions> options, ILogger<GitService> logger)
    {
        _options = options.Value;
        _logger  = logger;
    }

    public async Task<string> CloneRepositoryAsync(
        string repoUrl,
        string? branch,
        CancellationToken ct = default)
    {
        var baseDir   = string.IsNullOrWhiteSpace(_options.TempDirectory)
                            ? Path.GetTempPath()
                            : _options.TempDirectory;
        var localPath = Path.Combine(baseDir, "ragsystem", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(localPath);

        var argsBuilder = new StringBuilder("clone --depth 1 --single-branch");
        if (!string.IsNullOrWhiteSpace(branch))
            argsBuilder.Append($" --branch \"{branch}\"");

        argsBuilder.Append($" \"{repoUrl}\" \"{localPath}\"");

        _logger.LogInformation("Running: git {Args}", argsBuilder);

        var psi = new ProcessStartInfo
        {
            FileName               = "git",
            Arguments              = argsBuilder.ToString(),
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            CreateNoWindow         = true
        };

        using var process = Process.Start(psi)
                            ?? throw new InvalidOperationException("Failed to start git process.");

        // Read both streams concurrently to prevent deadlocks
        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await process.WaitForExitAsync(ct);

        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            // Clean up on failure
            TryDeleteDirectory(localPath);
            throw new InvalidOperationException(
                $"git clone failed (exit {process.ExitCode}): {stderr}");
        }

        _logger.LogInformation("Repository cloned to {Path}", localPath);
        return localPath;
    }

    public IEnumerable<string> GetRepositoryFiles(
        string localPath,
        IEnumerable<string> extensions,
        IEnumerable<string> excludedDirectories)
    {
        var extSet     = new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
        var excludeSet = new HashSet<string>(excludedDirectories, StringComparer.OrdinalIgnoreCase);
        var sep        = new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };

        return Directory
            .EnumerateFiles(localPath, "*", SearchOption.AllDirectories)
            .Where(file =>
            {
                var relative = Path.GetRelativePath(localPath, file);
                var parts    = relative.Split(sep, StringSplitOptions.RemoveEmptyEntries);

                // Skip if any parent directory is excluded
                if (parts.Length > 1 && parts[..^1].Any(p => excludeSet.Contains(p)))
                    return false;

                return extSet.Contains(Path.GetExtension(file));
            });
    }

    public void DeleteRepository(string localPath)
    {
        TryDeleteDirectory(localPath);
    }

    private void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                // Make all files writable first (.git objects are often read-only)
                foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);

                Directory.Delete(path, recursive: true);
                _logger.LogDebug("Deleted temporary directory: {Path}", path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not delete temporary directory: {Path}", path);
        }
    }
}
