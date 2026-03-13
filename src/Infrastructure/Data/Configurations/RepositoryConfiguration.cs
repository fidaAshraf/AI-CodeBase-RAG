using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RagSystem.Domain.Entities;

namespace RagSystem.Infrastructure.Data.Configurations;

public class RepositoryConfiguration : IEntityTypeConfiguration<Repository>
{
    public void Configure(EntityTypeBuilder<Repository> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Url)
               .IsRequired()
               .HasMaxLength(2048);

        builder.Property(r => r.Name)
               .IsRequired()
               .HasMaxLength(256);

        builder.Property(r => r.LocalPath)
               .HasMaxLength(1024);

        builder.Property(r => r.Status)
               .HasConversion<int>();

        builder.Property(r => r.ErrorMessage)
               .HasMaxLength(4096);

        builder.HasMany(r => r.Chunks)
               .WithOne(c => c.Repository)
               .HasForeignKey(c => c.RepositoryId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => r.Url).IsUnique();
        builder.HasIndex(r => r.CreatedAt);
    }
}
