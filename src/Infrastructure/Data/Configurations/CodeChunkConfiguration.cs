using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RagSystem.Domain.Entities;

namespace RagSystem.Infrastructure.Data.Configurations;

public class CodeChunkConfiguration : IEntityTypeConfiguration<CodeChunk>
{
    public void Configure(EntityTypeBuilder<CodeChunk> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.FilePath)
               .IsRequired()
               .HasMaxLength(1024);

        builder.Property(c => c.Language)
               .HasMaxLength(64);

        builder.Property(c => c.Content)
               .IsRequired();

        // Store the embedding as a large text column (JSON array of floats)
        builder.Property(c => c.EmbeddingJson)
               .HasColumnType("nvarchar(max)");

        builder.HasIndex(c => c.RepositoryId);
        builder.HasIndex(c => new { c.RepositoryId, c.FilePath });
    }
}
