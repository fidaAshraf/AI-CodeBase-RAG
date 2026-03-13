namespace RagSystem.Application.Services;

public record CodeChunkData(
    string FilePath,
    string Language,
    string Content,
    int StartLine,
    int EndLine,
    int TokenCount);

public interface ICodeChunkingService
{
    /// <summary>
    /// Split a file's content into overlapping chunks suitable for embedding.
    /// Language is detected from the file extension.
    /// </summary>
    IEnumerable<CodeChunkData> ChunkFile(string filePath, string content);
}
