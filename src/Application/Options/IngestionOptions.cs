namespace RagSystem.Application.Options;

public class IngestionOptions
{
    public const string SectionName = "Ingestion";

    public string TempDirectory { get; set; } = Path.GetTempPath();

    public string[] SupportedExtensions { get; set; } =
    [
        ".cs", ".js", ".ts", ".jsx", ".tsx",
        ".py", ".java", ".go", ".rs", ".rb",
        ".md", ".json", ".yaml", ".yml",
        ".html", ".css", ".sql", ".xml", ".sh"
    ];

    public string[] ExcludedDirectories { get; set; } =
    [
        "node_modules", ".git", "bin", "obj", ".vs",
        "dist", "build", "__pycache__", ".next", "vendor",
        "coverage", ".vscode", "packages"
    ];

    /// <summary>Maximum file size in bytes (default 1 MB). Files larger than this are skipped.</summary>
    public long MaxFileSizeBytes { get; set; } = 1_048_576;

    /// <summary>Number of chunks per batch when calling the embedding API.</summary>
    public int EmbeddingBatchSize { get; set; } = 20;

    /// <summary>Target token count per chunk (1 token ≈ 4 characters).</summary>
    public int ChunkTargetTokens { get; set; } = 750;

    /// <summary>Maximum token count per chunk before a hard split.</summary>
    public int ChunkMaxTokens { get; set; } = 1000;
}
