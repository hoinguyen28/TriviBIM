using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class ModelVersionConfiguration : IEntityTypeConfiguration<ModelVersion>
{
    public const int MaxPathLength = 1000;

    public void Configure(EntityTypeBuilder<ModelVersion> b)
    {
        b.ToTable("ModelVersions");
        b.HasKey(v => v.Id);
        b.Property(v => v.FileName).IsRequired().HasMaxLength(ModelVersionRules.MaxFileNameLength);
        b.Property(v => v.Sha256).IsRequired().HasMaxLength(64);
        b.Property(v => v.Note).IsRequired().HasMaxLength(ModelVersionRules.MaxNoteLength);
        b.Property(v => v.Status).HasConversion<string>().HasMaxLength(50);

        b.Property(v => v.StoragePath)
            .HasConversion(path => path.Value, value => new FilePath(value))
            .IsRequired()
            .HasMaxLength(MaxPathLength);

        b.Property(v => v.SizeInBytes)
            .HasConversion(size => size.Value, value => new FileSize(value))
            .IsRequired();

        b.HasOne(v => v.UploadedBy)
            .WithMany()
            .HasForeignKey(v => v.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(v => v.Content)
            .WithOne(m => m.Version)
            .HasForeignKey<IfcModel>(m => m.VersionId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(v => new { v.ModelId, v.Number }).IsUnique();
    }
}
