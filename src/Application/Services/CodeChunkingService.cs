using Microsoft.Extensions.Options;
using RagSystem.Application.Options;

namespace RagSystem.Application.Services;

public class CodeChunkingService : ICodeChunkingService
{
    private readonly IngestionOptions _options;

    private static readonly Dictionary<string, string> ExtensionToLanguage = new(StringComparer.OrdinalIgnoreCase)
    {
        [".cs"]   = "csharp",
        [".js"]   = "javascript",
        [".ts"]   = "typescript",
        [".jsx"]  = "javascript",
        [".tsx"]  = "typescript",
        [".py"]   = "python",
        [".java"] = "java",
        [".go"]   = "go",
        [".rs"]   = "rust",
        [".rb"]   = "ruby",
        [".md"]   = "markdown",
        [".json"] = "json",
        [".yaml"] = "yaml",
        [".yml"]  = "yaml",
        [".html"] = "html",
        [".css"]  = "css",
        [".sql"]  = "sql",
        [".xml"]  = "xml",
        [".sh"]   = "bash"
    };

    public CodeChunkingService(IOptions<IngestionOptions> options)
    {
        _options = options.Value;
    }

    // Approximate token count: 1 token ≈ 4 characters (OpenAI estimation)
    private static int EstimateTokens(string text) => Math.Max(1, text.Length / 4);

    private static string DetectLanguage(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return ExtensionToLanguage.TryGetValue(ext, out var lang) ? lang : "text";
    }

    public IEnumerable<CodeChunkData> ChunkFile(string filePath, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            yield break;

        var language  = DetectLanguage(filePath);
        var lines     = content.Split('\n');
        var maxTokens = _options.ChunkMaxTokens;

        var chunkLines    = new List<string>();
        var chunkStart    = 1; // 1-based line number
        var currentTokens = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            var line       = lines[i];
            var lineTokens = EstimateTokens(line);

            // If adding this line exceeds the hard cap, flush current buffer
            if (currentTokens + lineTokens > maxTokens && chunkLines.Count > 0)
            {
                var chunkContent = string.Join('\n', chunkLines);
                yield return new CodeChunkData(
                    filePath,
                    language,
                    chunkContent,
                    chunkStart,
                    chunkStart + chunkLines.Count - 1,
                    EstimateTokens(chunkContent));

                // Overlap: keep the last few lines to preserve context across chunk boundaries
                var overlapCount = Math.Min(5, chunkLines.Count);
                var overlapLines = chunkLines.TakeLast(overlapCount).ToList();

                chunkLines    = overlapLines;
                chunkStart    = (i + 1) - overlapCount;
                currentTokens = overlapLines.Sum(EstimateTokens);
            }

            chunkLines.Add(line);
            currentTokens += lineTokens;
        }

        // Flush any remaining lines
        if (chunkLines.Count > 0)
        {
            var chunkContent = string.Join('\n', chunkLines);
            yield return new CodeChunkData(
                filePath,
                language,
                chunkContent,
                chunkStart,
                chunkStart + chunkLines.Count - 1,
                EstimateTokens(chunkContent));
        }
    }
}
