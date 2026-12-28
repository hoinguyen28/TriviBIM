using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class UnusedFileConfiguration : IEntityTypeConfiguration<UnusedFile>
{
    public void Configure(EntityTypeBuilder<UnusedFile> b)
    {
        b.ToTable("UnusedFiles");
        b.HasKey(f => f.StoragePath);
        b.Property(f => f.StoragePath).HasMaxLength(ModelVersionConfiguration.MaxPathLength);
    }
}
